namespace DesktopPet;

internal static class PlayChecks
{
    public static void Run(Pet pet, Action<bool, string> check, string output)
    {
        var home = new Rectangle(0, 0, 1920, 1080);
        var left = new Rectangle(-1600, 40, 1600, 900);
        Scene Fresh()
        {
            var scene = new Scene(new Profile { X = 1500, AutonomousActivities = false }, pet, home);
            scene.SetDisplays([new(home, home), new(left, left)]);
            return scene;
        }
        var s = Fresh();
        void Wait(int ticks, Point p)
        {
            for (int i = 0; i < ticks; i++) s.Step(s.Now + .02, .02f, p);
        }
        void Shot(string name, Rectangle area)
        {
            using var image = new Bitmap(area.Width, area.Height);
            using var g = Graphics.FromImage(image);
            g.Clear(Ui.C("363445"));
            s.Draw(g, area); g.ResetTransform();
            if (s.ShowFlyingToy) s.DrawFlyingToy(g, area);
            image.Save(Path.Combine(output, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        var remote = new Point(-1350, 350);
        var mouth = Point.Round(s.Current.Mouth);
        var roast = pet.Foods.First(f => f.Roast != "");
        s.Offer(roast);
        Wait(170, remote);
        check(s.Toy == remote && s.NeedsGrill && !s.Picking && s.Care.LastFood == null,
            "food follows pointer across screens without a press or automatic bite");
        Wait(50, mouth);
        check(s.NeedsGrill && s.Care.LastFood == null, "raw food cannot be eaten");
        var grill = Point.Round(s.Grill);
        Wait(35, grill); Wait(3, remote); Wait(40, grill);
        check(s.NeedsGrill, "leaving the grill interrupts toasting");
        Shot("grill", new(1250, 820, 470, 260));
        Wait(25, grill);
        check(!s.NeedsGrill && s.Effect == "" && s.Care.LastFood == null, "toasting alone grants nothing");
        s.Cancel();
        check(!s.Busy && !s.ShowFlyingToy && s.PlayArea.IsEmpty && s.Care.LastSnack == null, "cancel clears grill and cursor food");

        var star = new Item { Template = "throw_return", Icon = "star", Rounds = 2 };
        s.Play(star);
        s.Press(Point.Round(s.Toy)); Wait(12, remote);
        check(s.Picking && s.Toy == remote && s.Area().Width < 700 && s.FlyingToyBounds().Width < 200,
            "long drag uses two small visual layers");
        s.Release(remote, false);
        Wait(45, remote);
        check(s.Score == 0 && s.X < 1300 && s.Toy.X < 0 && !s.CanUseToy(remote), "throw scores only on retrieval");
        for (int i = 0; i < 410 && s.Score == 0; i++) Wait(1, remote);
        bool guarded = true;
        for (int i = 0; i < 28; i++)
        {
            Wait(1, remote);
            guarded &= s.PlayArea.Contains(Point.Round(s.Toy)) && !s.CanUseToy(Point.Round(s.Toy));
        }
        check(guarded, "return corridor stays protected until the next throw");
        Wait(6, remote);
        check(s.Desk == left && s.X < -1250 && s.Score == 1 && s.CanUseToy(Point.Round(s.Toy)) &&
            s.Care.LastGame == null, "pet crosses screens and picks up a distant star");
        var start = Point.Round(s.Toy);
        s.Press(start);
        Wait(1, new(start.X + 100, start.Y - 100));
        var release = Point.Round(s.Toy);
        s.Release(release, false); Wait(5, release);
        check(s.Toy.X > release.X && s.Toy.Y < release.Y && s.Score == 1, "flick momentum carries star beyond release");
        for (int i = 0; i < 400 && s.Busy; i++) Wait(1, release);
        check(s.Desk == home && s.X > 0, "throw momentum and pet both cross back over the seam");
        check(!s.Busy && s.Score == 2 && s.Care.Costs.Count == 1 && s.Care.Gains.Count == 1 &&
            s.Care.Mood == 60, "two-round fetch awards 20 only after final pickup");

        var chase = new Item { Template = "chase", Icon = "light", Rounds = 2 };
        s = Fresh(); s.Play(chase);
        Wait(10, new(1200, 300)); Wait(400, new(-860, 120));
        check(s.Desk == left && Math.Abs(s.X + 860) < 90 && s.Score == 0, "firefly crosses screens without scoring far overhead");
        Wait(120, new(-860, 880));
        check(s.Score == 1, "catch requires vertical proximity");
        Wait(150, new(-860, 880));
        check(s.Score == 1 && s.Care.LastGame == null, "parked pointer cannot finish multiple rounds");
        s.Cancel();

        s = Fresh();
        var ledge = new WindowFace(11, new(480, 420, 1010, 660), true, 154, 77);
        s.Map.Rebuild(home, s.User.Size, [ledge], []);
        s.Play(chase);
        var high = new Point(900, 345);
        Wait(5, new(1450, 500));
        for (int j = 0; j < 400 && !s.OnWall; j++) Wait(1, high);
        check(s.OnWall && s.Score == 0, "firefly leads pet to an exposed window side");
        Wait(510, high);
        check(s.Support?.Face == ledge && s.Score == 1, "firefly caught after climbing onto a window");
        Wait(250, new(1450, 1010));
        check(s.Y == home.Bottom && s.Score == 2 && s.Care.Costs.Count == 1, "pet descends to follow the light");

        s = Fresh(); s.Map.Rebuild(home, s.User.Size, [ledge], []); s.Play(chase);
        Wait(5, new(1450, 500));
        for (int j = 0; j < 400 && !s.OnWall; j++) Wait(1, high);
        Wait(45, high); s.Cancel(); Wait(90, high);
        check(!s.Tracking && !s.Busy && s.Y == home.Bottom && s.Care.LastGame == null, "cancel climb lands without settling");

        s = Fresh(); s.Play(star);
        s.Press(Point.Round(s.Toy)); Wait(12, remote); s.Release(remote, false);
        Wait(30, remote); s.Cancel(); Wait(100, remote);
        check(!s.Busy && !s.Tracking && s.Score == 0 && s.Care.LastGame == null && !s.ShowFlyingToy,
            "cancel remote fetch stops movement and removes toy without payment");

        s = Fresh(); s.Play(new() { Template = "pointer_enter", Icon = "ring", Rounds = 2 });
        var away = new Point(1, 1);
        Wait(100, away);
        check(s.Toy.X < 800 && s.Toy.Y < 600 && s.PlayArea.Width < 200, "ring travels outside the original local field");
        Wait(1, Point.Round(s.Toy)); Wait(140, away);
        check(s.Score == 1 && left.Contains(Point.Round(s.Toy)) && s.CanUseToy(Point.Round(s.Toy)), "next ring can be clicked on another monitor");
        s.Press(Point.Round(s.Toy)); Wait(90, away);
        check(!s.Busy && s.Score == 2 && s.Care.Costs.Count == 1, "remote ring settles once and releases input");
    }
}
