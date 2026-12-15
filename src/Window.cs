using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

// Own a persistent premultiplied surface. Zero-alpha pixels automatically pass
// through to the underlying window, including the empty space around toys.
internal class Layer : Form
{
    const int ExLayer = 0x80000, ExTool = 0x80, ExNoActivate = 0x08000000, ExTransparent = 32, ExTopmost = 8;
    protected override bool ShowWithoutActivation => true;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool PassThrough
    {
        get => through;
        set
        {
            through = value;
            if (IsHandleCreated)
            {
                int s = GetWindowLong(Handle, -20);
                SetWindowLong(Handle, -20, value ? s | ExTransparent : s & ~ExTransparent);
            }
        }
    }
    bool through;
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= ExLayer | ExTool | ExNoActivate | ExTopmost | (through ? ExTransparent : 0);
            return p;
        }
    }
    public Layer()
    {
        AutoScaleMode = AutoScaleMode.None; ShowInTaskbar = false; TopMost = true;
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        Text = "desktoppet";
    }
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        // SW_SHOWNOACTIVATE can leave the form under the foreground window.
        // Raise only on show, preserving focus and the order of other topmost windows.
        if (Visible && IsHandleCreated) SetWindowPos(Handle, -1, 0, 0, 0, 0, 0x0013);
    }
    [DllImport("user32.dll")] static extern nint SetCursor(nint h);
    [DllImport("user32.dll")] static extern nint GetCursor();
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point p);
    internal virtual nint CursorAt(Point p) => Cursors.Default.Handle;
    internal bool UpdateLocalCursor(Point p)
    {
        if (!Visible || through || !IsHandleCreated || WindowFromPoint(p) != Handle) return false;
        var cursor = CursorAt(p);
        if (cursor != GetCursor()) SetCursor(cursor);
        return true;
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x20 && !through && ((long)m.LParam & 0xffff) == 1 && Visible) // WM_SETCURSOR, HTCLIENT
        {
            SetCursor(CursorAt(System.Windows.Forms.Cursor.Position));
            m.Result = 1;
            return;
        }
        if (m.Msg == 0x21) { m.Result = 3; return; } // MA_NOACTIVATE
        if (m.Msg == 0x84 && through) { m.Result = -1; return; }
        base.WndProc(ref m);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info
    {
        public int Size, Width, Height;
        public short Planes, Depth;
        public int Compression, ImageSize, X, Y, Colors, Important;
    }
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] static extern nint CreateDIBSection(nint dc, ref Info info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(nint hwnd, nint dst, ref Point pos, ref Size size, nint src, ref Point origin, int color, ref uint blend, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(nint hwnd, int index, int style);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern nint GetShellWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out Rectangle r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint h, System.Text.StringBuilder str, int length);
    public static bool Down(int key) => GetAsyncKeyState(key) < 0;
    public static bool Fullscreen(Rectangle monitor)
    {
        nint h = GetForegroundWindow();
        if (h == 0 || h == GetShellWindow() || !GetWindowRect(h, out var r)) return false;
        // RECT stores right / bottom in the last two integers.
        if (r.X > monitor.Left || r.Y > monitor.Top || r.Width < monitor.Right || r.Height < monitor.Bottom) return false;
        var s = new System.Text.StringBuilder(128); GetClassName(h, s, 128);
        return s.ToString() is not ("Progman" or "WorkerW" or "Shell_TrayWnd");
    }
    nint dc, dib, old;
    Bitmap? bmp;
    void Release()
    {
        bmp?.Dispose(); bmp = null;
        if (dc != 0) { SelectObject(dc, old); DeleteObject(dib); DeleteDC(dc); dc = 0; }
    }
    protected override void Dispose(bool disposing) { if (disposing) Release(); base.Dispose(disposing); }
    protected void Present(Rectangle area, Action<Graphics> paint)
    {
        var size = area.Size;
        if (bmp?.Size != size)
        {
            Release();
            dc = CreateCompatibleDC(0);
            Info info = new() { Size = 40, Width = size.Width, Height = -size.Height, Planes = 1, Depth = 32 };
            dib = CreateDIBSection(dc, ref info, 0, out var bits, 0, 0);
            if (dib == 0) throw new InvalidOperationException(T("err.layer",area.Size));
            old = SelectObject(dc, dib);
            bmp = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits);
        }
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent); paint(g);
        }
        var pos = area.Location; Point origin = default; uint blend = 0x01ff0000;
        if (!UpdateLayeredWindow(Handle, 0, ref pos, ref size, dc, ref origin, 0, ref blend, 2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
}
