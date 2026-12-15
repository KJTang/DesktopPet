namespace DesktopPet;

internal static class StatusChecks
{
    public static void Run(Pet pet, Action<bool, string> test, string output)
    {
        var desk = new Rectangle(-1600, -200, 1600, 960);
        Scene Fresh(int size = 128) => new(new Profile { Size = size, X = -800 }, pet, desk);
        static void Hover(Scene s, Point p)
        {
            for (int i = 0; i < 12; i++) s.Step(s.Now + .02, .02f, p);
        }
        static void Shot(Scene s, string file)
        {
            var area = s.Area();
            using var image = new Bitmap(area.Width, area.Height);
            using var g = Graphics.FromImage(image);
            g.Clear(Ui.C("E5E2EB"));
            s.Draw(g, area);
            image.Save(file, System.Drawing.Imaging.ImageFormat.Png);
        }
        var scene = Fresh();
        test(scene.StatusBadges().Length == 0, "healthy pet has no care badges");
        scene.Care.Change(-43, -16, -51);
        var badges = scene.StatusBadges();
        test(badges.Select(b => b.Kind).SequenceEqual([Scene.Status.Hungry, Scene.Status.Sad, Scene.Status.Tired]),
            "three simultaneous care badges");
        var saved = Locale.Code;
        try
        {
            foreach (string language in new[] { "zh-Hans", "en", "ja" })
            {
                Locale.Select(language);
                foreach (var badge in badges)
                {
                    Hover(scene, badge.Center);
                    var tip = scene.StatusTip(badge);
                    test(!tip.IsEmpty && desk.Contains(tip) && scene.Area().Contains(tip) &&
                        badges.All(b => !b.Bounds.IntersectsWith(tip)) && badges.Count(b => !scene.StatusTip(b).IsEmpty) == 1,
                        $"hover shows one visible tooltip {language} {badge.Kind}");
                    Shot(scene, Path.Combine(output, $"{language}-status-{badge.Kind}.png"));
                }
            }
        }
        finally { Locale.Select(saved); }
        Hover(scene, new(-1200, 80));
        test(badges.All(b => scene.StatusTip(b).IsEmpty) && scene.Care.Gains.Count == 0 &&
            scene.Care.Costs.Count == 0 && scene.Care.LastTouch == null, "leaving badges clears hover without rewards");
        scene.Care.Change(10, 15, 15);
        test(scene.StatusBadges().Length == 3, "badges stay until recovery threshold");
        scene.Care.Change(2, 0, 0);
        test(scene.StatusBadges().Select(b => b.Kind).SequenceEqual([Scene.Status.Sad, Scene.Status.Tired]),
            "food badge clears independently");
        scene.Care.Change(0, 2, 2);
        test(scene.StatusBadges().Length == 0, "all badges clear on recovery");

        scene = Fresh();
        scene.Care.Change(0, 0, -56);
        test(scene.StatusText(Scene.Status.Tired).Effect == T("status.drained"), "exhaustion explains movement restriction");
        scene.Step(.02, .02f, default);
        scene.Care.Change(0, 0, 30);
        test(!scene.Care.Tired && scene.StatusBadges().Single().Kind == Scene.Status.Tired &&
            scene.StatusText(Scene.Status.Tired).Help == T("status.autoWake"), "automatic nap explains wake threshold after fatigue clears");
        scene.Wake();
        test(scene.StatusBadges().Length == 0, "wake clears automatic sleep badge");
        scene.Care.Change(0, 0, -25); scene.Sleep(true);
        test(scene.StatusText(Scene.Status.Tired).Help == T("status.manualWake"), "manual rest explains click to wake");

        foreach (int size in new[] { 80, 128, 256 })
        foreach (float dpi in new[] { 1f, 1.5f, 2f })
        {
            scene = Fresh(size);
            scene.DpiScale = dpi;
            scene.Care.Change(-43, -16, -51);
            foreach (var corner in new[] { desk.Location, new Point(desk.Right, desk.Bottom) })
            {
                scene.X = corner.X; scene.Y = corner.Y; scene.Clamp();
                var row = scene.StatusBadges();
                Hover(scene, row[^1].Center);
                var tip = scene.StatusTip(row[^1]);
                test(!tip.IsEmpty && desk.Contains(tip) && scene.Area().Contains(tip) &&
                    row.All(b => desk.Contains(b.Bounds) && scene.Area().Contains(b.Bounds) && !b.Bounds.IntersectsWith(tip)),
                    $"care badges inside work area {size}px {dpi * 100}% {corner}");
            }
        }
        scene = Fresh();
        scene.Care.Change(-43, -16, 0);
        scene.Offer(pet.Foods[0]);
        test(scene.Busy && scene.StatusBadges().Length == 0, "care badges stay out of the play area");
    }
}
