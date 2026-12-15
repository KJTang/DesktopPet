using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

internal sealed class Desktop : Layer
{
    public Library Library { get; private set; }
    public Scene World { get; private set; }
    public LoginStart Startup { get; } = new();
    readonly Profile profile;
    readonly Stopwatch clock = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 30 };
    readonly NotifyIcon tray;
    readonly PetMenu menu;
    readonly Artwork art = new();
    // Rings can be several monitors away. Keep their input surface independent
    // from the pet rather than stretching a layered window across the desktop.
    sealed class RingTarget(Desktop host) : Layer
    {
        internal override nint CursorAt(Point p) => host.CursorAt(p);
    }
    readonly RingTarget ringTarget;
    internal bool OwnsInput(nint handle) => handle == Handle || ringTarget.Visible && handle == ringTarget.Handle;
    Rectangle guard;
    double guardUntil, scanAt;
    MouseButtons owned;
    bool cancelOnRelease;
    bool inGamePress;
    readonly EventWaitHandle? recall;
    Icon? animal;
    readonly ContextMenuStrip trayMenu = new();
    readonly ToolStripMenuItem through = new(), focus = new(), autonomy = new(), languages = new();
    readonly Dictionary<ToolStripItem, string> trayKeys = new();
    Font? trayFont;
    double previous, refresh, saveAt, menuAt;
    bool esc, left, right, hidden;
    long lastClick;
    Point clickPos;
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    internal override nint CursorAt(Point p)
    {
        if (PassThrough || World.PointerDisabled || !profile.PetCursor || World.ExternalPress || menu.Visible ||
            (!World.Busy && guard.Contains(p) && clock.Elapsed.TotalSeconds < guardUntil)) return Cursors.Default.Handle;
        if (World.Busy && !World.Picking && !World.CanUseToy(p)) return Cursors.Default.Handle;
        return World.Pet.Cursor.Handle(DeviceDpi, World.Held || World.Picking);
    }

    public Desktop(Library library, Profile user, EventWaitHandle? signal = null)
    {
        Library = library; profile = user; recall = signal;
        Locale.Select(profile.Language);
        var pet = Library.Pets.Find(p => p.Id == profile.Pet) ??
                  Library.Pets.Find(p => p.Id == Data.DefaultPet) ?? Library.Pets[0];
        if (pet.Id != profile.Pet) profile.Stop(DateTimeOffset.UtcNow);
        var desk = profile.X.HasValue ? Screen.FromPoint(new Point(profile.X.Value, (profile.Y ?? 0) - 1)).WorkingArea : Screen.FromPoint(Cursor.Position).WorkingArea;
        World = new(profile, pet, desk);
        profile.Pet = pet.Id;
        menu = new(this);
        ringTarget = new(this);
        ringTarget.MouseDown += (_, e) => OnMouseDown(e);
        ringTarget.MouseUp += (_, e) => OnMouseUp(e);
        void Add(string key, Action run) => trayKeys.Add(trayMenu.Items.Add(T(key), null, (_, _) => run()), key);
        Add("tray.open", () => { if (PassThrough) ToggleThrough(); Popup(); });
        Add("tray.recall", Recall);
        trayKeys.Add(through, "through"); trayKeys.Add(focus, "focus"); trayKeys.Add(languages, "language");
        trayMenu.Items.Add(through); through.Click += (_, _) => ToggleThrough();
        trayMenu.Items.Add(focus); focus.Click += (_, _) => { profile.Focus = !profile.Focus; OptionsChanged(); };
        trayKeys.Add(autonomy, "roam.auto");
        trayMenu.Items.Add(autonomy); autonomy.Click += (_, _) => ToggleAutonomy();
        trayMenu.Items.Add(languages);
        foreach (var choice in Locale.Choices)
            languages.DropDownItems.Add(new ToolStripMenuItem(Locale.Native(choice), null, (_, _) => ChangeLanguage(choice)) { Tag = choice });
        trayMenu.Opening += (_, _) =>
        {
            focus.Checked = profile.Focus; through.Checked = PassThrough;
            autonomy.Checked = profile.AutonomousActivities; menu.Hide();
        };
        trayMenu.Items.Add(new ToolStripSeparator());
        Add("tray.folder", Browse);
        Add("tray.reload", Reload);
        Add("tray.exit", Close);
        tray = new() { ContextMenuStrip = trayMenu };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Recall(); };
        LocalizeTray();
        ChangeIcon();
        MouseDown += (_, e) =>
        {
            if (menu.Visible) { menu.Hide(); return; }
            if (guard.Contains(Cursor.Position) && !World.Busy && clock.Elapsed.TotalSeconds < guardUntil) return;
            if (World.Busy)
            {
                owned |= e.Button; inGamePress = true; World.HeldInZone = true; World.ExternalPress = false; World.Interacted();
                if (e.Button == MouseButtons.Right) cancelOnRelease = true;
                if (e.Button == MouseButtons.Left && !World.Picking) World.Press(Cursor.Position);
                Capture = true; return;
            }
            if (e.Button == MouseButtons.Right)
            {
                Popup();
            }
            else if (e.Button == MouseButtons.Left)
            {
                World.Press(Cursor.Position);
                Capture = World.Held || World.Picking;
            }
        };
        MouseUp += (_, e) =>
        {
            if ((owned & e.Button) != 0) EndPress(e.Button);
            else if (e.Button == MouseButtons.Left) ReleaseMouse();
        };
        MouseWheel += (_, e) => { if (!menu.Visible && !World.Busy && !inGamePress) Zoom(Math.Sign(e.Delta) * 16); };
        MouseCaptureChanged += (_, _) =>
        {
            if (!Capture && owned != MouseButtons.None && (owned & Control.MouseButtons) != 0)
                cancelOnRelease = true;
        };
        timer.Tick += (_, _) => Tick();
        art.Bounds = World.Area();
        Shown += (_, _) =>
        {
            clock.Start(); tray.Visible = true; World.Notify(T("welcome"), 3.6, "paw");
            if (Library.Warnings.Count > 0) Warn(string.Join("\n", Library.Warnings));
            Tick(); timer.Start();
        };
        StartPosition = FormStartPosition.Manual; Bounds = World.Area();
    }
    void EndPress(MouseButtons button)
    {
        owned &= ~button;
        if (button.HasFlag(MouseButtons.Left) && World.Picking && !cancelOnRelease) World.Release(Cursor.Position, false);
        if (owned != MouseButtons.None) return;
        World.HeldInZone = false;
        int r = Math.Max(10, SystemInformation.DoubleClickSize.Width);
        guard = new(Cursor.Position.X - r, Cursor.Position.Y - r, 2 * r, 2 * r);
        guardUntil = clock.Elapsed.TotalSeconds + SystemInformation.DoubleClickTime / 1000d;
        if (cancelOnRelease) { World.Cancel(); RenderLayers(); }
        cancelOnRelease = false; Capture = false;
    }
    void ClearInput()
    {
        World.Pet.Cursor.ReleaseIfCurrent();
        owned = MouseButtons.None; World.HeldInZone = false;
        cancelOnRelease = inGamePress = false; guard = Rectangle.Empty; guardUntil = 0;
        Capture = false;
        if (World.Busy) World.Cancel();
        if (World.Held) { World.Held = World.Dragging = false; World.Drop(); }
    }
    void LocalizeTray()
    {
        var previousFont = trayFont;
        trayMenu.Font = trayFont = new Font(Locale.FontName, 10);
        previousFont?.Dispose();
        foreach (var (item, key) in trayKeys) item.Text = T(key);
        foreach (ToolStripMenuItem option in languages.DropDownItems)
        {
            var code = (string)option.Tag!;
            option.Text = Locale.Native(code);
            option.Checked = profile.Language == code;
        }
        tray.Text = "desktoppet · " + World.Pet.DisplayName;
    }
    internal void ChangeLanguage(string choice)
    {
        if (!Locale.Choices.Contains(choice)) return;
        profile.Language = choice;
        Locale.Select(choice);
        LocalizeTray();
        World.Notify(T("notice.language", Locale.Native(Locale.Code)), 1.8);
        World.Save();
        if (menu.Visible) menu.Redraw();
    }
    void ChangeIcon()
    {
        using Bitmap b = new(64, 64, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) new Pose(new(32, 61), .35f, false, World.Pet.Frame("idle", 0)).Draw(g, World.Pet);
        var h = b.GetHicon();
        using var source = Icon.FromHandle(h);
        var next = (Icon)source.Clone(); DestroyIcon(h);
        tray.Icon = next; animal?.Dispose(); animal = next;
        tray.Text = "desktoppet · " + World.Pet.DisplayName;
    }
    void ReleaseMouse()
    {
        var pt = Cursor.Position;
        if (World.Held || World.Picking)
        {
            long now = Environment.TickCount64;
            bool twice = now - lastClick < SystemInformation.DoubleClickTime && Math.Abs(pt.X - clickPos.X) + Math.Abs(pt.Y - clickPos.Y) < 10;
            lastClick = World.Dragging || twice ? 0 : now; clickPos = pt;
            World.Release(pt, twice);
        }
        Capture = false;
    }
    internal void Popup()
    {
        if (World.Dragging || World.Air || World.TravelLocked || World.OnWall) return;
        if (World.InTransit && !World.Sitting && World.Action != "ledge_look") World.StandStill();
        left = Down(1); right = Down(2);
        if (World.Busy) World.Cancel();
        menu.Pop(new Point((int)World.X, (int)(World.Y - profile.Size * .42)));
    }
    public void Explore(string command)
    {
        World.ScanSurfaces();
        World.Command(command);
        scanAt = 0;
    }
    public void OptionsChanged()
    {
        World.ReconcileSettings(); World.Save(); scanAt = 0;
    }
    public void ToggleAutonomy()
    {
        profile.AutonomousActivities = !profile.AutonomousActivities;
        OptionsChanged();
    }
    public void Zoom(int delta)
    {
        if (World.Tracking && !World.HasWindow) return;
        profile.Size = Math.Clamp(profile.Size + delta, 80, 256);
        World.Clamp(); World.Save(); scanAt = 0;
    }
    public void ToggleLock()
    {
        profile.Locked = !profile.Locked;
        World.ReconcileSettings();
        if (!profile.Locked && World.Y < World.Desk.Bottom) World.Drop();
        World.Save();
    }
    public void ToggleStartup()
    {
        Startup.Toggle();
        if (Startup.Error != null) Warn(T("warn.boot", Startup.Error));
    }
    public void ToggleThrough()
    {
        ClearInput();
        PassThrough = !PassThrough;
        World.PointerDisabled = PassThrough;
        if (PassThrough) { menu.Hide(); World.Cancel(); }
        through.Checked = PassThrough; World.Notify(PassThrough ? T("through.on") : T("through.off"), icon: "pointer");
    }
    public void Recall()
    {
        menu.Hide(); ClearInput(); PassThrough = false; World.PointerDisabled = false;
        World.Detach();
        World.Cancel(); World.Held = World.Air = World.Dragging = false;
        World.Desk = Screen.FromPoint(Cursor.Position).WorkingArea;
        World.X = World.Desk.Right - 160; World.Y = World.Desk.Bottom; World.Right = false;
        World.Clamp(); World.Once("wave"); World.Save(); refresh = 0;
    }
    public void Browse()
    {
        try { Process.Start(new ProcessStartInfo(Library.PathRoot) { UseShellExecute = true }); }
        catch (Exception e) { Warn(e.Message); }
    }
    void Warn(string s) { Data.Log(s); tray.ShowBalloonTip(4000, "desktoppet", s[..Math.Min(210, s.Length)], ToolTipIcon.Info); }
    public void SelectPet(string id)
    {
        ClearInput();
        var pet = Library.Pets.Find(p => p.Id == id) ?? Library.Pets[0];
        bool change = World.Pet.Id != pet.Id;
        World.Cancel(); World.Save();
        if (change && profile.Active) profile.Stop(DateTimeOffset.UtcNow);
        profile.Pet = pet.Id;
        World = new(profile, pet, World.Desk);
        World.PointerDisabled = PassThrough;
        scanAt = refresh = 0;
        World.Step(clock.Elapsed.TotalSeconds, 0, Cursor.Position, true, true);
        World.Once("wave"); World.Notify(T("notice.selected", pet.DisplayName), icon: "paw");
        World.Save(); ChangeIcon();
    }
    public void Reload()
    {
        menu.Hide();
        try
        {
            var lib = new Library(Library.PathRoot);
            var old = Library; Library = lib; SelectPet(profile.Pet); old.Dispose();
            if (lib.Warnings.Count != 0) Warn(string.Join("\n", lib.Warnings));
            else World.Notify(T("packs", lib.Pets.Count));
        }
        catch (Exception e) { Warn(e.Message); }
    }
    void Tick()
    {
        bool wasHidden = hidden;
        double now = clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Clamp(now - previous, 0, .06); previous = now;
        if (now >= refresh)
        {
            refresh = now + .65;
            if (recall?.WaitOne(0) == true) Recall();
            if (!World.Dragging)
            {
                World.SetDisplays(DisplayArea.Current());
                var monitor = World.Crossing ? Screen.FromRectangle(World.Desk) :
                    Screen.FromPoint(new Point((int)Math.Floor(World.X), (int)World.Y - 1));
                if (World.Desk != monitor.WorkingArea)
                {
                    World.Desk = monitor.WorkingArea; scanAt = 0;
                    if (World.Busy) ClearInput();
                    if (!profile.Locked && !World.Tracking) World.Y = World.Desk.Bottom;
                    World.Clamp();
                }
                bool hide = profile.HideFull && Fullscreen(monitor.Bounds);
                if (hidden != hide) { hidden = hide; if (hide) { ClearInput(); menu.Hide(); ringTarget.Hide(); art.Hide(); Hide(); } else { Show(); scanAt = 0; } }
            }
        }
        if (hidden) { timer.Interval = 250; return; }
        var mouse = Cursor.Position;
        bool l = Down(1), r = Down(2), escape = (World.Busy || menu.Visible) && Down(27);
        if (escape && !esc)
        {
            menu.Hide();
            if (owned != MouseButtons.None) cancelOnRelease = true;
            else if (World.Busy) World.Cancel();
        }
        if (menu.Visible)
        {
            if ((l && !left || r && !right) && !menu.Frame.Contains(mouse)) menu.Hide();
            if (now >= menuAt) { menu.Redraw(); menuAt = now + .065; }
        }
        left = l; right = r; esc = escape;
        if (owned != MouseButtons.None)
        {
            var released = owned & ~Control.MouseButtons;
            if (released != MouseButtons.None) EndPress(released);
        }
        if (guardUntil <= now) { guard = Rectangle.Empty; inGamePress = owned != MouseButtons.None; }
        if (World.Held || (World.Picking && !inGamePress))
        {
            if (!l) ReleaseMouse();
            else if (World.Held && !profile.Locked) World.Desk = Screen.FromPoint(mouse).WorkingArea;
        }
        World.ExternalPress = Control.MouseButtons != MouseButtons.None && !World.Held && owned == MouseButtons.None;
        World.DpiScale = Math.Max(1, DeviceDpi / 96f);
        if (now >= scanAt && profile.ExploreMode > 0 && !profile.Locked)
        {
            World.ScanSurfaces();
            scanAt = now + (World.Crossing ? .25 : World.Tracking || World.Held ? .034 : World.Busy ? .25 : .70);
        }
        var previousDesk = World.Desk;
        World.Step(now, dt, mouse, menu.Visible || trayMenu.Visible, wasHidden);
        if (previousDesk != World.Desk) scanAt = refresh = 0;
        if (now >= saveAt && !World.Held && !World.Air) { World.Save(); saveAt = now + 15; }
        RenderLayers();
        timer.Interval = World.Moving ? 16 : menu.Visible ? 42 : World.HasWindow ? 35 : World.Sleeping ? 115 : profile.Focus ? 85 : 55;
    }
    internal void RenderLayers()
    {
        if (hidden || IsDisposed) return;
        var area = World.BodyBounds();
        var target = World.PlayArea;
        bool remote = World.Game?.Template == "pointer_enter" && !target.IsEmpty && !PassThrough;
        if (remote)
        {
            ringTarget.Present(target, g => World.PaintInput(g, target, Rectangle.Empty));
            if (!ringTarget.Visible) ringTarget.Show();
        }
        else
        {
            if (ringTarget.Visible) ringTarget.Hide();
            if (!target.IsEmpty) area = Rectangle.Union(area, target);
        }
        var extra = guard;
        if (!extra.IsEmpty)
        {
            if (Rectangle.Inflate(area, 500, 500).IntersectsWith(extra)) area = Rectangle.Union(area, extra);
            else extra = Rectangle.Empty;
        }
        Present(area, g => World.PaintInput(g, area, extra));
        art.Render(World);
        // Moving targets may cross a stationary pointer without a mouse-move message.
        var p = Cursor.Position;
        if (!menu.UpdateLocalCursor(p) && !ringTarget.UpdateLocalCursor(p) && !UpdateLocalCursor(p))
            World.Pet.Cursor.ReleaseIfCurrent();
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop(); timer.Dispose(); menu.Close(); menu.Dispose(); ringTarget.Dispose(); art.Close(); art.Dispose();
        World.Save(); tray.Visible = false; tray.Dispose(); trayMenu.Dispose(); animal?.Dispose();
        trayFont?.Dispose();
        base.OnFormClosed(e);
    }
}

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--window-peer")) return WindowChecks.Companion();
        if (args.Contains("--window-test")) return WindowChecks.Run();
        bool check = args.Contains("--verify") || args.Contains("--smoke") || args.Contains("--check-mod");
        try
        {
            if (args.Contains("--check-mod"))
                return Checks.ValidatePack(args.Length == 2 && args[0] == "--check-mod" ? args[1] : "");
            if (check) return Checks.Run(args.Contains("--smoke"));
            using var mutex = new Mutex(true, @"Local\desktoppet-personal-v1", out bool first);
            using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\desktoppet-recall-v1");
            if (!first) { signal.Set(); return 0; }
            Application.ThreadException += (_, e) => { Data.Log(e.Exception.ToString()); Application.Exit(); };
            var profile = Profile.Load();
            Locale.Select(profile.Language);
            using var library = new Library(Path.Combine(AppContext.BaseDirectory, "Pets"));
            using var window = new Desktop(library, profile, signal);
            Application.Run(window);
            if (library != window.Library) window.Library.Dispose();
            return 0;
        }
        catch (Exception ex)
        {
            Data.Log(ex.ToString());
            if (!check) MessageBox.Show(ex.Message, "desktoppet", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
