using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

// These handles belong to the UI thread and to the loaded pet. No system cursor
// scheme is replaced. Dropping a pack releases both its bitmaps and Win32 handles.
internal sealed class PetPointer : IDisposable
{
    public string Theme { get; set; } = "paw";
    public int[] Hotspot { get; set; } = [1, 1];
    readonly Dictionary<(int side, bool down), nint> cache = [];
    Bitmap? hover, held;
    bool warned;

    public void Load(string folder, List<string> warnings)
    {
        if (Theme is not ("paw" or "capsule"))
        {
            warnings.Add(T("err.theme"));
            Theme = "paw";
        }
        if (Hotspot is not [>= 0, >= 0])
        {
            warnings.Add(T("err.tip"));
            Hotspot = [1, 1];
        }
        Bitmap? Read(string name)
        {
            string file = Path.Combine(folder, name);
            if (!File.Exists(file)) return null;
            try
            {
                if (new FileInfo(file).Length > 1_000_000) throw new InvalidDataException(T("err.iconSize"));
                using var source = new Bitmap(file);
                if (source.Width != source.Height || source.Width is < 16 or > 128)
                    throw new InvalidDataException(T("err.square"));
                if (Hotspot.Any(x => x >= source.Width))
                    throw new InvalidDataException(T("err.outside"));
                if (hover != null && source.Width != hover.Width)
                    throw new InvalidDataException(T("err.match"));
                bool visible = false;
                for (int y = 0; !visible && y < source.Height; y++)
                    for (int x = 0; x < source.Width; x++)
                        if (source.GetPixel(x, y).A >= 64) { visible = true; break; }
                if (!visible) throw new InvalidDataException(T("err.blank"));
                return new Bitmap(source);
            }
            catch (Exception e)
            {
                warnings.Add(T("err.cursor", Path.GetFileName(folder), name, e.Message));
                return null;
            }
        }
        hover = Read("cursor.png");
        if (hover != null) held = Read("cursor-down.png");
    }

    public Bitmap Render(int side, bool down, out Point tip)
    {
        using var original = hover == null ? BuiltIn(Theme, down) : null;
        var source = original ?? (down ? held ?? hover! : hover!);
        int hx = original == null ? Hotspot[0] : 1;
        int hy = original == null ? Hotspot[1] : 1;
        tip = new(hx * side / source.Width, hy * side / source.Height);
        Bitmap b = new(side, side, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(b);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(source, new Rectangle(0, 0, side, side), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
        return b;
    }

    // A fixed arrow tip, with a pixel badge below and to its right. Only the
    // badge changes on press so the visually indicated click point never moves.
    static Bitmap BuiltIn(string theme, bool down)
    {
        Bitmap b = new(32, 32, PixelFormat.Format32bppArgb);
        const int ink = 0x271C36, paper = 0xFFF9EC, light = 0xFFFFFF, gold = 0xFFD86C;
        void Pixel(int x, int y, int rgb) => b.SetPixel(x, y, Color.FromArgb(unchecked((int)0xff000000) | rgb));
        void Oval(int cx, int cy, int rx, int ry, int rgb)
        {
            for (int y = -ry; y <= ry; y++) for (int x = -rx; x <= rx; x++)
                if (x * x * ry * ry + y * y * rx * rx <= rx * rx * ry * ry) Pixel(cx + x, cy + y, rgb);
        }
        int cy = down ? 21 : 19;
        if (theme == "capsule")
        {
            const int cx = 20;
            int radius = down ? 9 : 10;
            for (int y = -radius; y <= radius; y++) for (int x = -radius; x <= radius; x++)
            {
                int d = x * x + y * y;
                if (d > radius * radius) continue;
                bool shade = x - y < -7 || y > 5;
                int color = d > (radius - 1.6) * (radius - 1.6) || Math.Abs(y) <= 1 ? ink :
                    y < 0 ? (shade ? 0xAF2448 : 0xF04443) : (shade ? 0xB5C7FA : paper);
                Pixel(cx + x, cy + y, color);
            }
            Oval(cx, cy, 5, 5, ink); Oval(cx, cy, 3, 3, down ? 0x76F7E4 : gold);
            Oval(cx, cy, 2, 2, down ? 0x3CB8AF : paper); Pixel(cx - 1, cy - 1, light);
            Oval(16, cy - 5, 2, 1, 0xFFA18B); Pixel(16, cy - 5, light); Pixel(17, cy - 6, light);
        }
        else
        {
            foreach (var (x, y) in new[] { (11, cy - 1), (16, cy - 6), (23, cy - 6), (28, cy - 1) })
            {
                Oval(x, y, 3, 4, ink); Oval(x, y, 2, 3, paper);
                Oval(x, y + 1, 1, 2, 0xFA888A);
            }
            Oval(20, cy + 3, 6, 6, ink); Oval(16, cy + 6, 5, 4, ink); Oval(24, cy + 6, 5, 4, ink);
            Oval(20, cy + 3, 5, 5, paper); Oval(16, cy + 6, 4, 3, paper); Oval(24, cy + 6, 4, 3, paper);
            int pink = down ? 0xF15C7E : 0xFF9199;
            Oval(20, cy + 4, 4, 4, pink); Oval(17, cy + 6, 3, 2, pink); Oval(23, cy + 6, 3, 2, pink);
            Pixel(19, cy + 2, light); Pixel(20, cy + 2, light);
        }
        for (int y = 1; y <= 17; y++)
        {
            int end = y <= 12 ? y + 1 : 18 - y;
            for (int x = 1; x <= end; x++)
            {
                int color = x <= 2 || x >= end - 1 || y == 12 && x > 6 ? ink : down ? gold : light;
                Pixel(x, y, color);
            }
        }
        return b;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IconInfo { public int IsIcon; public int X, Y; public nint Mask, Color; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool GetIconInfo(nint h, out IconInfo info);
    [DllImport("user32.dll", SetLastError = true)] static extern nint CreateIconIndirect(ref IconInfo info);
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint h);
    [DllImport("user32.dll")] static extern bool DestroyCursor(nint h);
    [DllImport("user32.dll")] static extern nint GetCursor();
    [DllImport("user32.dll")] static extern nint SetCursor(nint h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint h);

    public nint Handle(int dpi, bool down)
    {
        int side = Math.Clamp((int)Math.Round(32 * dpi / 96d), 32, 96);
        if (cache.TryGetValue((side, down), out var cached)) return cached;
        if (warned) return Cursors.Hand.Handle;
        try
        {
            using var image = Render(side, down, out var tip);
            nint icon = image.GetHicon();
            try
            {
                if (!GetIconInfo(icon, out var info)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                try
                {
                    info.IsIcon = 0; info.X = tip.X; info.Y = tip.Y;
                    nint handle = CreateIconIndirect(ref info);
                    if (handle == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    cache[(side, down)] = handle;
                    return handle;
                }
                finally { DeleteObject(info.Color); DeleteObject(info.Mask); }
            }
            finally { DestroyIcon(icon); }
        }
        catch (Exception e) { warned = true; Data.Log(e.Message); return Cursors.Hand.Handle; }
    }

    public void ReleaseIfCurrent()
    {
        if (cache.Count > 0 && cache.ContainsValue(GetCursor())) SetCursor(Cursors.Default.Handle);
    }
    public void Dispose()
    {
        ReleaseIfCurrent();
        foreach (nint h in cache.Values) DestroyCursor(h);
        cache.Clear();
        hover?.Dispose(); held?.Dispose();
    }
}
