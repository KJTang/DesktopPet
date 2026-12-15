using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace DesktopPet;

internal static partial class Ui
{
    public static Color C(string rgb) => ColorTranslator.FromHtml("#" + rgb);
    public static void Box(Graphics g, RectangleF r, Color c, float radius)
    {
        using SolidBrush b = new(c);
        var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillRoundedRectangle(b, r, new SizeF(radius, radius)); g.SmoothingMode = old;
    }
    public static void Label(Graphics g, string s, Font f, Color color, RectangleF rect, bool center = false)
    {
        using var b = new SolidBrush(color);
        using var fmt = new StringFormat
        {
            Alignment = center ? StringAlignment.Center : StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        float width = g.MeasureString(s, f, int.MaxValue, fmt).Width;
        if (width <= rect.Width || f.Size <= 10) g.DrawString(s, f, b, rect, fmt);
        else
        {
            using var small = new Font(f.FontFamily, Math.Max(10, f.Size * (rect.Width - 2) / width), f.Style, f.Unit);
            g.DrawString(s, small, b, rect, fmt);
        }
    }
}

internal sealed partial class PetMenu : Layer
{
    readonly Desktop host;
    readonly List<ButtonArea> targets = [];
    record ButtonArea(RectangleF R, Action Click);
    record Card(string Name, string Icon, string Detail, Action Click, bool Chosen = false, Pet? Portrait = null);
    string page = "home";
    int offset;
    float scale;
    const int W = 326, H = 446;
    static readonly string VersionLabel = "desktoppet   /   " + typeof(PetMenu).Assembly.GetName().Version!.ToString(2);
    Point corner;
    PointF mouse;
    MouseButtons menuPress;
    string? fontLocale;
    Font title = null!, normal = null!, info = null!;
    void UpdateFonts()
    {
        if (fontLocale == Locale.Code) return;
        title?.Dispose(); normal?.Dispose(); info?.Dispose();
        title = new(Locale.FontName, 18, FontStyle.Bold, GraphicsUnit.Pixel);
        normal = new(Locale.FontName, 14, FontStyle.Bold, GraphicsUnit.Pixel);
        info = new(Locale.FontName, 12, FontStyle.Regular, GraphicsUnit.Pixel);
        fontLocale = Locale.Code;
    }
    static readonly Color white = Ui.C("FFF7E9"), muted = Ui.C("AAA9BA"), night = Ui.C("22202D"), tile = Ui.C("302D40");
    Scene S => host.World;
    Pet P => S.Pet;
    internal override nint CursorAt(Point p)
    {
        if (!S.User.PetCursor || scale <= 0 || !Frame.Contains(p)) return Cursors.Default.Handle;
        var local = new PointF((p.X - corner.X) / scale, (p.Y - corner.Y) / scale);
        return targets.Any(b => b.R.Contains(local))
            ? P.Cursor.Handle(DeviceDpi, menuPress == MouseButtons.Left) : Cursors.Default.Handle;
    }
    public PetMenu(Desktop host)
    {
        this.host = host;
        MouseMove += (_, e) => MovePointer(new(e.X / scale, e.Y / scale));
        MouseLeave += (_, _) => MovePointer(new(-1, -1));
        MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right) { menuPress = e.Button; Capture = true; }
        };
        MouseUp += (_, e) =>
        {
            if (e.Button != menuPress) return;
            menuPress = MouseButtons.None;
            if (e.Button == MouseButtons.Right) { if (page != "home") Open("home"); else Hide(); return; }
            if (e.Button != MouseButtons.Left || !Frame.Contains(Cursor.Position)) return;
            var item = targets.LastOrDefault(b => b.R.Contains(e.X / scale, e.Y / scale));
            item?.Click();
        };
        MouseWheel += (_, e) => { if (e.Delta > 0 && offset > 0) offset -= PageSize; else if (e.Delta < 0 && offset + PageSize < Cards().Count) offset += PageSize; };
    }
    public void Pop(Point p)
    {
        var screen = Screen.FromPoint(p).WorkingArea;
        scale = Math.Min(Math.Clamp(host.DeviceDpi / 96f, 1f, 2.25f), Math.Min((screen.Width - 12f) / W, (screen.Height - 12f) / H));
        int width = (int)(scale * W), height = (int)(scale * H);
        int x = p.X + 20 + width < screen.Right ? p.X + 16 : p.X - width - 16;
        corner = new(Math.Clamp(x, screen.Left + 4, screen.Right - width - 4), Math.Clamp(p.Y - height + 40, screen.Top + 4, screen.Bottom - height - 4));
        MovePointer(new(-1, -1)); Open("home"); Show();
    }
    void Open(string name)
    {
        page = name;
        hoverMeter = -1;
        if (name == "settings") host.Startup.Refresh();
        offset = 0;
        Redraw();
    }
    public Rectangle Frame => new(corner, new Size((int)(W * scale), (int)(H * scale)));
    public void Redraw() { Present(Frame, g => { g.ScaleTransform(scale, scale); PaintMenu(g); }); }
    void Add(RectangleF r, Action click) => targets.Add(new(r, click));
    Action CloseDo(Action act) => () => { Hide(); act(); if (!host.IsDisposed && host.World.Busy) host.RenderLayers(); };
    string TimeLeft() => $"{(int)S.User.Remaining / 60:00}:{(int)S.User.Remaining % 60:00}";
    List<Card> Cards()
    {
        var list = new List<Card>();
        switch (page)
        {
            case "home":
                if (P.Foods.Count > 0) list.Add(new(P.FeedName, "bowl", T("food.count", P.Foods.Count), () => Open("food")));
                if (P.Games.Count > 0) list.Add(new(T("game"), "ball", T("game.count", P.Games.Count), () => Open("game")));
                if (P.Activities.Count > 0) list.Add(new(T("task"), "book", S.Task != null ? TimeLeft() : T("task.hint"), () => Open("task"), S.Task != null));
                list.Add(new(S.Sleeping ? T("wake") : T("rest"), "moon", S.Sleeping ? T("wake.hint") : T("rest.hint"), CloseDo(() => { if (S.Sleeping) S.Wake(); else S.Sleep(true); })));
                list.Add(new(T("explore"), "feather", T("explore.hint"), () => Open("explore")));
                list.Add(new(T("settings"), "gear", T("settings.hint"), () => Open("settings")));
                break;
            case "explore":
                void MoveTo(string label, string icon, string hint, string command) =>
                    list.Add(new(label, icon, hint, CloseDo(() => host.Explore(command))));
                MoveTo(T("jump"), "star", T("jump.hint"), "jump");
                MoveTo(T("climb"), "paw", T("climb.hint"), "climb");
                if (S.Sitting || S.Action == "ledge_look") MoveTo(T("stand"), "happy", T("stand.hint"), "rise");
                else MoveTo(T("sit"), "moon", T("sit.hint"), "sit");
                MoveTo(T("look"), "light", T("look.hint"), "look");
                MoveTo(T("down"), "home", T("down.hint"), "down");
                list.Add(new(T("motion"), "ball", T("motion.count", P.Motions.Count), () => Open("motion")));
                break;
            case "roam":
                var pref = S.User;
                list.Add(new(T("roam.mode"), "feather", new[] { T("roam.off"), T("roam.manual"), T("roam.normal"), T("roam.active") }[pref.ExploreMode], () =>
                {
                    pref.ExploreMode = (pref.ExploreMode + 1) % 4; host.OptionsChanged();
                }));
                list.Add(new(T("roam.wall"), "paw", pref.Walls ? T("on") : T("off"), () => { pref.Walls = !pref.Walls; host.OptionsChanged(); }, pref.Walls));
                list.Add(new(T("roam.ledge"), "moon", pref.Ledges ? T("on") : T("off"), () => { pref.Ledges = !pref.Ledges; host.OptionsChanged(); }, pref.Ledges));
                list.Add(new(T("roam.zone"), "ball", pref.ClearBorder ? T("border.strong") : T("border.light"), () => { pref.ClearBorder = !pref.ClearBorder; S.Save(); }));
                list.Add(new(T("click.size"), "pointer", new[] { T("click.small"), T("click.default"), T("click.large") }[pref.ClickSize], () =>
                {
                    pref.ClickSize = (pref.ClickSize + 1) % 3; S.Save();
                }));
                list.Add(new(T("click.cursor"), "paw", pref.PetCursor ? T("on") : T("off"), () =>
                {
                    pref.PetCursor = !pref.PetCursor; S.Save();
                }, pref.PetCursor));
                break;
            case "food":
                foreach (var f in P.Foods) list.Add(new(P.LabelOf(f), f.Icon, f.Roast != "" ? T("toastable") : f.OnDrop == "bat" ? T("toy") : T("feed.drag"), CloseDo(() => S.Offer(f))));
                break;
            case "game":
                foreach (var game in P.Games) list.Add(new(P.LabelOf(game), game.Variants.GetValueOrDefault(S.Effect) ?? game.Icon,
                    game.Template switch { "throw_return" => T("game.throw"), "chase" => T("game.chase"), _ => T("game.ring") }, CloseDo(() => S.Play(game))));
                break;
            case "task":
                if (S.Task != null) list.Add(new(T("task.stop"), "badge", T("task.keep"), CloseDo(() => S.Activity(-1)), true));
                foreach (var a in P.Activities)
                {
                    int index = P.Activities.IndexOf(a); bool current = S.User.TaskIndex == index;
                    list.Add(new(P.LabelOf(a), a.Icon, current ? T("remaining", TimeLeft()) : T("minutes", a.Minutes), CloseDo(() => { if (!current) S.Activity(index); }), current));
                }
                break;
            case "pets":
                list.Add(new(T("folder"), "home", T("folder.hint"), CloseDo(host.Browse)));
                list.Add(new(T("reload"), "spark", T("reload.hint"), CloseDo(host.Reload)));
                foreach (var a in host.Library.Pets) list.Add(new(a.DisplayName, "paw", a == P ? T("selected") : a.Title(S.User.Stage), CloseDo(() => host.SelectPet(a.Id)), a == P, a));
                break;
            case "motion":
                foreach (var (id, frames) in P.Motions)
                {
                    var label = MotionName(id);
                    list.Add(new(label, "paw", T("frames", frames.Length), CloseDo(() => S.Preview(id))));
                }
                break;
            case "settings":
                list.Add(new(T("smaller"), "paw", "−  16", () => host.Zoom(-16)));
                list.Add(new(T("larger"), "paw", "+  16", () => host.Zoom(16)));
                list.Add(new(T("focus"), "feather", S.User.Focus ? T("on") : T("focus.hint"), () => { S.User.Focus = !S.User.Focus; host.OptionsChanged(); }, S.User.Focus));
                list.Add(new(T("lock"), "home", S.User.Locked ? T("lock.on") : T("lock.off"), () => { host.ToggleLock(); }, S.User.Locked));
                list.Add(new(T("fullscreen"), "moon", S.User.HideFull ? T("fullscreen.on") : T("off"), () => { S.User.HideFull = !S.User.HideFull; S.Save(); }, S.User.HideFull));
                list.Add(new(T("through"), "pointer", T("through.hint"), CloseDo(host.ToggleThrough)));
                break;
            case "language":
                foreach (var code in Locale.Choices)
                {
                    bool selected = S.User.Language == code;
                    var hint = code == "auto" ? Locale.Native(Locale.Resolve("auto")) : selected ? T("language.current") : code;
                    list.Add(new(Locale.Native(code), selected ? "badge" : "note", hint, () => host.ChangeLanguage(code), selected));
                }
                break;
        }
        return list;
    }
    void DrawStatus(Graphics g)
    {
        var care = S.Care;
        void Meter(int i, string caption, double value, Color color)
        {
            int x = 15 + 102 * i;
            string key = i switch { 0 => "fullness", 1 => "mood", _ => "energy" };
            RectangleF hit = MeterBounds(i);
            Ui.Box(g, hit, page == key || hit.Contains(mouse) ? Ui.C("49415B") : tile, 11);
            Add(hit, () => Open(page == key ? "home" : key));
            Ui.Label(g, caption, info, white, new(x + 9, 94, 50, 24));
            Ui.Label(g, Math.Round(value).ToString(), info, color, new(x + 51, 94, 36, 24), true);
            Ui.Box(g, new(x + 10, 124, 72, 6), night, 3);
            float width = (float)value * .72f;
            if (width > .5f) Ui.Box(g, new(x + 10, 124, width, 6), color, Math.Min(3, width / 2));
        }
        Meter(0, T("fullness") + " ›", care.Fullness, Ui.C("FFC481"));
        Meter(1, T("mood") + " ›", care.Mood, Ui.C("FF9DAC"));
        Meter(2, T("energy") + " ›", care.Energy, Ui.C("91E3D6"));
    }

    void DrawSwitch(Graphics g, string icon, string label, string hint, bool on, Action toggle)
    {
        RectangleF row = new(14, 89, 298, 54);
        Ui.Box(g, row, row.Contains(mouse) ? Ui.C("474156") : tile, 12);
        Props.Draw(g, icon, 41, 116, 30, S.Now);
        Ui.Label(g, label, normal, white, new(64, 93, 182, 24));
        Ui.Label(g, hint, info, muted, new(64, 116, 184, 21));
        Ui.Box(g, new(250, 104, 46, 24), on ? P.Tint : Ui.C("59546B"), 12);
        Ui.Box(g, new(on ? 275 : 253, 107, 18, 18), on ? night : white, 9);
        Add(row, toggle);
    }

    public void PaintMenu(Graphics g, string? previewPage = null)
    {
        UpdateFonts();
        if (previewPage != null) page = previewPage;
        g.Clear(Color.FromArgb(2, 0, 0, 0));
        targets.Clear(); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Color accent = P.Tint;
        Ui.Box(g, new(0, 0, W, H), Ui.C("59536A"), 20);
        Ui.Box(g, new(1, 1, W - 2, H - 2), night, 19);
        if (HasMeterTip) DrawMeterTip(g);
        else DrawHeader(g, accent);
        RectangleF x = new(278, 17, 32, 32);
        Ui.Box(g, x, x.Contains(mouse) ? Ui.C("554A5A") : tile, 10);
        Ui.Label(g, "×", title, white, x, true); Add(x, Hide);
        DrawPage(g, accent);
    }
    void DrawHeader(Graphics g, Color accent)
    {
        Ui.Box(g, new(14, 14, 62, 62), Ui.C("3A3548"), 16);
        new Pose(new(45, 72), .30f, false, P.Frame("idle", S.Now)).Draw(g, P);
        string heading = page switch { "mood" => T("mood"), "fullness" => T("fullness"), "energy" => T("energy"), "motion" => T("motion"), "pets" => T("pets"), "settings" => T("settings.title"), "food" => P.FeedName, "game" => T("game"), "task" => T("task"), _ => P.DisplayName };
        if (page == "explore") heading = T("explore.title");
        if (page == "roam") heading = T("roam");
        if (page == "language") heading = T("language.title");
        Ui.Label(g, heading, title, white, new(88, 14, 175, 32));
        string sub = page switch
        {
            "language" => T("language.hint"),
            "home" => S.Task is { } a ? P.LabelOf(a) + "  ·  " + TimeLeft() : T("day", S.Tag, S.User.Days),
            "explore" => S.User.Locked ? T("explore.locked") : S.HasWindow ? T("explore.perch") : T("explore.drag"),
            "roam" => T("roam.hint"),
            "mood" => P.DisplayName + "  ·  " + S.Care.MoodName,
            "fullness" => P.DisplayName + "  ·  " + S.Care.FoodName,
            "energy" => P.DisplayName + "  ·  " + (S.Sleeping ? T("sleeping") : S.Care.EnergyName),
            "settings" => T("size", S.User.Size),
            "task" => T("task.total", S.Tag, (long)S.User.Total / 60),
            "food" => T("food.hint"),
            "game" => T("game.hint"),
            "motion" => T("motion.page", P.Motions.Count, offset / 6 + 1),
            _ => T("packs", host.Library.Pets.Count)
        };
        Ui.Label(g, sub, info, accent, new(88, 44, 192, 26));
    }
    void DrawPage(Graphics g, Color accent)
    {
        if (page == "settings")
            DrawSwitch(g, "light", T("boot"), host.Startup.Error != null ? T("boot.error") : host.Startup.Enabled ? T("boot.on") : T("boot.off"),
                host.Startup.Enabled, host.ToggleStartup);
        else if (page == "roam")
            DrawSwitch(g, "spark", T("roam.auto"), S.User.ExploreMode < 2 && S.User.AutonomousActivities ? T("roam.auto.paused") : T("roam.auto.hint"),
                S.User.AutonomousActivities, host.ToggleAutonomy);
        else DrawStatus(g);
        var cards = Cards();
        if (offset >= cards.Count) offset = 0;
        bool detail = page is "mood" or "fullness" or "energy";
        if (detail) DrawCarePage(g);
        for (int j = 0; j < PageSize && j + offset < cards.Count; j++)
        {
            var card = cards[j + offset]; int left = 14 + j % 2 * 153, top = 157 + j / 2 * 78;
            if (PageSize == 3)
            {
                DrawChoice(g, j, card);
                continue;
            }
            RectangleF rect = new(left, top, 145, 70);
            bool hover = rect.Contains(mouse);
            Ui.Box(g, rect, hover ? Ui.C("474156") : card.Chosen ? Ui.C("403A4F") : tile, 13);
            if (card.Portrait != null) new Pose(new(left + 26, top + 55), .24f, false, card.Portrait.Frame("idle", S.Now)).Draw(g, card.Portrait);
            else P.DrawItem(g, card.Icon, left + 26, top + 35, 34, S.Now);
            Ui.Label(g, card.Name, normal, card.Chosen || hover ? accent : white, new(left + 49, top + 10, 94, 26));
            Ui.Label(g, card.Detail, info, muted, new(left + 49, top + 34, 94, 24)); Add(rect, card.Click);
        }
        if (!detail && cards.Count <= (PageSize == 3 ? 2 : 4))
        {
            string note = page switch
            {
                "language" => T("language.note"),
                "task" => T("task.note"),
                "food" => T("food.note"),
                "pets" => T("pets.note"),
                "roam" => T("roam.note"),
                _ => T("game.note")
            };
            Ui.Label(g, note, info, muted, new(10, 319, 306, 48), true);
        }
        void Link(string s, int left, int w, Action click)
        {
            RectangleF r = new(left, 396, w, 34);
            if (r.Contains(mouse)) Ui.Box(g, r, tile, 9);
            Ui.Label(g, s, info, r.Contains(mouse) ? white : accent, r, true); Add(r, click);
        }
        if (page == "home")
        {
            Link(T("pets"), 14, 84, () => Open("pets"));
            Link(T("recall"), 121, 84, CloseDo(host.Recall));
            Link(T("exit"), 244, 62, CloseDo(host.Close));
        }
        else
        {
            Link(T("back"), 14, 76, () => Open(page switch { "motion" or "roam" => "explore", "language" => "settings", _ => "home" }));
            if (page == "settings") Link(T("language"), 100, 98, () => Open("language"));
            if (offset > 0) Link(T("previous"), 147, 75, () => offset -= PageSize);
            if (offset + PageSize < cards.Count) Link(T("next"), 233, 75, () => offset += PageSize);
            if (page is "explore" or "settings") Link(T("roam") + "  ›", 205, 106, () => Open("roam"));
            else if (cards.Count <= PageSize) Ui.Label(g, VersionLabel, info, muted, new(190, 396, 126, 34), true);
        }
    }
    protected override void Dispose(bool disposing) { if (disposing) { title?.Dispose(); normal?.Dispose(); info?.Dispose(); } base.Dispose(disposing); }
}
