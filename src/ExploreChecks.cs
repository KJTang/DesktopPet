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
        s.Play(new() { Template = "throw_return", Icon = "star" }); s.Press(Point.Round(s.Toy)); Map(); Wait(.4);
        test(s.Busy && s.Picking, "moving support preserves held gesture");
        s.Release(mouse, false); Wait(1.6);
        test(!s.Busy && s.Y == desk.Bottom && s.Care.LastGame == null, "lost platform cancels throw without rewards");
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
        CheckUnattended(pet, desk, test);
        CheckAutonomy(pet, desk, test, output);
        foreach (int width in new[] { 80, 128, 256 }) foreach (float dpi in new[] { 1, 1.25f, 1.5f, 2 })
        {
            s = new(new Profile { Size = width, X = -540, ExploreMode = 1 }, pet, new Rectangle(-1440, 0, 1440, 940));
            s.DpiScale = dpi;
            foreach (string template in new[] { "food", "pointer_enter", "throw_return", "chase" })
            {
                if (template == "food") s.Offer(new Item { Icon = "sugar", Roast = "toasted" });
                else s.Play(new() { Template = template, Icon = "ring" });
                Wait(.93);
                var a = s.PlayArea;
                if (template == "chase")
                {
                    test(a.IsEmpty && s.Busy, $"chase has no blocking field {width}px at {dpi * 100}%");
                    s.Cancel(); continue;
                }
                using var bmp = new Bitmap(a.Width, a.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp)) s.PaintInput(g, a, Rectangle.Empty);
                bool covered = true;
                for (int y = 0; y < a.Height; y += 11) for (int x = 0; x < a.Width; x += 13) covered &= bmp.GetPixel(x, y).A > 0;
                test(s.Busy && covered && a.Contains(Point.Round(template == "food" ? s.Grill : s.Toy)) && s.Desk.Contains(a),
                    $"continuous input zone {template} {width}px at {dpi * 100}%");
                s.Cancel();
            }
        }
        s = new(new Profile { ExploreMode = 1 }, pet, desk);
        s.X = 900; s.Play(new() { Template = "pointer_enter", Icon = "ring" });
        s.ExternalPress = true; Wait(1.4); s.ExternalPress = false;
        test(s.Score == 0, "external drag never scores");
        Wait(.8);
        var fixedZone = s.PlayArea;
        using (var b = new Bitmap(desk.Width, desk.Height))
        {
            using var g = Graphics.FromImage(b);
            g.Clear(Ui.C("252331")); s.Draw(g, desk);
            g.ResetTransform(); s.DrawFlyingToy(g, desk);
            b.Save(Path.Combine(output, "game-area.png"));
        }
        s.Press(new(fixedZone.Left + 3, fixedZone.Top + 3));
        test(s.Score == 0 && !s.Held && !s.Picking, "empty click only swallowed");
        s.Press(Point.Round(s.Toy)); s.Press(Point.Round(s.Toy));
        test(s.Score == 1 && s.PlayArea == fixedZone, "double-click settles once, area stable between rings");
        Wait(31);
        test(!s.Busy, "idle game releases input zone");
    }

    static void CheckUnattended(Pet pet, Rectangle desk, Action<bool, string> test)
    {
        // Use the real pack and the same conditions as a long-running session.
        // A previous care cue can still be cooling down when the pet is idle.
        Scene Fresh()
        {
            var scene = new Scene(new Profile { X = desk.Right - 175 }, pet, desk);
            scene.Care.Change(-43, -16, -17);
            scene.Care.CueDelay = 600;
            return scene;
        }
        static void Wait(Scene s, Point p, int ticks)
        {
            for (int i = 0; i < ticks; i++) s.Step(s.Now + .02, .02f, p);
        }
        var s = Fresh();
        var away = new Point(100, 240);
        float initial = s.X;
        Wait(s, away, 395);
        test(s.X == initial && s.Care.Hungry && s.Care.Feeling == "sad", "unattended pet waits for idle threshold");
        Wait(s, away, 60);
        test(s.Action == "run" && initial - s.X is > 60 and < 100, "hungry and sad pet takes a gentle walk without pointer motion");
        Wait(s, new(600, 240), 5);
        test(s.Exploring && !s.Right, "pointer pursuit can take over a gentle walk");
        Wait(s, away, 4400);
        test(s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0 && s.Care.LastTouch == null &&
            s.Care.Mood == 24 && s.Care.Fullness < 29 && s.Care.Energy < 58, "unattended activity preserves care rules");

        s = Fresh();
        Wait(s, Point.Round(s.Current.At(pet.Head[0], pet.Head[1])), 455);
        test(s.GrabbingPointer && s.Care.LastTouch == null, "stationary pointer over head permits a swipe without a touch reward");
        s = Fresh();
        s.Care.CueDelay = 0;
        Wait(s, away, 700);
        test(s.X != initial && s.Care.CueDelay > 0, "a care cue can play before the first walk");
        s = Fresh();
        s.SetDisplays([new(desk, desk), new(new(-1280, 6, 1280, 760), new(-1280, 6, 1280, 760))]);
        Wait(s, new(-700, 180), 800);
        test(s.Desk.Left < 0 && s.X < 0, "hungry and sad pet reaches a stationary pointer's screen");
        s = Fresh(); s.User.AutonomousActivities = false;
        Wait(s, away, 4500);
        test(s.X == initial && s.Action == "idle", "disabled autonomy suppresses scheduled walks");
        s = Fresh(); s.Care.Change(0, 0, -40);
        Wait(s, away, 550);
        test(s.Sleeping && s.X == initial, "sleep takes priority over unattended walks");
    }

    static void CheckAutonomy(Pet pet, Rectangle desk, Action<bool, string> test, string output)
    {
        var actions = pet.IdleActions;
        var options = pet.Exploration;
        // Remove random walks and choices so the simulated pointer is the only cue.
        pet.IdleActions = ["watch"];
        pet.Exploration = new() { Activity = 1, Behaviors = new() { ["jumpWindow"] = 0 } };
        try
        {
            Scene Fresh() => new(new Profile { X = 540 }, pet, desk);
            var s = Fresh();
            void Wait(int ticks, int x = 80, int y = 210, bool menu = false)
            {
                for (int i = 0; i < ticks; i++) s.Step(s.Now + .02, .02f, new(x, y), menu);
            }
            void Chase()
            {
                Wait(450);
                test(s.X == 540 && !s.Exploring, "stationary pointer does not attract pet");
                Wait(25, 1100);
                test(s.X > 610 && s.Right && s.Action == "run" && s.Exploring, "idle pet chases moving pointer");
            }
            Chase();
            Wait(60, 330, 710);
            test(!s.Right && s.X > 330 + s.BodyPadding + s.User.Size / 2 && s.X < 460,
                "chase reverses and stops short of the pointer");
            float stopped = s.X;
            Wait(25, 330, 710);
            test(s.GrabbingPointer && s.X == stopped, "arriving near the pointer enables a grab even during chase cooldown");
            Wait(120, 1040);
            test(s.X == stopped && s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0 && s.Care.LastTouch == null,
                "pointer response cools down without settling a game or touch");
            s = Fresh(); Chase();
            s.ExternalPress = true; stopped = s.X; Wait(5, 1000);
            test(!s.Exploring && stopped == s.X, "external press interrupts pursuit before the next step");
            s = Fresh(); Chase();
            s.User.AutonomousActivities = false; s.ReconcileSettings();
            stopped = s.X; Wait(120, 300);
            test(!s.Exploring && stopped == s.X && s.Action == "idle", "turning off autonomy stops pursuit immediately");
            s = Fresh(); Wait(450); Wait(28, 600, 540);
            test(!s.GrabbingPointer, "brief hover does not start a grab");
            Wait(18, 603, 542);
            test(s.Right && s.Action == "catch" && s.GrabbingPointer && s.X == 540 && s.Care.Gains.Count == 0,
                "hover above head with minor jitter triggers directed grab");
            s.User.AutonomousActivities = false; s.ReconcileSettings();
            test(s.Action == "idle", "switch stops pointer grab");
            s.Preview("catch"); Wait(4);
            test(s.Action == "catch", "switch preserves explicit preview of same motion");
            s = Fresh(); Wait(450); Wait(20, 666, 696); Wait(22, 424, 685);
            test(!s.GrabbingPointer, "moving to a different point restarts dwell");
            Wait(24, 424, 685);
            test(s.GrabbingPointer && !s.Right && s.Action == "catch", "side hover reaches left without requiring a preceding chase");
            bool repeated = false;
            Wait(50, 424, 685);
            for (int i = 0; i < 520; i++) { Wait(1, 424, 685); repeated |= s.GrabbingPointer; }
            test(!repeated && s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0, "parked pointer triggers once without settling");
            Wait(5); Wait(45, 670, 694);
            test(s.GrabbingPointer && s.Right, "leaving and returning permits another grab");
            CheckSwipe(s, new(670, 694), test, output);
            s = Fresh(); s.User.Focus = true; Wait(600, 655, 696);
            test(!s.GrabbingPointer && s.Action == "idle", "focus suppresses nearby grabs");
            s = Fresh(); Wait(450); Wait(25, 660, 688, menu: true); Wait(40, 660, 688);
            test(!s.GrabbingPointer, "menu clears pending dwell");
            s = Fresh(); Wait(450); Wait(40, 540, 140); Wait(12, 1100, 690);
            test(s.X > 630 && s.Exploring, "unreachable overhead target does not spend the chase cooldown");
            var wide = new Rectangle(-3840, 0, 3840, 2160);
            s = new(new Profile { X = -170, Size = 80, ClickSize = 2 }, pet, wide);
            s.DpiScale = 2;
            s.Care.Change(-43, -16, 0); s.Care.CueDelay = 600;
            Wait(450, -600, 10); Wait(200, -3700, 2100);
            test(s.Exploring && s.Action == "run" && s.X < -1800, "long chase continues after the old 3.5 second cutoff");
            for (int i = 0; i < 550 && !s.GrabbingPointer; i++) Wait(1, -3700, 2100);
            test(s.GrabbingPointer && s.X > -3700 + s.User.Size / 2 + s.BodyPadding && s.X < -3600,
                "slowed pet reaches a distant pointer with a safe gap on a 4K screen");
            s = Fresh(); Wait(455, menu: true); Wait(100, 1100); Wait(120);
            test(s.X == 540 && !s.Exploring, "menu interaction restarts idle delay");
            s = Fresh(); Chase(); Wait(1, -10);
            test(!s.Exploring, "pointer leaving work area ends pursuit");

            var near = new WindowFace(41, new(410, 575, 270, 185), true, 0, 7);
            var active = new WindowFace(42, new(810, 350, 450, 410), true, 154, 8);
            void Map(nint id) => s.Map.Rebuild(desk, 128, [near, active], [], id);
            s = Fresh(); Map(active.Id); Wait(450); Wait(10, 1100, 280);
            for (int i = 0; i < 720 && !s.GrabbingPointer; i++) Wait(1, 1100, 280);
            test(s.Support?.Face == active && s.GrabbingPointer && s.X < 1020 && s.X > 970,
                "pursuit resumes on a reachable ledge and stops beside the cursor");
            Wait(50, 1100, 280);
            Wait(2300, 1100, 280);
            Wait(240, 100, 680);
            test(!s.HasWindow && !s.Air && s.X is > 180 and < 220,
                "chase leaves a ledge and continues along the floor to a safe distance");
            void Climb()
            {
                s = Fresh(); Map(active.Id);
                for (int i = 0; i < 4100 && !s.OnWall; i++) Wait(1);
                test(s.OnWall && s.X > 740 && s.Right, "exposed foreground wall preferred over nearer window and screen");
            }
            Climb(); Wait(470);
            test(s.Support?.Face == active && s.Sitting && s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0,
                "foreground climb ends with a seat and no care settlement");
            Climb(); Wait(50); Map(near.Id); Wait(90);
            test(!s.Tracking && s.Y == desk.Bottom, "foreground change during ascent returns to ground");
            Climb(); Wait(50); s.User.AutonomousActivities = false; s.ReconcileSettings(); Wait(90);
            test(!s.Tracking && s.Y == desk.Bottom, "disable mid-climb leaves no suspended pet");
            s = Fresh(); s.User.AutonomousActivities = false; Map(active.Id);
            Wait(450); Wait(4000, 1100);
            test(s.X == 540 && !s.Tracking && s.Action == "idle", "master switch suppresses idle actions and travel");
            s.Command("jump"); Wait(125);
            test(s.Support?.Face == near, "manual jump still works with autonomous activities disabled");
            s = Fresh(); s.User.ExploreMode = 1; Map(active.Id); Wait(450); Wait(4000, 1100);
            test(s.X == 540 && !s.Tracking, "manual mode suppresses cursor pursuit and foreground visits");
            s = Fresh(); s.User.Walls = false;
            pet.Exploration.Behaviors["jumpWindow"] = 100;
            var low = active with { Bounds = new(810, 595, 450, 165) };
            s.Map.Rebuild(desk, 128, [near, low], [], low.Id);
            Wait(4200);
            test(s.Support?.Face == low, "foreground jump fallback when climbing is off");
            s.Map.Rebuild(desk, 128, [near, low with { CanStand = false }], [], low.Id);
            test(s.Map.Foreground == null, "unsuitable foreground has no visit target");
            CheckDisplays(pet, test);
        }
        finally { pet.IdleActions = actions; pet.Exploration = options; }
    }

    static void CheckSwipe(Scene s, Point target, Action<bool, string> test, string output)
    {
        var area = new Rectangle((int)s.X - 120, (int)s.Y - 212, 320, 224);
        using var shot = new Bitmap(area.Width, area.Height);
        using var mask = new Bitmap(area.Width, area.Height);
        using var canvas = Graphics.FromImage(shot);
        using var input = Graphics.FromImage(mask);
        bool clear = true;
        float reach = 0;
        for (int i = 0; i < 60 && s.GrabbingPointer; i++)
        {
            input.ResetTransform(); input.Clear(Color.Transparent);
            s.PaintInput(input, area, Rectangle.Empty);
            clear &= mask.GetPixel(target.X - area.X, target.Y - area.Y).A == 0;
            if (s.Current.Foot.X - s.X > reach)
            {
                reach = s.Current.Foot.X - s.X;
                canvas.ResetTransform(); canvas.Clear(Ui.C("363445"));
                s.Draw(canvas, area);
                Props.Draw(canvas, "pointer", target.X, target.Y, 24, 0);
            }
            s.Step(s.Now + .02, .02f, target);
        }
        test(clear && reach > 10 && !s.GrabbingPointer && s.Current.Foot.X == s.X && s.Care.LastTouch == null,
            "grab extends toward the pointer, leaves its hotspot free and retracts");
        shot.Save(Path.Combine(output, "pointer-grab.png"), ImageFormat.Png);
    }

    static void CheckDisplays(Pet pet, Action<bool, string> test)
    {
        static DisplayArea Monitor(int x, int y, int width, int height, int bar = 0) =>
            new(new(x, y, width, height), new(x, y, width, height - bar));
        static Point Center(DisplayArea d) => new(d.Work.Left + d.Work.Width / 2, d.Work.Top + d.Work.Height / 2);
        Scene Fresh(DisplayArea start, params DisplayArea[] layout)
        {
            Scene scene = new(new Profile { X = start.Work.Right - 140 }, pet, start.Work);
            scene.SetDisplays(layout);
            return scene;
        }
        static void Wait(Scene s, Point p, int ticks)
        {
            for (int i = 0; i < ticks; i++) s.Step(s.Now + .02, .02f, p);
        }
        void Walk(string name, bool continuous, params DisplayArea[] path)
        {
            var s = Fresh(path[0], path.Reverse().ToArray());
            var p = Center(path[^1]);
            var seen = new List<Rectangle> { s.Desk };
            bool smooth = true;
            Wait(s, p, 405);
            for (int i = 0; i < 3000 && s.Crossing; i++)
            {
                var old = new PointF(s.X, s.Y);
                Wait(s, p, 1);
                smooth &= Math.Abs(s.X - old.X) < 10 && Math.Abs(s.Y - old.Y) < 10;
                if (s.Desk != seen[^1]) seen.Add(s.Desk);
            }
            test(!s.Crossing && s.Y == path[^1].Work.Bottom && path[^1].Work.Contains((int)s.X, (int)s.Y - 1) &&
                seen.SequenceEqual(path.Select(d => d.Work)) && smooth == continuous &&
                s.Care.Gains.Count == 0 && s.Care.Costs.Count == 0, $"screen walk {name}");
        }
        var main = Monitor(0, 0, 2560, 1440, 48);
        var left = Monitor(-2560, 6, 2560, 1440, 48);
        var portrait = Monitor(2560, -580, 1080, 1920, 80);
        var top = Monitor(2800, -1780, 1920, 1200, 32);
        Walk("offset left, negative origin", true, main, left);
        Walk("offset right", true, left, main);
        Walk("four monitors via landscape and portrait", true, left, main, portrait, top);
        Walk("down, then across two seams", true, top, portrait, main, left);
        Walk("corner only", false, main, Monitor(-900, -900, 900, 900));
        Walk("virtual gap", false, main, Monitor(3000, 0, 1024, 768));
        Walk("L shape avoids empty quadrant", true, left, main, Monitor(0, -1080, 1920, 1080));
        var sideBar = new DisplayArea(new(2560, 0, 1600, 1200), new(2620, 0, 1540, 1200));
        Walk("side taskbar", true, main, sideBar);
        var seam = Fresh(main, left, main);
        for (int i = 0; i < 750 && seam.X > 5; i++) Wait(seam, Center(left), 1);
        var bounds = seam.BodyBounds();
        using (var mask = new Bitmap(bounds.Width, bounds.Height))
        {
            using var g = Graphics.FromImage(mask);
            seam.PaintInput(g, bounds, Rectangle.Empty);
            bool Hit(int x, int y) => mask.GetPixel(x - bounds.Left, y - bounds.Top).A > 0;
            int feet = main.Work.Bottom;
            test(seam.Crossing && Enumerable.Range(feet - 110, 105).Any(y => Hit(-5, y) && Hit(5, y)) &&
                !Hit(5, feet + 1) && !Hit(-5, left.Work.Bottom + 1), "seam accepts both body halves but excludes each taskbar");
        }
        seam.Press(new(0, main.Work.Bottom - 50));
        test(seam.Held && !seam.Crossing, "press takes control during a crossing");
        var s = Fresh(main, left, main);
        Wait(s, Center(main), 450); Wait(s, new(110, 200), 10);
        test(s.Action == "run" && !s.Crossing, "local chase starts before seam");
        Wait(s, Center(left), 1);
        test(s.Crossing, "ongoing chase can cross a monitor boundary");
        Wait(s, Center(left), 300);
        test(s.Desk == left.Work && s.X < -100, "chase continues after crossing");
        Wait(s, Center(left), 150);
        test(Math.Abs(s.X - Center(left).X) is > 80 and < 115, "cross-screen chase reaches the pointer column with clearance");
        s = Fresh(main, left, main);
        Wait(s, new(-12, 1340), 750);
        test(s.Desk == main.Work && !s.Crossing && s.X >= 64 && s.X < 130, "seam landing does not cover a parked cursor");
        s = Fresh(main, left, main);
        Wait(s, Center(main), 450); Wait(s, new(110, 200), 10);
        Wait(s, Center(left), 50); Wait(s, new(600, 1320), 250);
        test(s.Desk == main.Work && Math.Abs(s.X - 600) is > 80 and < 115, "crossing pursuit follows pointer back onto the source monitor");
        s = Fresh(main, main, left);
        Wait(s, Center(left), 450);
        s.SetDisplays([main]);
        test(!s.Crossing && s.Desk == main.Work && s.Y == main.Work.Bottom, "destination unplugged while walking");
        s = Fresh(main, main, left);
        Wait(s, Center(left), 450);
        s.SetDisplays([left]);
        test(!s.Crossing && left.Work.Contains((int)s.X, (int)s.Y - 1), "source unplugged while walking");
        s = Fresh(main, main, left); Wait(s, Center(left), 450);
        s.User.AutonomousActivities = false; s.ReconcileSettings();
        var stopped = s.X;
        Wait(s, Center(left), 400);
        test(!s.Crossing && s.X == stopped && s.Desk == main.Work, "master switch stops cross-screen travel");
        s = Fresh(main, main, left);
        s.User.ExploreMode = 1; Wait(s, Center(left), 600);
        test(!s.Crossing && s.Desk == main.Work, "manual mode prevents crossing");
        s = Fresh(main, main, left);
        Wait(s, Center(main), 450); Wait(s, Center(left), 40);
        test(!s.Crossing, "brief pointer visit does not start a trip");
        Wait(s, Center(left), 50); s.ExternalPress = true;
        Wait(s, Center(left), 1);
        test(!s.Crossing && s.Desk == main.Work, "external drag interrupts a screen walk");
        s = Fresh(portrait, portrait, top);
        Wait(s, Center(top), 480);
        test(s.Crossing && s.Action == "climb", "stacked route uses climbing animation");
        s.User.Focus = true; s.ReconcileSettings(); Wait(s, Center(top), 120);
        test(!s.Tracking && s.Y == portrait.Work.Bottom, "focus during vertical transit lands safely");
        s = Fresh(main, main, left);
        var face = new WindowFace(56, new(-850, 1230, 800, 160), true, 154, 99);
        void Scan() => s.Map.Rebuild(s.Desk, s.User.Size, [face], [], face.Id);
        Scan();
        for (int i = 0; i < 4500 && !s.HasWindow; i++)
        {
            var desk = s.Desk;
            Wait(s, Center(main), 1);
            if (s.Desk != desk) Scan();
        }
        test(s.Desk == left.Work && s.Support?.Face == face, "keyboard focus leads to remote foreground ledge");
    }

    // Exercise the live topology with isolated scenes and synthetic points only.
    public static void CheckDesktopLayout(Pet pet, Action<bool, string> test)
    {
        var layout = DisplayArea.Current().Where(d => d.Fits(128)).Distinct().ToArray();
        foreach (var start in layout)
        foreach (var end in layout)
        {
            if (start.Work == end.Work) continue;
            var s = new Scene(new Profile(), pet, start.Work);
            s.SetDisplays(layout);
            var p = new Point(end.Work.Left + end.Work.Width / 2, end.Work.Top + end.Work.Height / 2);
            for (int i = 0; i < 6000 && (s.Desk != end.Work || s.Crossing); i++)
                s.Step(s.Now + .04, .04f, p);
            test(s.Desk == end.Work && !s.Crossing && s.Y == end.Work.Bottom,
                $"live display layout {start.Work} to {end.Work}");
        }
    }
}
