using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace DesktopPet;

internal static class Ui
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
        g.DrawString(s, f, b, rect, fmt);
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
    Point corner;
    PointF mouse;
    MouseButtons menuPress;
    readonly Font title = new("Microsoft YaHei UI", 18, FontStyle.Bold, GraphicsUnit.Pixel),
        normal = new("Microsoft YaHei UI", 14, FontStyle.Bold, GraphicsUnit.Pixel),
        info = new("Microsoft YaHei UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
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
        MouseMove += (_, e) => mouse = new(e.X / scale, e.Y / scale);
        MouseLeave += (_, _) => mouse = new(-1, -1);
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
        mouse = new(-1, -1); Open("home"); Show();
    }
    void Open(string name)
    {
        page = name;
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
                if (P.Foods.Count > 0) list.Add(new(P.CareLabel, "bowl", $"{P.Foods.Count} 种选择", () => Open("food")));
                if (P.Games.Count > 0) list.Add(new("玩耍", "ball", $"{P.Games.Count} 个游戏", () => Open("game")));
                if (P.Activities.Count > 0) list.Add(new("陪我", "book", S.Task != null ? TimeLeft() : "学习 · 打工", () => Open("task"), S.Task != null));
                list.Add(new(S.Sleeping ? "叫醒" : "休息", "moon", S.Sleeping ? "伸个懒腰" : "原地打个盹", CloseDo(() => { if (S.Sleeping) S.Wake(); else S.Sleep(true); })));
                list.Add(new("探索", "feather", "跳跃 · 窗沿", () => Open("explore")));
                list.Add(new("设置", "gear", "大小 · 专注", () => Open("settings")));
                break;
            case "explore":
                void MoveTo(string label, string icon, string hint, string command) =>
                    list.Add(new(label, icon, hint, CloseDo(() => host.Explore(command))));
                MoveTo("跳上去", "star", "寻找窗沿", "jump");
                MoveTo("爬墙", "paw", "抓住侧边", "climb");
                if (S.Sitting || S.Action == "ledge_look") MoveTo("站起来", "happy", "结束休息", "rise");
                else MoveTo("坐一会儿", "moon", "留在原处", "sit");
                MoveTo("趴下", "light", "探头看看", "look");
                MoveTo("回到地面", "home", "跳下窗沿", "down");
                list.Add(new("动作预览", "ball", $"{P.Motions.Count} 组动作", () => Open("motion")));
                break;
            case "roam":
                var pref = S.User;
                list.Add(new("探索模式", "feather", new[] { "关闭", "仅手动", "标准", "活泼" }[pref.ExploreMode], () =>
                {
                    pref.ExploreMode = (pref.ExploreMode + 1) % 4; host.OptionsChanged();
                }));
                list.Add(new("攀爬", "paw", pref.Walls ? "已开启" : "已关闭", () => { pref.Walls = !pref.Walls; host.OptionsChanged(); }, pref.Walls));
                list.Add(new("窗沿停留", "moon", pref.Ledges ? "已开启" : "已关闭", () => { pref.Ledges = !pref.Ledges; host.OptionsChanged(); }, pref.Ledges));
                list.Add(new("游戏区", "ball", pref.ClearBorder ? "清晰边框" : "淡色角标", () => { pref.ClearBorder = !pref.ClearBorder; S.Save(); }));
                list.Add(new("点击范围", "pointer", new[] { "紧凑", "舒适", "宽松" }[pref.ClickSize], () =>
                {
                    pref.ClickSize = (pref.ClickSize + 1) % 3; S.Save();
                }));
                list.Add(new("专属指针", "paw", pref.PetCursor ? "已开启" : "已关闭", () =>
                {
                    pref.PetCursor = !pref.PetCursor; S.Save();
                }, pref.PetCursor));
                break;
            case "food":
                foreach (var f in P.Foods) list.Add(new(f.Label, f.Icon, f.Roast != "" ? "可烤制" : f.OnDrop == "bat" ? "拨着玩" : "送到嘴边", CloseDo(() => S.Offer(f))));
                break;
            case "game":
                foreach (var game in P.Games) list.Add(new(game.Label, game.Variants.GetValueOrDefault(S.Effect) ?? game.Icon,
                    game.Template switch { "throw_return" => "点击或拖放", "chase" => "移动再停下", _ => "光标穿过" }, CloseDo(() => S.Play(game))));
                break;
            case "task":
                if (S.Task != null) list.Add(new("结束陪伴", "badge", "保留已用时间", CloseDo(() => S.Activity(-1)), true));
                foreach (var a in P.Activities)
                {
                    int index = P.Activities.IndexOf(a); bool current = S.User.TaskIndex == index;
                    list.Add(new(a.Label, a.Icon, current ? "剩余 " + TimeLeft() : $"{a.Minutes} 分钟", CloseDo(() => { if (!current) S.Activity(index); }), current));
                }
                break;
            case "pets":
                list.Add(new("打开目录", "home", "添加宠物包", CloseDo(host.Browse)));
                list.Add(new("重新加载", "spark", "应用配置", CloseDo(host.Reload)));
                foreach (var a in host.Library.Pets) list.Add(new(a.Name, "paw", a == P ? "使用中" : a.Title(S.User.Stage), CloseDo(() => host.SelectPet(a.Id)), a == P, a));
                break;
            case "motion":
                foreach (var (id, frames) in P.Motions)
                {
                    var label = id switch { "idle" => "待机", "run" => "奔跑", "wave" => "招手", "jump" => "跳跃", "pet" => "摸头", "drag" => "被拎起", "fall" => "下落", "land" => "落地", "sleep" => "睡觉", "eat" => "进食", "chill" => "打寒颤", "blow" => "吹气", "catch" => "接球", "bump" => "顶球", "study" => "学习", "work" => "打工", "watch" => "观察", "play" => "玩耍", "stretch" => "伸懒腰", "curious" => "好奇", "full" => "吃饱", "nap" => "打盹", "wake" => "睡醒", _ => id };
                    label = id switch
                    {
                        "wall_grab" => "抓住墙壁",
                        "climb" => "交替攀爬",
                        "climb_look" => "攀爬回头",
                        "wall_slide" => "滑下",
                        "wall_jump" => "蹬墙跳",
                        "hang" => "双爪悬挂",
                        "peek" => "探头",
                        "pull_up" => "翻上窗沿",
                        "sit_down" => "坐下",
                        "sit_idle" => "晃晃腿",
                        "stand_up" => "起身",
                        "ledge_look" => "趴窗张望",
                        "balance" => "保持平衡",
                        "surprise_fall" => "突然抓空",
                        _ => label
                    };
                    list.Add(new(label, "paw", frames.Length + " 帧", CloseDo(() => S.Preview(id))));
                }
                break;
            case "settings":
                list.Add(new("缩小", "paw", "−  16", () => host.Zoom(-16)));
                list.Add(new("放大", "paw", "+  16", () => host.Zoom(16)));
                list.Add(new("专注模式", "feather", S.User.Focus ? "已开启" : "减少走动", () => { S.User.Focus = !S.User.Focus; host.OptionsChanged(); }, S.User.Focus));
                list.Add(new("锁定位置", "home", S.User.Locked ? "已锁定" : "允许拖放", () => { host.ToggleLock(); }, S.User.Locked));
                list.Add(new("全屏隐藏", "moon", S.User.HideFull ? "已开启" : "已关闭", () => { S.User.HideFull = !S.User.HideFull; S.Save(); }, S.User.HideFull));
                list.Add(new("鼠标穿透", "pointer", "从托盘恢复", CloseDo(host.ToggleThrough)));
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
            RectangleF hit = new(x, 89, 92, 54);
            Ui.Box(g, hit, page == key || hit.Contains(mouse) ? Ui.C("49415B") : tile, 11);
            Add(hit, () => Open(page == key ? "home" : key));
            Ui.Label(g, caption, info, white, new(x + 9, 94, 50, 24));
            Ui.Label(g, Math.Round(value).ToString(), info, color, new(x + 51, 94, 36, 24), true);
            Ui.Box(g, new(x + 10, 124, 72, 6), night, 3);
            float width = (float)value * .72f;
            if (width > .5f) Ui.Box(g, new(x + 10, 124, width, 6), color, Math.Min(3, width / 2));
        }
        Meter(0, "饱食度 ›", care.Fullness, Ui.C("FFC481"));
        Meter(1, "心情 ›", care.Mood, Ui.C("FF9DAC"));
        Meter(2, "精力 ›", care.Energy, Ui.C("91E3D6"));
    }

    void DrawStartup(Graphics g)
    {
        RectangleF row = new(14, 89, 298, 54);
        bool on = host.Startup.Enabled;
        Ui.Box(g, row, row.Contains(mouse) ? Ui.C("474156") : tile, 12);
        Props.Draw(g, "light", 41, 116, 30, S.Now);
        Ui.Label(g, "开机启动", normal, white, new(64, 93, 160, 24));
        Ui.Label(g, host.Startup.Error != null ? "无法访问启动目录" : on ? "已开启 · 登录后自动运行" : "已关闭 · 仅限当前用户",
            info, muted, new(64, 116, 184, 21));
        Ui.Box(g, new(250, 104, 46, 24), on ? P.Tint : Ui.C("59546B"), 12);
        Ui.Box(g, new(on ? 275 : 253, 107, 18, 18), on ? night : white, 9);
        Add(row, host.ToggleStartup);
    }

    public void PaintMenu(Graphics g, string? previewPage = null)
    {
        if (previewPage != null) page = previewPage;
        g.Clear(Color.FromArgb(2, 0, 0, 0));
        targets.Clear(); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Color accent = P.Tint;
        Ui.Box(g, new(0, 0, W, H), Ui.C("59536A"), 20);
        Ui.Box(g, new(1, 1, W - 2, H - 2), night, 19);
        Ui.Box(g, new(14, 14, 62, 62), Ui.C("3A3548"), 16);
        new Pose(new(45, 72), .30f, false, P.Frame("idle", S.Now)).Draw(g, P);
        string heading = page switch { "mood" => "心情", "fullness" => "饱食度", "energy" => "精力", "motion" => "动作预览", "pets" => "我的宠物", "settings" => "桌面设置", "food" => P.CareLabel, "game" => "玩耍", "task" => "陪我", _ => P.Name };
        if (page == "explore") heading = "桌面探索";
        if (page == "roam") heading = "探索设置";
        Ui.Label(g, heading, title, white, new(88, 14, 175, 32));
        string sub = page switch
        {
            "home" => S.Task is { } a ? a.Label + "  ·  " + TimeLeft() : S.Tag + "  ·  第 " + S.User.Days + " 天",
            "explore" => S.User.Locked ? "当前位置已锁定" : S.HasWindow ? "正在窗沿上" : "拖到亮线处也能站上去",
            "roam" => "点探索模式可循环切换",
            "mood" => P.Name + "  ·  " + S.Care.MoodName,
            "fullness" => P.Name + "  ·  " + S.Care.FoodName,
            "energy" => P.Name + "  ·  " + (S.Sleeping ? "睡觉中" : S.Care.EnergyName),
            "settings" => $"显示大小   {S.User.Size} px",
            "task" => $"{S.Tag}  ·  累计 {(long)S.User.Total / 60} 分钟",
            "food" => "选好后可以拖动食物",
            "game" => "右键宠物可收起玩具",
            "motion" => $"{P.Motions.Count} 组动作 · 第 {offset / 6 + 1} 页",
            _ => $"已加载 {host.Library.Pets.Count} 个宠物包"
        };
        Ui.Label(g, sub, info, accent, new(88, 44, 192, 26));
        RectangleF x = new(278, 17, 32, 32);
        Ui.Box(g, x, x.Contains(mouse) ? Ui.C("554A5A") : tile, 10);
        Ui.Label(g, "×", title, white, x, true); Add(x, Hide);
        if (page == "settings") DrawStartup(g);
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
                "task" => "两项共享成长时间，随时可以结束。",
                "food" => "不拖动也能喂，稍等片刻就好。",
                "pets" => "修改宠物包后，点「重新加载」。",
                "roam" => "游戏区内点空也会拦住点击。",
                _ => "随时右键结束，没有失败惩罚。"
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
            Link("我的宠物", 14, 84, () => Open("pets"));
            Link("回到角落", 121, 84, CloseDo(host.Recall));
            Link("退出", 244, 62, CloseDo(host.Close));
        }
        else
        {
            Link("‹   返回", 14, 76, () => Open(page == "motion" ? "explore" : page == "roam" ? "explore" : "home"));
            if (offset > 0) Link("上一页", 147, 75, () => offset -= PageSize);
            if (offset + PageSize < cards.Count) Link("下一页", 233, 75, () => offset += PageSize);
            if (page is "explore" or "settings") Link("探索设置  ›", 205, 106, () => Open("roam"));
            else if (cards.Count <= PageSize) Ui.Label(g, "desktoppet   /   0.4", info, muted, new(190, 396, 126, 34), true);
        }
    }
    protected override void Dispose(bool disposing) { if (disposing) { title.Dispose(); normal.Dispose(); info.Dispose(); } base.Dispose(disposing); }
}
