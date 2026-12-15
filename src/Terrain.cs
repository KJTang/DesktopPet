using System.Runtime.InteropServices;
using System.Text;

namespace DesktopPet;

internal readonly record struct WindowFace(nint Id, Rectangle Bounds, bool CanStand, int Buttons, uint Owner);
internal readonly record struct Ledge(WindowFace Face, int Left, int Right)
{
    public int Y => Face.Bounds.Top;
    public bool Fits(float x) => x >= Left && x <= Right;
    public float Nearest(float x) => Math.Clamp(x, Left, Right);
    public bool Same(WindowFace w) => Face.Id == w.Id && Face.Owner == w.Owner;
}
internal readonly record struct Wall(int X, int Top, int Bottom, bool FaceRight, Ledge? Exit)
{
    public bool ScreenEdge => Exit == null;
}

// All rectangles in this file are physical, signed screen coordinates. Only the
// geometry of a window is retained; the title and client contents aren't read.
internal sealed class Terrain
{
    public List<Ledge> Ledges { get; } = [];
    public List<Wall> Walls { get; } = [];
    public List<Rectangle> Controls { get; } = [];
    public WindowFace? Foreground { get; private set; }
    public WindowFace? ActiveWindow { get; private set; }

    static List<(int l, int r)> Cut(int left, int right, IEnumerable<(int l, int r)> masks)
    {
        var pieces = new List<(int, int)>();
        foreach (var (a, b) in masks.OrderBy(m => m.l))
        {
            if (a >= right) break;
            if (b <= left) continue;
            if (a > left) pieces.Add((left, a));
            left = Math.Max(left, b);
        }
        if (left < right) pieces.Add((left, right));
        return pieces;
    }

    public void Rebuild(Rectangle desk, int size, IReadOnlyList<WindowFace> windows, IEnumerable<Rectangle> neighbors, nint foreground = 0)
    {
        Ledges.Clear(); Walls.Clear(); Controls.Clear();
        Foreground = ActiveWindow = null;
        int half = (int)Math.Ceiling(size * .49), rise = (int)(size * 1.08) + 5;
        int clearance = (int)(size * .9);
        var above = new List<Rectangle>();
        foreach (var w in windows)
        {
            Rectangle b = w.Bounds;
            if (w.CanStand && w.Id == foreground && foreground != 0) ActiveWindow = w;
            int y = b.Top;
            if (w.Buttons > 0) Controls.Add(new Rectangle(b.Right - w.Buttons, y, w.Buttons, Math.Max(32, w.Buttons / 4)));
            if (!b.IntersectsWith(desk)) continue;
            if (w.CanStand && y - desk.Top >= rise && y < desk.Bottom - 12)
            {
                int l = Math.Max(desk.Left, b.Left) + 8, r = Math.Min(desk.Right, b.Right - w.Buttons) - 8;
                var masks = above.Where(a => a.Top < y + 5 && a.Bottom > y - rise).Select(a => (a.Left, a.Right));
                foreach (var (a, z) in Cut(l, r, masks))
                {
                    if (z - a < 2 * half + 8) continue;
                    var ledge = new Ledge(w, a + half, z - half);
                    Ledges.Add(ledge);
                    if (w.Id == foreground && foreground != 0) Foreground = w;
                    void Side(int x, bool right)
                    {
                        int side = right ? x - clearance : x + clearance;
                        if (side < desk.Left || side > desk.Right) return;
                        if (Math.Abs(ledge.Nearest(x) - x) > size * .86f) return;
                        int bottom = Math.Min(desk.Bottom, b.Bottom);
                        if (bottom - y < size * .9) return;
                        var lane = Rectangle.FromLTRB(Math.Min(side, x), y - rise, Math.Max(side, x), bottom);
                        if (above.Any(a => a.IntersectsWith(lane))) return;
                        Walls.Add(new(x, y, bottom, right, ledge));
                    }
                    if (a == l && b.Left >= desk.Left) Side(b.Left, true);
                    if (z == r && b.Right <= desk.Right && w.Buttons == 0) Side(b.Right, false);
                }
            }
            above.Add(b);
        }
        // A continuous segment of a neighboring monitor is a passage, not a wall.
        foreach (bool right in new[] { false, true })
        {
            int x = right ? desk.Right : desk.Left;
            int probe = right ? x : x - 1;
            var seams = neighbors.Where(r => r.Left <= probe && r.Right > probe).Select(r => (r.Top, r.Bottom));
            foreach (var (top, bottom) in Cut(desk.Top, desk.Bottom, seams))
            {
                if (bottom - top > size * 1.5) Walls.Add(new(x, top, bottom, right, null));
            }
        }
    }

    public void Scan(Rectangle desk, int size, IReadOnlyList<WindowFace>? faces = null)
    {
        var screens = Screen.AllScreens;
        var current = Screen.FromRectangle(desk);
        Rebuild(desk, size, faces ?? Windows(), screens.Where(s => s.DeviceName != current.DeviceName).Select(s => s.Bounds),
            Layer.GetForegroundWindow());
    }

    internal static List<WindowFace> Windows()
    {
        var windows = new List<WindowFace>();
        var name = new StringBuilder(128);
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || IsIconic(h)) return true;
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == Environment.ProcessId) return true;
            if (DwmGetWindowAttribute(h, 14, out int hidden, 4) == 0 && hidden != 0) return true;
            GetClassName(h, name, 128);
            string cls = name.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "tooltips_class32") return true;
            if (DwmFrame(h, 9, out var rect, 16) != 0 && !GetWindowRect(h, out rect)) return true;
            var b = Rectangle.FromLTRB(rect.X, rect.Y, rect.Width, rect.Height);
            if (b.Width < 2 || b.Height < 2) return true;
            int style = GetWindowLong(h, -16), ex = GetWindowLong(h, -20);
            if ((ex & 0x80020) == 0x80020) return true;
            bool normal = cls is not ("#32768" or "#32770" or "Windows.UI.Core.CoreWindow") &&
                (ex & 0x08000080) == 0 && (style & 0x40000000) == 0 && !IsZoomed(h) &&
                (style & 0x00C40000) != 0 && b.Width >= 140 && b.Height >= 90;
            int buttons = normal && (style & 0x80000) != 0 ? (int)(154 * Math.Max(1, GetDpiForWindow(h) / 96f)) : 0;
            windows.Add(new(h, b, normal, buttons, pid));
            return true;
        }, 0);
        return windows;
    }
    delegate bool Visit(nint h, nint param);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, nint param);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint h, int index);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint h, StringBuilder name, int count);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out Rectangle rect);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int attr, out int value, int length);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmFrame(nint h, int attr, out Rectangle value, int length);
}
