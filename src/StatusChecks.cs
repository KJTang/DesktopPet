namespace DesktopPet;

internal static class StatusChecks
{
    public static void Run(Library library, Action<bool, string> test, string output)
    {
        var saved = Locale.Code;
        using var host = new Desktop(library, new Profile { HideFull = false });
        using var menu = new PetMenu(host);
        var world = host.World;
        var desk = new Rectangle(-1600, -200, 1600, 960);
        Scene Fresh(int size = 128) => new(new Profile { Size = size, X = -800 }, world.Pet, desk);
        using var panel = new Bitmap(326, 446);
        using var canvas = Graphics.FromImage(panel);
        void Hover(int index)
        {
            var r = PetMenu.MeterBounds(index);
            var p = new PointF(r.Left + 30, r.Top + 20);
            menu.MovePointer(p);
            world.Step(world.Now + .22, .02f, Point.Round(p), menu: true);
            menu.PaintMenu(canvas, "home");
        }
        test(world.MeterTip(0).Effect == T("status.fed") && world.MeterTip(1).Effect == T("status.calm") &&
             world.MeterTip(2).Effect == T("status.awake"), "healthy meters have their own advice");
        world.Care.Change(-43, -16, -51);
        test(world.PopupBounds.IsEmpty, "low stats do not create permanent desktop icons");
        try
        {
            foreach (string language in new[] { "zh-Hans", "en", "ja" })
            {
                Locale.Select(language);
                foreach (int index in new[] { 0, 1, 2 })
                {
                    Hover(index);
                    string help = index switch { 0 => "status.food", 1 => "status.mood", _ => "status.rest" };
                    test(menu.HasMeterTip && world.MeterTip(index).Help == T(help), $"meter hover {language} {index}");
                    panel.Save(Path.Combine(output, $"{language}-meter-{index}.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                menu.PaintMenu(canvas, "roam");
                test(!menu.HasMeterTip, "no meter tip over switches " + language);
                menu.MovePointer(new(-1, -1));
                menu.PaintMenu(canvas, "home");
                test(!menu.HasMeterTip && world.Care.Gains.Count == 0 && world.Care.Costs.Count == 0 &&
                     world.Care.CueDelay == 0, "leaving a meter clears tip without rewards or prompts " + language);

                var scene = Fresh();
                scene.Care.Change(-43, -16, 0);
                scene.Step(8.1, .02f, default);
                var area = scene.Area();
                test(scene.Care.CueDelay == 1200 && scene.NoticeText == null && !scene.PopupBounds.IsEmpty &&
                    area.Contains(scene.PopupBounds), "combined need uses only icons " + language);
                using var shot = new Bitmap(area.Width, area.Height);
                using var g = Graphics.FromImage(shot);
                g.Clear(Ui.C("E5E2EB")); scene.Draw(g, area);
                shot.Save(Path.Combine(output, $"{language}-reaction.png"), System.Drawing.Imaging.ImageFormat.Png);
                var notice = Fresh();
                notice.Notify(T("notice.roast"), icon: "grill");
                test(notice.NoticeText == T("notice.roast") && !notice.PopupBounds.IsEmpty, "localized system notice " + language);
                g.ResetTransform(); g.Clear(Ui.C("E5E2EB")); notice.Draw(g, notice.Area());
                shot.Save(Path.Combine(output, $"{language}-notice.png"), System.Drawing.Imaging.ImageFormat.Png);
                for (int i = 0; i < 220; i++) scene.Step(scene.Now + .02, .02f, default);
                test(scene.PopupBounds.IsEmpty && scene.Care.Hungry && scene.Care.Feeling == "sad" &&
                    scene.Care.CueDelay > 1190, "bubble expires while need and cooldown persist " + language);
            }
        }
        finally { Locale.Select(saved); }

        world.Care.Change(10, 15, 15);
        test(world.MeterTip(0).Help == T("status.food") && world.MeterTip(1).Help == T("status.mood") &&
            world.MeterTip(2).Help == T("status.rest"), "meter advice respects recovery thresholds");
        world.Care.Change(2, 0, 0);
        test(world.MeterTip(0).Help == T("food.threshold") && world.MeterTip(1).Help == T("status.mood"),
            "meter advice updates independently");
        world.Care.Change(0, 35, 2);
        test(world.MeterTip(1).Effect == T("status.happy") && world.MeterTip(2).Effect == T("status.awake"),
            "happy and rested advice after recovery");
        var s = Fresh();
        s.Care.Change(0, 0, -56);
        test(s.MeterTip(2).Effect == T("status.drained"), "exhaustion explains movement restriction");
        s.Step(.02, .02f, default); s.Care.Change(0, 0, 30);
        test(!s.Care.Tired && s.MeterTip(2).Help == T("status.autoWake"), "automatic nap shows wake threshold");
        test(s.NoticeText == null && !s.PopupBounds.IsEmpty, "automatic sleep uses only an icon");
        s.Wake();
        test(s.NoticeText == null && !s.PopupBounds.IsEmpty, "waking uses only an icon");
        s.Sleep(true);
        test(s.NoticeText == null && !s.PopupBounds.IsEmpty, "manual rest uses only an icon");
        test(s.MeterTip(2).Help == T("status.manualWake"), "manual rest explains click to wake");
        s = Fresh();
        s.User.Focus = true; s.Care.Change(-50, -20, 0);
        s.Step(9, .02f, default);
        test(s.PopupBounds.IsEmpty && s.Care.CueDelay == 0, "focus suppresses spontaneous reactions");
        foreach (var (kind, food, mood, energy) in new[]
        {
            ("hunger", -43, 0, 0), ("low mood", 0, -16, 0), ("high mood", 0, 35, 0), ("fatigue", 0, 0, -51)
        })
        {
            s = Fresh();
            s.Care.Change(food, mood, energy);
            s.Notify(T("welcome"), 10);
            s.Step(8.1, .02f, default);
            test(s.NoticeText == null && !s.PopupBounds.IsEmpty, $"icon-only {kind} replaces earlier notice");
        }
        s = Fresh();
        s.Offer(new Item { Kind = "snack", Icon = "berry", Animation = "eat" });
        test(s.NoticeText == T("notice.feed"), "feeding instructions use system notice");
        for (int i = 0; i < 30; i++) s.Step(s.Now + .02, .02f, Point.Round(s.Current.Mouth));
        test(s.Care.LastSnack != null && s.NoticeText == null && !s.PopupBounds.IsEmpty, "eating replaces instructions with an icon");
        s.Cancel();
        foreach (int size in new[] { 80, 128, 256 })
        foreach (float dpi in new[] { 1f, 1.5f, 2f })
        {
            s = Fresh(size); s.DpiScale = dpi;
            foreach (var corner in new[] { desk.Location, new Point(desk.Right, desk.Top),
                         new Point(desk.Left, desk.Bottom), new Point(desk.Right, desk.Bottom) })
            {
                s.X = corner.X; s.Y = corner.Y; s.Clamp();
                s.Notify(T("notice.roast"), icon: "grill");
                var notice = s.PopupBounds;
                s.ShowReaction("bowl");
                var bubble = s.PopupBounds;
                test(!notice.IsEmpty && desk.Contains(notice) && !bubble.IsEmpty && desk.Contains(bubble) &&
                    s.Area().Contains(bubble) && s.NoticeText == null && bubble.Width < notice.Width,
                    $"notice and compact icon bubble in bounds {size}px {dpi * 100}% {corner}");
            }
        }
    }
}
