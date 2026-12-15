using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

// The visual layer is always click-through. A second, non-activating layer underneath
// owns presses, independently of sprite alpha, text, particle effects and toy motion.
internal sealed class Artwork : Layer
{
    public Artwork() { PassThrough = true; }
    public void Render(Scene scene)
    {
        var bounds = scene.Area();
        Present(bounds, g => scene.Draw(g, bounds));
        if (!Visible) Show();
    }
}

internal sealed partial class Pet
{
    readonly Dictionary<int, Rectangle[]> silhouettes = [];
    public Rectangle[] Runs(int index)
    {
        if (silhouettes.TryGetValue(index, out var found)) return found;
        var spans = new List<Rectangle>();
        int cols = Atlas.Width / 192;
        var rect = new Rectangle(index % cols * 192, index / cols * 208, 192, 208);
        var bits = Atlas.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            int[] row = new int[192];
            for (int y = 0; y < 208; y++)
            {
                Marshal.Copy(bits.Scan0 + y * bits.Stride, row, 0, 192);
                int start = -1;
                for (int x = 0; x <= 192; x++)
                {
                    if (x < 192 && (uint)row[x] >> 24 >= 32) { if (start < 0) start = x; }
                    else if (start >= 0) { spans.Add(new(start, y, x - start, 1)); start = -1; }
                }
            }
        }
        finally { Atlas.UnlockBits(bits); }
        return silhouettes[index] = spans.ToArray();
    }
}

internal sealed partial class Scene
{
    public Rectangle PlayArea { get; private set; }
    public float DpiScale = 1;
    public bool ExternalPress, HeldInZone;
    public bool PointerDisabled;
    double lastInput;
    Point previousPointer;
    public void Interacted() => lastInput = Now;
    float TargetScale => Math.Max(Unit, Math.Min(DpiScale, User.Size / 80f));
    public float BodyPadding => User.ClickSize switch
    {
        0 => Math.Min(6 * DpiScale, User.Size * .08f),
        2 => 24 * TargetScale,
        _ => 16 * TargetScale
    };
    float ExtraReach => (User.ClickSize switch { 0 => 0, 2 => 22, _ => 14 }) * TargetScale;
    public float GrabRadius => 32 * Unit + ExtraReach;
    public float RingRadius => 34 * Unit + ExtraReach;
    public bool CanUseToy(Point p)
    {
        if (!Busy || Picking || ExternalPress || PointerDisabled || !PlayArea.Contains(p)) return false;
        return phase switch
        {
            Phase.Aim or Phase.Offer => Dist(p, Toy) <= GrabRadius,
            Phase.Float => Now - phaseTime >= .3 && Dist(p, Toy) <= RingRadius,
            _ => false
        };
    }

    bool BeginPlay(string type)
    {
        if (TravelLocked || Air || Held || PointerDisabled) return false;
        Cancel(); StandStill(); FaceRoom();
        var (width, height) = type switch
        {
            "food" => (260, 190),
            "chase" => (480, 300),
            _ => (400, 260)
        };
        int margin = (int)Math.Ceiling(ExtraReach);
        int inset = (int)Math.Ceiling(Math.Max(16 * Unit, 12 * DpiScale)) + margin;
        int w = Math.Min(Desk.Width, (int)(width * Unit) + inset + margin);
        int h = Math.Min(Desk.Height, (int)(height * Unit) + inset + margin);
        int back = (int)(User.Size * .52) + inset;
        int bottom = Support != null ? 0 : inset;
        foreach (bool facing in new[] { Right, !Right })
        {
            int left = Math.Clamp((int)X + (facing ? -back : back - w), Desk.Left, Desk.Right - w);
            int top = Math.Clamp((int)Y + bottom - h, Desk.Top, Desk.Bottom - h);
            var field = new Rectangle(left, top, w, h);
            int room = facing ? field.Right - (int)X : (int)X - left;
            if (room < Math.Min(width * .64f, 165) * Unit || Y - top < User.Size * 1.1f ||
                Math.Min(X - left, field.Right - X) < User.Size * .48f || Map.Controls.Any(c => c.IntersectsWith(field))) continue;
            Right = facing; PlayArea = field; lastInput = Now; previousPointer = Cursor.Position;
            return true;
        }
        Say(T("warn.room")); return false;
    }

    void DrawField(Graphics g)
    {
        var a = PlayArea;
        int edge = Math.Max(2, (int)(DpiScale * 2));
        int arm = Math.Min(20, Math.Max(10, (int)(Unit * 16)));
        bool highlight = User.ClearBorder || !Rectangle.Inflate(a, -15, -15).Contains(previousPointer) && a.Contains(previousPointer);
        int alpha = Now - lastInput > 15 ? 80 : highlight ? 245 : 174;
        using var line = new Pen(Color.FromArgb(highlight ? 130 : 32, Pet.Tint), edge);
        using var mark = new Pen(Color.FromArgb(alpha, Pet.Tint), edge);
        using var tint = new SolidBrush(Color.FromArgb(User.ClearBorder ? 30 : 12, 22, 16, 35));
        g.FillRectangle(tint, a);
        a.Inflate(-edge, -edge);
        g.DrawRectangle(line, a);
        foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
        {
            int x = sx > 0 ? a.Left : a.Right, y = sy > 0 ? a.Top : a.Bottom;
            g.DrawLines(mark, new Point[] { new(x + sx * arm, y), new(x, y), new(x, y + sy * arm) });
        }
    }

    public Rectangle BodyBounds()
    {
        int r = (int)Math.Ceiling(User.Size * .87f + 1.5f * BodyPadding);
        var p = Current.At(96, 104);
        return new((int)p.X - r, (int)p.Y - r, 2 * r, 2 * r);
    }

    public void PaintInput(Graphics g, Rectangle area, Rectangle guard)
    {
        using var hit = new SolidBrush(Color.FromArgb(2, 0, 0, 0));
        g.CompositingMode = CompositingMode.SourceCopy;
        g.TranslateTransform(-area.X, -area.Y);
        if (!guard.IsEmpty) g.FillRectangle(hit, guard);
        if (Busy) { g.FillRectangle(hit, PlayArea); return; }
        var pose = Current;
        var state = g.Save();
        // Dangling feet and tail must never steal the title bar or resize grip.
        g.SetClip(Desk);
        if (Crossing)
            foreach (var display in displays) g.SetClip(display.Work, CombineMode.Union);
        if (Support != null) g.SetClip(Rectangle.FromLTRB(area.Left, area.Top, area.Right, Math.Max(area.Top, (int)Y - 5)), CombineMode.Intersect);
        var center = pose.At(96, 104);
        g.TranslateTransform(center.X, center.Y);
        g.ScaleTransform(Right ? -K : K, K);
        g.RotateTransform(pose.Frame[4]);
        float pad = BodyPadding / K;
        foreach (var r in Pet.Runs(pose.Frame[0]))
            g.FillRectangle(hit, r.X - 96 - pad, r.Y - 104 - pad, r.Width + 2 * pad, 1 + 2 * pad);
        g.Restore(state);
    }
}
