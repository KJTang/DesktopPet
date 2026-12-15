using System.Drawing.Drawing2D;

namespace DesktopPet;

internal static partial class Ui
{
    public static readonly Color Ink = C("332C40"), SubtleInk = C("62546B");
    public static void Bubble(Graphics g, RectangleF body, PointF tip, Color fill, float scale)
    {
        var saved = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float l = body.Left, r = body.Right, t = body.Top, b = body.Bottom;
        float d = 24 * scale, w = 7 * scale;
        using var shape = new GraphicsPath();
        shape.AddArc(l, t, d, d, 180, 90);
        shape.AddArc(r - d, t, d, d, 270, 90);
        if (tip.X > r) shape.AddLines(new PointF[] { new(r, tip.Y - w), tip, new(r, tip.Y + w) });
        shape.AddArc(r - d, b - d, d, d, 0, 90);
        if (tip.Y > b)
        {
            float x = Math.Clamp(tip.X, l + d, r - d);
            shape.AddLines(new PointF[] { new(x + w, b), new(x, tip.Y), new(x - w, b) });
        }
        shape.AddArc(l, b - d, d, d, 90, 90);
        if (tip.X < l) shape.AddLines(new PointF[] { new(l, tip.Y + w), tip, new(l, tip.Y - w) });
        shape.CloseFigure();
        using var shadow = new SolidBrush(Color.FromArgb(60, 27, 20, 40));
        using var paper = new SolidBrush(fill);
        using var outline = new Pen(Ink, 1.4f * scale) { LineJoin = LineJoin.Round };
        var shift = g.Save();
        g.TranslateTransform(0, 2 * scale);
        g.FillPath(shadow, shape);
        g.Restore(shift);
        g.FillPath(paper, shape);
        g.DrawPath(outline, shape);
        g.Restore(saved);
    }
}

internal sealed partial class PetMenu
{
    int hoverMeter = -1;
    double hoverAt;
    internal static RectangleF MeterBounds(int i) => new(15 + 102 * i, 89, 92, 54);
    internal bool HasMeterTip => page is not ("settings" or "roam") && hoverMeter >= 0 && S.Now - hoverAt >= .18;

    internal void MovePointer(PointF point)
    {
        mouse = point;
        int meter = -1;
        for (int i = 0; i < 3; i++)
            if (MeterBounds(i).Contains(point)) { meter = i; break; }
        if (meter != hoverMeter) { hoverMeter = meter; hoverAt = S.Now; }
    }

    // Replace only the heading. All three meters, the close button and the
    // current page's actions stay visible and keep their normal hit areas.
    void DrawMeterTip(Graphics g)
    {
        var tip = S.MeterTip(hoverMeter);
        var paper = Ui.C(hoverMeter switch { 0 => "FFF0D8", 1 => "FFE6EE", _ => "DCFAF2" });
        Ui.Bubble(g, new(12, 7, 257, 70), new(MeterBounds(hoverMeter).Left + 46, 86), paper, 1);
        Props.Draw(g, tip.Icon, 34, 24, 22, S.Now);
        Ui.Label(g, tip.Title, normal, Ui.Ink, new(50, 12, 100, 22));
        Ui.Label(g, tip.Value, info, Ui.SubtleInk, new(141, 12, 124, 22), true);
        Ui.Label(g, tip.Effect, info, Ui.Ink, new(24, 34, 234, 19));
        Ui.Label(g, tip.Help, info, Ui.SubtleInk, new(24, 53, 234, 19));
    }
}

internal sealed partial class Scene
{
    internal readonly record struct MeterInfo(string Icon, string Title, string Value, string Effect, string Help);
    internal MeterInfo MeterTip(int index)
    {
        var n = Care;
        string Value(string key, double v) => T("status.value", T(key), Math.Round(v, 1));
        return index switch
        {
            0 => new("bowl", n.FoodName, Value("fullness", n.Fullness),
                T(n.Hungry ? "status.slow" : n.Fullness > 55 ? "status.fed" : "status.peckish"),
                T(n.Hungry ? "status.food" : "food.threshold")),
            1 when n.Feeling == "sad" => new("brokenheart", n.MoodName, Value("mood", n.Mood),
                T("status.slow"), T("status.mood")),
            1 => new("heart", n.MoodName, Value("mood", n.Mood),
                T(n.Feeling == "happy" ? "status.happy" : "status.calm"), T("mood.rule")),
            2 when Sleeping => new("moon", T("sleeping"), Value("energy", n.Energy),
                T("status.asleep"), T(ManualSleep ? "status.manualWake" : "status.autoWake")),
            2 when n.Tired => new("moon", n.EnergyName, Value("energy", n.Energy),
                T(n.Energy <= 20 ? "status.drained" : "status.tired"), T("status.rest")),
            2 => new("light", n.EnergyName, Value("energy", n.Energy),
                T(n.Energy < 40 ? "status.weary" : "status.awake"), T("energy.gain")),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }

    // Only system notices carry text. Pet reactions accept icon IDs only.
    internal string? NoticeText { get; private set; }
    string popupIcon = "", secondIcon = "";
    double popupEnd;
    bool menuOpen, spontaneous;
    float popupScale;
    int noticeWidth;

    public void Notify(string message, double seconds = 2.8, string icon = "note")
    {
        NoticeText = message;
        popupIcon = icon;
        popupEnd = Now + seconds;
        spontaneous = false;
        noticeWidth = 0;
    }

    internal void ShowReaction(string icon, string extra = "", double seconds = 2.8, bool automatic = false)
    {
        NoticeText = null;
        popupIcon = icon;
        secondIcon = extra == icon ? "" : extra;
        popupEnd = Now + seconds;
        spontaneous = automatic;
    }

    internal Rectangle PopupBounds
    {
        get
        {
            if (Now >= popupEnd || Held || Dragging || preview || menuOpen ||
                spontaneous && (User.Focus || Busy || Air || Task != null)) return Rectangle.Empty;
            float k = Math.Clamp(Math.Max(Unit, DpiScale), .95f, 1.6f);
            int gap = (int)Math.Ceiling(12 * k);
            int width;
            if (NoticeText is { } notice)
            {
                if (noticeWidth == 0 || k != popupScale)
                {
                    using var font = new Font(Locale.FontName, 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
                    noticeWidth = TextRenderer.MeasureText(notice, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                }
                width = (int)Math.Clamp(noticeWidth + 52 * k, 94 * k, 340 * k);
            }
            else width = (int)Math.Ceiling((secondIcon.Length == 0 ? 52 : 84) * k);
            popupScale = k;
            width = Math.Min(Desk.Width - 2 * gap, width);
            int height = (int)(43 * k);
            if (width < 50 * k || Desk.Height < height + 2 * gap) return Rectangle.Empty;
            int x = (int)X - width / 2;
            int y = (int)(Y - (Game != null && Score > 0 ? 150 : 126) * Unit) - gap - height;
            if (y < Desk.Top + gap)
            {
                int offset = (int)(User.Size * .52f) + gap;
                x = Desk.Right - X > X - Desk.Left ? (int)X + offset : (int)X - offset - width;
                y = (int)(Y - 83 * Unit) - height / 2;
            }
            return new(Math.Clamp(x, Desk.Left + gap, Desk.Right - width - gap),
                Math.Clamp(y, Desk.Top + gap, Desk.Bottom - height - gap), width, height);
        }
    }

    void DrawPopup(Graphics g)
    {
        var r = PopupBounds;
        if (r.IsEmpty) return;
        float k = popupScale, cx = r.Left + r.Width / 2f, cy = r.Top + r.Height / 2f;
        if (NoticeText is { } notice)
        {
            Ui.Box(g, r, Ui.C("635C76"), 11 * k);
            Ui.Box(g, RectangleF.Inflate(r, -k, -k), Ui.C("252331"), 10 * k);
            Pet.DrawItem(g, popupIcon, r.Left + 22 * k, cy, 23 * k, Now);
            using var font = new Font(Locale.FontName, 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            Ui.Label(g, notice, font, Ui.C("FFF7E9"), new(r.Left + 39 * k, r.Top, r.Width - 50 * k, r.Height), true);
            return;
        }
        float tail = 9 * k;
        PointF tip = X < r.Left ? new(r.Left - tail, cy) :
            X > r.Right ? new(r.Right + tail, cy) : new(X, r.Bottom + tail);
        Ui.Bubble(g, r, tip, Ui.C("FFF7E9"), k);
        float offset = secondIcon.Length == 0 ? 0 : 16 * k;
        Pet.DrawItem(g, popupIcon, cx - offset, cy, 29 * k, Now);
        if (offset > 0) Pet.DrawItem(g, secondIcon, cx + offset, cy, 29 * k, Now);
    }
}
