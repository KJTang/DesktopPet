using System.Drawing.Imaging;

namespace DesktopPet;

internal static class Checks
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern nint WindowFromPoint(Point p);
    public static int ValidatePack(string path)
    {
        string directory = Path.GetFullPath("artifacts");
        Directory.CreateDirectory(directory);
        string report = Path.Combine(directory, "mod-check.json");
        var issues = new List<string>();
        string? id = null;
        try
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Usage: --check-mod <pet-directory>");
            using var pet = Pet.Load(Path.GetFullPath(path), issues);
            id = pet.Id;
            foreach (var item in pet.Foods.Concat(pet.Games).Concat(pet.Activities))
            {
                if (item.OnDrop is not ("eat" or "bat")) issues.Add($"Unknown onDrop on {item.Label}");
                if (item.Fullness is < -100 or > 100 || item.Energy is < -100 or > 100 || item.Mood is < -100 or > 100)
                    issues.Add($"Care value out of range on {item.Label}");
            }
            if (pet.Head[0] is < 0 or >= 192 || pet.Head[1] is < 0 or >= 208)
                issues.Add("Head outside cell");
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        File.WriteAllText(report, System.Text.Json.JsonSerializer.Serialize(new { id, ok = issues.Count == 0, issues }, Data.Json));
        return issues.Count == 0 ? 0 : 2;
    }
    public static int Run(bool live)
    {
        var dest = Path.GetFullPath(Path.Combine("artifacts", live ? "smoke" : "checks"));
        Data.Root = Path.Combine(dest, "isolated-profile"); Directory.CreateDirectory(dest);
        string report = Path.Combine(dest, "result.txt");
        File.WriteAllText(report, "");
        void Expect(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            File.AppendAllText(report, "PASS  " + name + "\n");
        }
        try
        {
            using var lib = new Library(Path.Combine(AppContext.BaseDirectory, "Pets"));
            var cat = lib.Pets.Single(p => p.Id == "mochi");
            foreach (string id in new[] { "mochi", "sprig", "taro" })
            {
                var sample = lib.Pets.Single(p => p.Id == id);
                Expect(sample.Motions.Count >= 37 && sample.Foods.Count >= 2 && sample.Games.Count >= 2 &&
                    sample.Activities.Count >= 2, $"ready-to-play sample: {id}");
            }
#if PERSONAL
            var fire = lib.Pets.Single(p => p.Id == Data.DefaultPet);
#else
            var fire = lib.Pets.Single(p => p.Id == "sprig");
#endif
            Expect(fire.Motions.Count >= 23 && cat.Motions.Count >= 23, "motion packs");
            var testLogin = new LoginStart(Path.Combine(dest, "test-login"), Path.Combine(AppContext.BaseDirectory, "desktoppet.exe"));
            if (testLogin.Enabled) testLogin.Toggle();
            Expect(testLogin.Error == null && !testLogin.Enabled, "startup initially off in isolated directory");
            testLogin.Toggle();
            Expect(testLogin.Error == null && testLogin.Enabled, "write and read test shortcut " + testLogin.Error);
            testLogin.Toggle();
            Expect(testLogin.Error == null && !testLogin.Enabled, "remove test shortcut");
            Profile profile = new();
            var start = DateTimeOffset.UtcNow.AddMinutes(-30);
            profile.Start(0, 600, start); profile.Stop(start.AddMinutes(6));
            profile.Start(1, 600, start); profile.Advance(start.AddMinutes(4));
            Expect(profile.Stage == 1 && profile.Total == 600, "combined time and single title");
            profile.Save(); profile = Profile.Load(); profile.Save(); profile = Profile.Load();
            Expect(profile.Total == 960 && !profile.Active, "offline time capped and credited once");
            profile.GetNeeds("first").Change(-120, 90, 60);
            profile.Save();
            var restored = Profile.Load();
            Expect(restored.GetNeeds("first") is { Fullness: 0, Mood: 100, Energy: 100 } &&
                   restored.GetNeeds("second").Fullness == 72, "per-pet needs persist, clamp and do not decay offline");
            var desk = new Rectangle(0, 0, 1280, 720);
            CareChecks.Run(Expect, cat, desk);
            PlayChecks.Run(fire, Expect, dest);
            ExploreChecks.Run(lib.Pets.Single(p => p.Id == Data.DefaultPet), Expect, dest);
            if (live) ExploreChecks.CheckDesktopLayout(lib.Pets.Single(p => p.Id == Data.DefaultPet), Expect);
            PointerChecks.Run(Expect, lib.Pets.Single(p => p.Id == Data.DefaultPet), dest);
            foreach (string condition in new[] { "hungry", "happy", "sad", "tired" })
            {
                var testScene = new Scene(new(), cat, desk);
                var care = testScene.Care;
                if (condition == "hungry") care.Fullness = 20;
                if (condition == "happy") care.Mood = 95;
                if (condition == "sad") care.Mood = 20;
                if (condition == "tired") care.Energy = 20;
                care.Change(0, 0, 0);
                testScene.Step(9, .02f, new Point(4, 4));
                string expected = condition == "tired" ? "nap" : cat.Reactions[condition].Animation;
                Expect(testScene.Action == expected, "idle reaction " + condition);
            }
            profile = new();
            var scene = new Scene(profile, fire, desk);
            var away = new Point(110, 100);
            double now = 0;
            void Wait(int steps, Point? at = null)
            {
                for (int i = 0; i < steps; i++) scene.Step(now += .02, .02f, at ?? away);
            }
            scene.Press(new((int)scene.X, 655)); Wait(4, new(810, 411));
            scene.Release(new(810, 411), false); Wait(115);
            Expect(!scene.Air && !scene.Dragging && scene.Y == desk.Bottom, "drag and ballistic landing");
            scene.X = 875; scene.Activity(0);
            double beforeFood = scene.Care.Fullness;
            scene.Offer(fire.Foods.Single(f => f.Icon == "berry")); Wait(50);
            Expect(scene.Care.Fullness <= beforeFood, "no feeding reward before eating");
            Expect(profile.Paused, "feeding pauses active companion timer");
            Wait(20, Point.Round(scene.Current.Mouth)); Wait(100);
            Expect(scene.Effect == "frost" && !scene.Busy && !profile.Paused, "iceberry triggers temporary effect and resumes timer");
            Expect(scene.Care.Fullness > beforeFood + 10, "feeding restores fullness");
            double beforeMood = scene.Care.Mood, beforeEnergy = scene.Care.Energy;
            scene.Play(fire.Games.Single(g => g.Template == "pointer_enter"));
            for (int i = 0; i < 3; i++)
            {
                Wait(i == 0 ? 72 : 115);
                if (i == 0)
                {
                    using var shot = new Bitmap(desk.Width, desk.Height);
                    using var g = Graphics.FromImage(shot); g.Clear(Ui.C("242330")); scene.Draw(g, desk);
                    g.ResetTransform(); scene.DrawFlyingToy(g, desk);
                    shot.Save(Path.Combine(dest, "ice.png"));
                }
                Wait(1, Point.Round(scene.Toy));
                Expect(scene.Score == i + 1, "pointer ring hit " + (i + 1));
            }
            Wait(90); Expect(!scene.Busy, "ring game cleanup");
            Expect(scene.Care.Mood == beforeMood + 30 && scene.Care.Energy < beforeEnergy && scene.Care.Feeling == "happy",
                "three rings award 30 mood and reach happy state");
            scene.Activity(-1);
            scene.Care.LastSnack = DateTimeOffset.UtcNow.AddMinutes(-31);
            scene.Offer(fire.Foods.First(f => f.Roast != ""));
            Wait(69, Point.Round(scene.Grill)); Wait(25, Point.Round(scene.Current.Mouth)); Wait(110);
            Expect(scene.Effect == "caramel", "hover roasting");
            foreach (var player in lib.Pets.Where(p => p == fire || p.Id == "sprig"))
            {
                Expect(player.Games.Single(g => g.Template == "throw_return").Rounds == 1 &&
                    player.Games.Single(g => g.Template == "chase").Rounds == 1 &&
                    player.Games.Single(g => g.Template == "pointer_enter").Rounds == 3,
                    "one pickup, one catch and three rings: " + player.Id);
            }
            int costs = scene.Care.Costs.Count;
            scene.Play(fire.Games.Single(g => g.Template == "throw_return"));
            var ball = Point.Round(scene.Toy);
            scene.Press(ball); scene.Release(ball, false);
            for (int i = 0; i < 300 && scene.Busy; i++) Wait(1);
            Expect(scene.Score == 1 && !scene.Busy && scene.Care.Costs.Count == costs + 1 && scene.Care.Mood == beforeMood + 40,
                "first pickup ends fetch and settles once");
            scene.Play(fire.Games.Single(g => g.Template == "chase"));
            Wait(2, away);
            Wait(250, new(285, 624));
            Expect(scene.Score == 1 && !scene.Busy && scene.Care.Costs.Count == costs + 2 && scene.Care.Mood == beforeMood + 50,
                "first catch ends chase and settles once");
            scene = new Scene(profile, cat, desk);
            scene.Step(now, 0, away, true, true);
            Expect(scene.Effect == "" && !scene.Busy, "swap clears state");
            double catFood = scene.Care.Fullness;
            scene.Offer(cat.Foods.Single(f => f.Icon == "berry")); Wait(25, Point.Round(scene.Current.Mouth)); Wait(150);
            Expect(scene.Effect == "" && !scene.Busy, "alternate item reaction");
            Expect(scene.Care.Fullness <= catFood && scene.Care.Mood == 41, "batting a berry is not eating");
            scene.Care.Energy = 16;
            scene.Sleep(false); Wait(150); Expect(scene.Action == "sleep", "sleep transition");
            Expect(scene.Care.Energy > 16.1, "sleep recovers energy");
            scene.Click(); Wait(135); Expect(!scene.Sleeping, "wake");
            foreach (var pet in lib.Pets)
            {
                foreach (var id in pet.Motions.Keys)
                {
                    var clip = pet.Clip(id);
                    using var img = new Bitmap(244, 270);
                    using var g = Graphics.FromImage(img);
                    double stamp = 0;
                    foreach (var f in clip)
                    {
                        new Pose(new(122, 244), 1, false, f).Draw(g, pet, id, stamp);
                        stamp += f[1] * .001;
                    }
                }
            }
            Expect(true, "all animation frames rendered");
            using (var sheet = new Bitmap(720, 304))
            {
                using var g = Graphics.FromImage(sheet); g.Clear(Ui.C("252331"));
                var ids = new[] { "idle", "pet", "eat", "sleep", "jump" };
                var times = new[] { 0, .39, .32, .9, .35 };
                for (int row = 0; row < 2; row++)
                {
                    var pet = row == 0 ? fire : cat;
                    for (int j = 0; j < ids.Length; j++)
                    {
                        var pose = new Pose(new(72 + j * 144, 144 + row * 147), .7f, false, pet.Frame(ids[j], times[j]));
                        pose.Draw(g, pet, ids[j], times[j]);
                        if (j == 3) Props.Draw(g, "zzz", 444, 50 + row * 147, 32, 0);
                        if (j == 1) Props.Draw(g, "heart", 188, 33 + row * 147, 20, 0);
                    }
                }
                sheet.Save(Path.Combine(dest, "poses.png"));
            }
            string mods = Path.Combine(dest, "example"), pack = Path.Combine(mods, "starter");
            Directory.CreateDirectory(Path.Combine(pack, "props"));
            File.WriteAllText(Path.Combine(pack, "pet.json"), """
                {"id":"starter","name":"样例","games":[{"label":"测试","icon":"berrytest","template":"pointer_enter","rounds":5},{"label":"未支持","template":"future"}]}
                """);
            using (var only = cat.Atlas.Clone(new Rectangle(0, 0, 192, 208), PixelFormat.Format32bppArgb))
            {
                only.Save(Path.Combine(pack, "atlas.png"), ImageFormat.Png);
                only.Save(Path.Combine(pack, "props", "berrytest.png"), ImageFormat.Png);
            }
            using (var demo = new Library(mods))
            {
                var one = demo.Pets.Single();
                Expect(one.Games.Single().Rounds == 5 && demo.Warnings.Count == 1, "custom pack hides unknown template");
                Expect(one.Frame("jump", 1)[0] == 0, "single frame pack fallback");
                Expect(one.Foods.Single().FoodKind == CareKind.Meal, "old pack without food gets default meal");
                var oldScene = new Scene(new Profile { ExploreMode = 1 }, one, desk);
                oldScene.Command("climb");
                Expect(!oldScene.Exploring, "old pack without wall poses skips climbing");
                oldScene.Command("sit");
                Expect(oldScene.Action == "idle", "old pack standing fallback");
                using var output = new Bitmap(192, 192);
                using var draw = Graphics.FromImage(output);
                one.DrawItem(draw, "berrytest", 96, 96, 192, 0);
                Expect(output.GetPixel(88, 100).A != 0, "mod prop overlay loaded");
            }
            using var host = new Desktop(lib, new Profile { HideFull = false });
            using var pm = new PetMenu(host);
            Locale.ValidateTables();
            StatusChecks.Run(lib, Expect, dest);
            Expect(Locale.Resolve("auto", "ja-JP") == "ja" && Locale.Resolve("auto", "zh-CN") == "zh-Hans" &&
                Locale.Resolve("auto", "fr-FR") == "en", "system language and fallback");
            var legacyPet = new Pet { Name = "Original", Translations = new() { ["en"] = new() { ["Original"] = "Localized" } } };
            var originalPet = host.World.Pet;
            var originalState = host.World.Care;
            host.World.Activity(0);
            host.ToggleAutonomy();
            Expect(!Profile.Load().AutonomousActivities && host.World.Task != null && host.World.Care == originalState,
                "autonomy toggle persists and preserves scheduled activity");
            host.ToggleAutonomy();
            foreach (var code in new[] { "en", "ja", "zh-Hans" })
            {
                host.ChangeLanguage(code);
                var stored = Profile.Load();
                Expect(stored.Language == code && stored.Active && host.World.Task != null &&
                    host.World.Pet == originalPet && host.World.Care == originalState, "switch preserves session and save " + code);
                Expect(legacyPet.DisplayName == (code == "en" ? "Localized" : "Original") &&
                    legacyPet.Text("custom") == "custom", "partial translation fallback " + code);
                foreach (var p in lib.Pets.Where(p => p.Id is "mochi" or "sprig" or "taro" || p.Id == Data.DefaultPet))
                {
                    var labels = new[] { p.Name, p.Description, p.CareLabel }.Concat(p.Titles)
                        .Concat(p.Foods.Concat(p.Games).Concat(p.Activities).Select(i => i.Label));
                    Expect(labels.All(label => code == "zh-Hans" ? p.Text(label) == label : p.Text(label) != label)
                        && p.Motions.Keys.All(id => Locale.MotionName(id) != id), "built-in labels " + code + " " + p.Id);
                }
            }
            host.World.Activity(-1);
            host.World.Notify("", 0);
            using (var picture = new Bitmap(326, 446))
            {
                using var canvas = Graphics.FromImage(picture);
                foreach (var code in new[] { "en", "ja", "zh-Hans" })
                {
                    host.ChangeLanguage(code);
                    foreach (var name in new[] { "home", "language", "settings", "food", "game", "task", "explore", "roam", "motion", "pets", "mood", "fullness", "energy" })
                    {
                        pm.PaintMenu(canvas, name);
                        picture.Save(Path.Combine(dest, code + "-" + name + ".png"), ImageFormat.Png);
                    }
                    Expect(true, "rendered all menu pages " + code);
                }
                pm.PaintMenu(canvas, "home");
            }
            using (var panel = new Bitmap(326, 446))
            {
                using var g = Graphics.FromImage(panel); pm.PaintMenu(g);
                panel.Save(Path.Combine(dest, "menu.png"));
                foreach (string page in new[] { "settings", "mood", "energy", "fullness", "food", "game", "explore", "roam", "pets" })
                {
                    g.Clear(Color.Transparent);
                    pm.PaintMenu(g, page);
                    panel.Save(Path.Combine(dest, page + ".png"));
                }
            }
            using (var logo = new Bitmap(64, 64))
            {
                using (var g = Graphics.FromImage(logo)) Props.Draw(g, "paw", 32, 32, 64, 0);
                using var mem = new MemoryStream(); logo.Save(mem, ImageFormat.Png);
                using var file = new BinaryWriter(File.Create(Path.Combine(dest, "pet.ico")));
                file.Write(new byte[] { 0, 0, 1, 0, 1, 0, 64, 64, 0, 0, 1, 0, 32, 0 }); file.Write((int)mem.Length); file.Write(22); file.Write(mem.ToArray());
            }
            if (live)
            {
                int i = 0;
                float idleX = 0;
                bool walked = false;
                using var test = new System.Windows.Forms.Timer { Interval = 140 };
                test.Tick += (_, _) =>
                {
                    try
                    {
                        switch (++i)
                        {
                            case 1:
                                Expect(host.Visible && host.IsHandleCreated, "visible native layer");
                                Expect(WindowFromPoint(Point.Round(host.World.Current.At(78, 135))) == host.Handle, "body accepts clicks");
                                Expect(WindowFromPoint(Point.Round(host.World.Current.At(-30, 85))) != host.Handle, "transparent pixels allow clicks through");
                                host.Popup();
                                break;
                            case 2:
                                var menu = Application.OpenForms.OfType<PetMenu>().Single(m => m.Visible);
                                Expect(menu.Visible, "menu visible");
                                Expect(WindowFromPoint(new Point(menu.Frame.Left + 55, menu.Frame.Top + 62)) == menu.Handle, "menu receives input");
                                Point Local(int x, int y) => new(menu.Frame.Left + x * menu.Frame.Width / 326, menu.Frame.Top + y * menu.Frame.Height / 446);
                                Expect(menu.CursorAt(Local(47, 191)) == host.World.Pet.Cursor.Handle(menu.DeviceDpi, false) &&
                                    menu.CursorAt(Local(162, 191)) == Cursors.Default.Handle, "menu pointer only marks actionable cards");
                                host.ToggleThrough();
                                break;
                            case 3:
                                Expect(host.PassThrough && WindowFromPoint(Point.Round(host.World.Current.At(78, 135))) != host.Handle, "mouse pass through");
                                host.Recall(); host.SelectPet("mochi"); break;
                            case 4: Expect(host.World.Pet.Id == "mochi", "native pet selection"); host.SelectPet("taro"); break;
                            case 5: Expect(host.World.Pet.Id == "taro", "native rabbit selection"); host.SelectPet("sprig"); break;
                            case 6: Expect(host.World.Pet.Id == "sprig", "native dragon selection"); host.SelectPet(Data.DefaultPet); host.World.Offer(host.World.Pet.Foods[1]); break;
                            case 8: host.World.Play(fire.Games[0]); break;
                            case 12:
                                Expect(host.World.Busy, "native play");
                                host.SelectPet(Data.DefaultPet);
                                host.World.Care.Change(-43, -16, -17);
                                host.World.Care.CueDelay = 600;
                                idleX = host.World.X;
                                break;
                            case > 12:
                                // Let the real desktop timer run without driving Scene.Step or the mouse.
                                if (Math.Abs(host.World.X - idleX) < 40 && i < 150) break;
                                walked = Math.Abs(host.World.X - idleX) >= 40 && host.World.Care.Hungry &&
                                    host.World.Care.Feeling == "sad" && !host.World.Held;
                                Expect(walked, $"native unattended movement at {host.World.Now:F1}s, dx={host.World.X - idleX:F0}");
                                test.Stop(); host.Close(); break;
                        }
                    }
                    catch (Exception ex) { File.AppendAllText(report, ex.ToString()); test.Stop(); host.Close(); }
                };
                test.Start(); Application.Run(host); Expect(walked, "normal shutdown");
            }
            File.AppendAllText(report, "OK\n"); return 0;
        }
        catch (Exception ex) { File.AppendAllText(report, ex.ToString()); return 2; }
    }
}
