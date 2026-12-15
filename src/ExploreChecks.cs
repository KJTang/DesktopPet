using System.Drawing.Imaging;

namespace DesktopPet;

internal static class ExploreChecks
{
    public static void Run(Pet pet, Action<bool, string> test, string output)
    {
        var desk = new Rectangle(0, 0, 1280, 760);
        var edge = new WindowFace(81, new(210, 580, 750, 180), true, 154, 76);
        var high = new WindowFace(82, new(320, 408, 620, 140), true, 154, 19);
        var mouse = new Point(1, 1);
        Scene s = new(new Profile { ExploreMode = 1 }, pet, desk);
        void Map(params WindowFace[] windows) => s.Map.Rebuild(s.Desk, s.User.Size, windows, []);
        void Wait(double seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds * 50); i++) s.Step(s.Now + .02, .02f, mouse);
        }
        void Drag(float x, float y)
        {
            var target = new Point((int)x, (int)y - 50);
            s.Press(new((int)s.X, (int)s.Y - 50));
            for (int i = 0; i < 22; i++) s.Step(s.Now + .02, .02f, target);
            s.Release(target, false);
        }
        test(pet.Motions.Count >= 37, "37 action library: " + pet.Id);
        s.Map.Rebuild(new Rectangle(-1280, 0, 1280, 760), 128, [edge], [desk]);
        test(s.Map.Walls.Count == 1 && !s.Map.Walls[0].FaceRight, "monitor seam excluded at negative coordinates");
        Map(new(84, new(500, 390, 110, 270), false, 0, 4), edge);
        test(s.Map.Ledges.Count == 2 && !s.Map.Ledges.Any(l => l.Fits(555) || l.Fits(852)), "clipped surfaces exclude obstruction and controls");
        Map(edge);
        Drag(464, 573);
        test(s.HasWindow && s.Y == 580 && !s.Air, "low velocity drag snaps");
        s.Command("sit"); Wait(2);
        test(s.Sitting && s.Action == "sit_idle" && Math.Abs(s.Current.At(96, 168).Y - 580) < 2, "seat anchor follows surface");
        var shifted = edge with { Bounds = new(245, 560, 750, 180) };
        Map(shifted); Wait(.1);
        test(s.X == 499 && s.Y == 560 && s.Action == "balance", "moving window preserves local X and triggers balance");
        Wait(2);
        var narrow = shifted with { Bounds = new(245, 560, 420, 180) };
        Map(narrow); Wait(.1);
        test(s.HasWindow && s.X < 460 && s.Y == 560, "resized ledge nudges inward");
        s.Command("down"); Wait(1);
        test(!s.HasWindow && s.Y == desk.Bottom, "explicit down bypasses lower ledges");
        Map(edge); s.X = 421; s.Command("jump"); Wait(1.9);
        test(s.HasWindow && s.Y == 580, "one-hop rooftop landing");
        s.Activity(0); Map(); Wait(1.3);
        test(!s.HasWindow && s.Y == desk.Bottom && s.Task != null, "work survives removal");
        s.Activity(-1);
        Map(edge); s.X = 415; s.Command("jump"); Wait(.35); Map(); Wait(1.8);
        test(!s.HasWindow && s.Y == desk.Bottom && !s.Air, "disappearing jump target recovers");
        Map(edge, high); s.X = 470; s.Command("jump"); Wait(4);
        test(s.HasWindow && s.Y == 408, "two-hop route");
        s.Sleep(true); Map(edge); Wait(1.8);
        test(s.Y == 580 && s.HasWindow && s.Sleeping && s.ManualSleep, "fall onto next platform preserves manual nap");
        s.Wake(); s.Command("down"); Wait(1.4);
        Map(edge); s.X = 270; s.Command("climb"); Wait(1.5);
        test(s.OnWall, "grab and ascend exposed window side");
        Wait(4);
        test(s.HasWindow && s.Y == 580, "pull-up completes on top");
        s.Offer(pet.Foods[0]); Map(); Wait(1.6);
        test(!s.Busy && !s.HasWindow && s.Y == desk.Bottom, "abort feeding if support disappears");
        Map(); s.X = 110; s.Command("climb"); Wait(.8);
        test(s.OnWall && Math.Abs(s.Current.At(pet.Exploration.Grip[0], 70).X) < 3, "screen wall grip");
        Wait(9);
        test(!s.Tracking && s.Y == desk.Bottom, "wall slide and kick return safely");
        Map(edge);
        s.User.Locked = true; s.Command("jump"); Wait(1);
        test(!s.Tracking, "position lock overrides manual command");
        s.User.Locked = false;
        s.User.Focus = true; s.User.ExploreMode = 2; Wait(90);
        test(!s.Tracking, "focus suppresses travel");
        s.User.Focus = false; s.User.ExploreMode = 0;
        Drag(560, 580); Wait(1);
        test(!s.HasWindow && s.Y == desk.Bottom, "exploration disabled uses original floor");
        s = new(new Profile { ExploreMode = 1 }, pet, desk);
        s.X = 433; Map(edge);
        s.Y = 400; s.Drop(); Wait(.9);
        test(s.HasWindow && s.Y == 580, "fall catches platform from above");
        s.Command("down"); Wait(1);
        s.Command("jump"); Wait(2);
        s.Offer(pet.Foods[0]); s.Press(Point.Round(s.Toy)); Map(); Wait(.4);
        test(s.Busy && s.Picking, "moving support preserves held gesture");
        s.Release(mouse, false); Wait(1.6);
        test(!s.Busy && s.Y == desk.Bottom && s.Care.LastFood == null, "lost platform cancels gesture without feeding");
        s = new(new Profile { ExploreMode = 2 }, pet, desk); s.X = 420; Map(edge);
        Drag(455, 579); Wait(59.9);
        test(s.X == 455 && s.Y == 580, "manual placement protected for one minute");
        s.User.Locked = true; s.ReconcileSettings(); Map(); Wait(2);
        test(!s.HasWindow && s.Y == 580 && !s.Air, "locked screen position detaches from windows");
        s = new(new Profile { ExploreMode = 2 }, pet, desk);
        s.X = 480; Map(edge); s.ExternalPress = true; Wait(90);
        test(!s.Tracking && s.X == 480, "external drags suppress automatic movement");
        s = new(new Profile { ExploreMode = 2 }, pet, desk);
        Map(edge); s.X = 511;
        var config = pet.Exploration;
        pet.Exploration = new ExplorationOptions { Activity = 1, Behaviors = new() { { "climbWall", 0 }, { "jumpWindow", 100 } } };
        Wait(83);
        test(s.HasWindow && s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0, "autonomous jump with no care reward or cost");
        pet.Exploration = config;
        foreach (int width in new[] { 80, 128, 256 }) foreach (float dpi in new[] { 1, 1.25f, 1.5f, 2 })
        {
            s = new(new Profile { Size = width, X = -540, ExploreMode = 1 }, pet, new Rectangle(-1440, 0, 1440, 940));
            s.DpiScale = dpi;
            foreach (string template in new[] { "food", "pointer_enter", "throw_return", "chase" })
            {
                if (template == "food") s.Offer(pet.Foods[0]);
                else s.Play(new() { Template = template, Icon = "ring" });
                var a = s.PlayArea;
                Wait(.93);
                using var bmp = new Bitmap(a.Width, a.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp)) s.PaintInput(g, a, Rectangle.Empty);
                bool covered = true;
                for (int y = 0; y < a.Height; y += 11) for (int x = 0; x < a.Width; x += 13) covered &= bmp.GetPixel(x, y).A > 0;
                test(s.Busy && covered && a == s.PlayArea && a.Contains(Point.Round(s.Toy)) && s.Desk.Contains(a),
                    $"continuous input zone {template} {width}px at {dpi * 100}%");
                s.Cancel();
            }
        }
        s = new(new Profile { ExploreMode = 1 }, pet, desk);
        s.X = 900; s.Play(new() { Template = "pointer_enter", Icon = "ring" });
        var fixedZone = s.PlayArea;
        s.ExternalPress = true; Wait(1.4); s.ExternalPress = false;
        test(s.Score == 0, "external drag never scores");
        Wait(.8);
        using (var b = new Bitmap(fixedZone.Width, fixedZone.Height))
        {
            using var g = Graphics.FromImage(b);
            g.Clear(Ui.C("252331")); s.Draw(g, fixedZone);
            b.Save(Path.Combine(output, "game-area.png"));
        }
        s.Press(new(fixedZone.Left + 3, fixedZone.Top + 3));
        test(s.Score == 0 && !s.Held && !s.Picking, "empty click only swallowed");
        s.Press(Point.Round(s.Toy)); s.Press(Point.Round(s.Toy));
        test(s.Score == 1 && s.PlayArea == fixedZone, "double-click settles once, area stable between rings");
        Wait(31);
        test(!s.Busy, "idle game releases input zone");
    }
}
