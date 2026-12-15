namespace DesktopPet;

internal static class CareChecks
{
    static readonly DateTimeOffset T = new(2026, 1, 9, 23, 30, 0, TimeSpan.Zero);
    static bool Near(double a, double b) => Math.Abs(a - b) < .001;
    public static void Run(Action<bool, string> check, Pet cat, Rectangle desk)
    {
        var n = new Needs();
        check(n is { Mood: 40, Fullness: 72, Energy: 75, Grace: 5400 }, "v0.3 first encounter");
        n.Elapse(252 * 60, false, false);
        check(n.Hungry && Near(n.Fullness, 30), "hungry after 4h12");
        n.Elapse(38 * 60, false, false);
        check(n.Feeling == "sad" && Near(n.Mood, 35), "sad after 4h50");
        n.Elapse(10 * 60, false, false);
        check(Near(n.Mood, 34.75) && Near(n.Energy, 45) && Near(n.Fullness, 22), "5-hour baseline");
        n.Settle(CareKind.Touch, null, T);
        n.Settle(CareKind.Meal, null, T);
        var last = n.Settle(CareKind.Game, null, T);
        check(last.Mood == 10 && Near(n.Mood, 47.75) && n.Feeling == "normal" && !n.Hungry, "one visit can recover low mood");
        n.Elapse(3600, false, false);
        n.Settle(CareKind.Touch, null, T.AddHours(1));
        n.Settle(CareKind.Game, null, T.AddHours(1));
        check(Near(n.Mood, 58.75) && n.Feeling == "normal" && Near(n.Energy, 31), "second visit restores mood");
        n.Elapse(900, true, false);
        check(Near(n.Energy, 76) && Near(n.Mood, 58.75) && Near(n.Grace, 4500), "15 minute sleep doesn't farm mood");
        n = new();
        n.Elapse(8 * 3600, false, false);
        check(Near(n.Mood, 28.85) && n.Fullness == 0 && n.Energy == 27, "integration across grace and hunger boundaries");
        n.Elapse(86400, false, false);
        check(n.Mood == 20 && n.Energy == 0, "minimum mood reached");
        n = new();
        n.Settle(CareKind.Touch, null, T);
        n.Elapse(3540, false, false);
        var again = n.Settle(CareKind.Touch, null, T.AddMinutes(59));
        check(!again.Refreshes && again.GainWait == 60 && n.Grace == 1860, "midnight and 59 min don't reset touch");
        check(n.Settle(CareKind.Touch, null, T.AddHours(1)).Mood == 1 && n.Grace == 5400, "touch expires at 60 min");
        n = new();
        for (int i = 0; i < 7; i++)
        {
            n.Change(-45, 0, 0);
            n.Settle(CareKind.Meal, null, T.AddHours(i));
        }
        check(n.Mood == 54 && n.Used(T.AddHours(7), 24) == 14, "food retains rolling 24h limit");
        var triple = new Item { Rounds = 3 };
        var preview = n.Quote(CareKind.Game, triple, T.AddHours(7));
        check(preview.Mood == 30 && preview.GainWait == 0 && n.Mood == 54 &&
            n.Settle(CareKind.Game, triple, T.AddHours(7)) == preview && n.Feeling == "happy",
            "three-round reward bypasses old caps and matches preview");
        check(n.Settle(CareKind.Click, null, T.AddHours(7)).Mood == 1 &&
            n.Used(T.AddHours(7), 24) == 45 && n.Used(T.AddHours(7), 24, true) == 14,
            "clicks and games appear in history without consuming care budget");
        n.Elapse(200, false, false);
        var capped = n.Settle(CareKind.Touch, null, T.AddHours(23).AddMinutes(1));
        check(capped.Mood == 0 && capped.Refreshes && n.Grace == 5400, "daily cap still refreshes grace");
        check(n.NextGain(T.AddHours(23).AddMinutes(2), CareKind.Touch) == 3540, "latest of cooldown and rolling limits");
        n.Change(-45, 0, 0);
        check(n.Used(T.AddHours(24), 24, true) == 12 && n.Settle(CareKind.Meal, null, T.AddHours(24)).Mood == 2, "24h exact cutoff");
        n = new();
        foreach (int rounds in new[] { 1, 2, 3 })
        {
            var game = new Item { Rounds = rounds };
            var q = n.Quote(CareKind.Game, game, T);
            check(q.Mood == 10 * rounds && q.GainWait == 0 && n.Settle(CareKind.Game, game, T) == q,
                $"back-to-back {rounds}-round game pays {10 * rounds} once");
        }
        check(n.Mood == 100 && n.Settle(CareKind.Click, null, T).Mood == 0 && n.Gains.Count == 3, "clicks respect maximum mood");
        n.Change(0, -4, 0);
        check(n.Settle(CareKind.Game, triple, T).Mood == 4 && n.Mood == 100, "game pays only remaining room");
        n = new();
        check(n.Settle(CareKind.Game, new Item { Rounds = 2, Mood = 0 }, T).Mood == 0 &&
            n.Settle(CareKind.Game, new Item { Rounds = 2, Mood = 5 }, T).Mood == 5,
            "custom games retain explicit zero and smaller mood rewards");
        n = new();
        n.Change(0, 60, 0);
        n.Elapse(120, false, false);
        n.Settle(CareKind.Touch, null, T);
        check(n.Grace == 5400 && n.Gains.Count == 0, "capped mood records no phantom gains");
        n = new();
        check(!n.Settle(CareKind.Meal, null, T).Allowed && n.LastFood == null, "refused meal doesn't consume reward");
        n.Change(-40, 0, 0);
        n.Settle(CareKind.Snack, null, T);
        var meal = n.Settle(CareKind.Meal, null, T);
        check(meal.Fullness == 45 && meal.Mood == 0 && n.Fullness == 89, "meal/snack share mood only");
        n.Change(-80, 0, 0);
        check(!n.Settle(CareKind.Snack, null, T.AddMinutes(29)).Allowed &&
              n.Settle(CareKind.Snack, null, T.AddMinutes(30)).Allowed, "30 minute digestion boundary");
        n = new();
        var legacy = new Item { Label = "Legacy", Fullness = 35, Mood = 20 };
        n.Change(-30, 0, 0);
        check(legacy.FoodKind == CareKind.Meal && n.Settle(legacy.FoodKind, legacy, T).Mood == 2 && n.Fullness == 77,
              "legacy meal preserves fullness, limits mood");
        check(new Item { OnDrop = "bat", Fullness = 30 }.FoodKind == CareKind.Toy, "bat takes precedence");
        n = new();
        for (int i = 0; i < 6; i++) n.Settle(CareKind.Game, null, T.AddMinutes(i));
        check(n.Energy == 63 && n.Fullness == 66 && n.Mood == 100, "only first three games cost stamina");
        check(n.Settle(CareKind.Game, null, T.AddMinutes(30)).Energy == -4, "rolling game costs expire");
        var clockSave = new Profile();
        var clockPet = clockSave.GetNeeds("cooldown");
        clockPet.Change(-42, 0, 0);
        clockPet.Settle(CareKind.Meal, null, T);
        clockPet.Settle(CareKind.Game, null, T);
        clockPet.Settle(CareKind.Game, null, T);
        clockPet.Settle(CareKind.Game, null, T);
        clockSave.Save();
        var clockRead = Profile.Load().GetNeeds("cooldown");
        clockRead.Change(-30, 0, 0);
        var locked = clockRead.Quote(CareKind.Meal, null, T.AddMinutes(5));
        var free = clockRead.Quote(CareKind.Game, null, T.AddMinutes(5));
        check(locked.DigestSeconds == 1500 && free is { Energy: 0, Mood: 10, GainWait: 0 } &&
            clockRead.Grace == 5400 && clockRead.Used(T, 1, true) == 2 && clockRead.Used(T.AddHours(25), 24) == 0,
            "restart preserves digestion and costs without blocking game mood");
        n = new();
        n.Change(-42, 30, -50);
        n.Change(6, -2, 8);
        check(n.Hungry && n.Tired && n.Feeling == "happy", "latches held in transition zones");
        var saved = new Profile();
        saved.NeedsByPet["test"] = n;
        n.Settle(CareKind.Touch, null, T);
        n.Elapse(16, false, false);
        saved.Save();
        var read = Profile.Load().GetNeeds("test");
        check(read.Hungry && read.Tired && read.Feeling == "happy" && read.Grace == 5384 &&
            !read.Settle(CareKind.Touch, null, T.AddMinutes(15)).Refreshes, "restart preserves latches, grace, cooldown");
        read.Change(5, -4, 8);
        check(!read.Hungry && !read.Tired && read.Feeling == "normal", "recovery thresholds");
        Migration(check);
        Scenes(check, cat, desk);
        Forecast(check);
    }

    static void Migration(Action<bool, string> check)
    {
        var root = Data.Root;
        try
        {
            Data.Root = Path.Combine(root, "legacy-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Data.Root);
            const string previous = """
                {"pet":"old","size":144,"focus":true,"firstDay":"2024-04-01T12:00:00+08:00","total":18001,
                 "needsByPet":{"old":{"fullness":13,"mood":8,"energy":22},"other":{"mood":82,"fullness":63}}}
                """;
            File.WriteAllText(Data.SaveFile, previous);
            var p = Profile.Load();
            check(p.AutonomousActivities, "legacy saves enable autonomous activities by default");
            check(p.GetNeeds("old") is { Mood: 20, Fullness: 13, Energy: 22, Hungry: true, Tired: true, Feeling: "sad" }
                && p.GetNeeds("other") is { Mood: 82, Energy: 75, Feeling: "happy" }, "legacy per-id normalization");
            p.Save(); p = Profile.Load();
            check(p.Pet == "old" && p.Size == 144 && p.Focus && p.Stage == 3 && p.Total == 18001 && p.FirstDay.Year == 2024
                && File.ReadAllText(Data.SaveFile + ".pre-v03.bak") == previous, "upgrade preserves settings, title, first day and backup");
            File.WriteAllText(Data.SaveFile, "{\"size\":160,\"total\":610}");
            var ancient = Profile.Load();
            check(ancient.GetNeeds("new").Mood == 40 && ancient.Size == 160 && ancient.Total == 610, "pre-needs save defaults");
            Data.Root=Path.Combine(Data.Root,"v03");
            Directory.CreateDirectory(Data.Root);
            var before = new Profile {Total=7231,Size=160};
            var stats=before.GetNeeds("companion");
            stats.Settle(CareKind.Game,null,T);
            stats.Elapse(120,false,false);
            before.SaveVersion=3;
            var oldJson=System.Text.Json.JsonSerializer.Serialize(before,Data.Json);
            File.WriteAllText(Data.SaveFile,oldJson);
            var upgraded=Profile.Load();
            upgraded.Save();
            var again=Profile.Load();
            check(again.SaveVersion==4 && again.Total==7231 && again.ExploreMode==2 && again.Ledges && again.Walls &&
                  again.GetNeeds("companion").Grace==5280 &&
                  again.GetNeeds("companion").NextGain(T.AddMinutes(10),CareKind.Game)==0 &&
                  File.ReadAllText(Data.SaveFile+".pre-v04.bak")==oldJson, "v0.3 upgrade preserves credits, grace and first backup");
            again.ExploreMode=1;again.Walls=false;again.ClearBorder=true;again.AutonomousActivities=false;again.Save();
            check(Profile.Load() is {ExploreMode:1,Walls:false,ClearBorder:true,AutonomousActivities:false},"exploration preferences survive reload");
        }
        finally { Data.Root = root; }
    }

    static void Scenes(Action<bool, string> check, Pet cat, Rectangle desk)
    {
        var scene = new Scene(new(), cat, desk);
        var click = new Point((int)scene.X, (int)scene.Y - 60);
        scene.Press(click); scene.Release(new(click.X + 60, click.Y), false);
        check(scene.Care.Mood == 40, "pointer travel between frames is not a click");
        scene.Press(click);
        check(scene.Care.Mood == 40, "press alone gives no mood");
        scene.Release(click, false); scene.Release(click, false);
        check(scene.Care.Mood == 41, "one completed click pays once");
        scene.Press(click); scene.Release(click, true);
        check(scene.Care.Mood == 42 && scene.Care.LastTouch == null, "second click pays without using stroke cooldown");
        var center = Point.Round(scene.Current.At(cat.Head[0], cat.Head[1]));
        for (int j = 0; j < 70; j++) scene.Step(j * .02, .02f, new Point(center.X + (j % 2 == 0 ? 8 : -8), center.Y));
        check(scene.Care.Mood == 43, "real back-and-forth stroke");
        scene.Step(400, .02f, default, resumed: true);
        check(scene.Care.Grace > 5399, "resume does not debit hidden time");
        scene.Care.Energy = 19;
        scene.Preview("sleep");
        scene.Step(401, .02f, default);
        check(scene.Care.Energy < 19 && !scene.Sleeping, "preview never gives rest");
        scene.Activity(0);
        scene.Step(402, .02f, default);
        check(scene.Task != null && !scene.Sleeping, "sleep waits for task");
        scene.Activity(-1); scene.User.Focus = true;
        scene.Step(403, .02f, default);
        check(scene.Sleeping && !scene.ManualSleep, "automatic quiet nap while focused");
        scene.Care.Energy = 74.98;
        scene.Step(404, .02f, default);
        check(!scene.Sleeping && scene.Care.Energy >= 75, "wake at 75");
        scene.Sleep(true); scene.Step(405, .02f, default);
        check(scene.Sleeping && scene.ManualSleep, "manual nap waits for click");
        scene.Wake(); scene.Offer(cat.Foods[0]); scene.Cancel();
        check(scene.Care.LastFood == null, "cancelled food no credit");
        scene.Play(cat.Games[0]); scene.Cancel();
        check(scene.Care.LastGame == null && scene.Care.Costs.Count == 0, "cancelled game no cost");
        var rejected = new Scene(new(), cat, desk);
        rejected.Offer(cat.Foods[0]);
        for (int i = 0; i < 260; i++) rejected.Step(.02 * i, .02f, Point.Round(rejected.Current.Mouth));
        check(!rejected.Busy && rejected.Care.LastMeal == null && rejected.Care.Mood == 40, "refusal never consumes a meal");
        var mixed = new Scene(new(), cat, desk);
        mixed.Care.Change(-52, -10, 0);
        mixed.Step(9, .02f, default);
        check(mixed.Action == cat.Reactions["sad"].Animation && mixed.Care.Hungry &&
              mixed.Care.CueDelay == 1200, "sad expression and hunger cue coexist");
    }

    static void Forecast(Action<bool, string> check)
    {
        foreach (var (visits, rounds) in new[] { (0, 1), (1, 1), (1, 3), (2, 1), (3, 1), (4, 1), (-4, 1) })
        {
            var n = new Needs();
            var game = new Item { Rounds = rounds };
            int first = 0;
            bool asleep = false;
            double day7 = 0;
            for (int day = 1; day <= 8; day++)
            {
                for (int i = 0; i < 480; i++)
                {
                    var now = T.AddDays(day - 1).AddMinutes(i);
                    if (day <= 7 && (visits < 0 ? i < -visits : visits > 0 && i % (480 / visits) == 0))
                    {
                        asleep = false;
                        n.Settle(CareKind.Touch, null, now);
                        if (n.Fullness <= 55) n.Settle(CareKind.Meal, null, now);
                        n.Settle(CareKind.Game, game, now);
                        if (first == 0 && n.Feeling == "happy") first = day;
                    }
                    if (n.Energy <= 20.000001) asleep = true;
                    n.Elapse(60, asleep, false);
                    if (n.Energy >= 75) asleep = false;
                }
                if (day == 7) day7 = n.Mood;
            }
            check(visits switch
            {
                0 => day7 == 20 && first == 0,
                1 when rounds == 1 => day7 is > 40 and < 50 && first == 0,
                2 => first == 2 && day7 > 95 && n.Feeling == "happy",
                _ => first == 1 && day7 > 85 && n.Feeling == "happy"
            }, $"8-day replay, {Math.Abs(visits)} {(visits < 0 ? "clustered" : "spaced")} visits, rounds per game {rounds}: first happy day {first}, days 7/8 mood {day7:F1}/{n.Mood:F1}");
        }
    }
}
