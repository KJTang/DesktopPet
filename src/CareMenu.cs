namespace DesktopPet;

internal sealed partial class PetMenu
{
    int PageSize => page is "food" or "game" ? 3 : 6;
    static string Minutes(double seconds) => T("minutes", Math.Ceiling(seconds / 60));
    static string Signed(double value) => value switch
    {
        > 0 and < .05 => "+<0.1",
        < 0 and > -.05 => "−<0.1",
        _ => value.ToString("+0.#;−0.#;0", Locale.Numbers)
    };

    void DrawChoice(Graphics g, int j, Card card)
    {
        bool game = page == "game";
        var item = (game ? P.Games : P.Foods)[offset + j];
        CareKind kind = game ? CareKind.Game : item.FoodKind;
        var q = S.Care.Quote(kind, item, DateTimeOffset.UtcNow);
        string type = kind switch
        {
            CareKind.Toy => T("toy"),
            CareKind.Meal => T("meal"),
            CareKind.Snack => item.Roast != "" ? T("snack.toast") : T("snack"),
            _ => card.Detail
        };
        float y = 157 + j * 78;
        RectangleF rect = new(14, y, 298, 70);
        Ui.Box(g, rect, rect.Contains(mouse) ? Ui.C("474156") : tile, 12);
        P.DrawItem(g, card.Icon, 43, y + 35, 38, S.Now);
        Ui.Label(g, card.Name, normal, white, new(73, y + 8, 139, 24));
        Ui.Label(g, type, info, P.Tint, new(209, y + 8, 100, 24), true);
        string detail;
        if (!q.Allowed)
        {
            int threshold = kind == CareKind.Meal ? 55 : 85;
            detail = q.TooFull ? T("feed.limit", threshold) : T("digest");
            if (q.DigestSeconds > 0) detail += " · " + T("wait", Minutes(q.DigestSeconds));
        }
        else
        {
            detail = T("mood") + " " + Signed(q.Mood);
            if (q.Fullness != 0) detail += "  " + T("short.food") + " " + Signed(q.Fullness);
            if (q.Energy != 0) detail += "  " + T("energy") + " " + Signed(q.Energy);
            if (q.Mood == 0 && q.GainWait > 0 && S.Care.Mood < 100)
                detail += "  " + T("cool", (int)Math.Ceiling(q.GainWait / 60));
        }
        Ui.Label(g, detail, info, q.Allowed ? white : muted, new(73, y + 34, 235, 25));
        Add(rect, card.Click);
    }

    void DrawCarePage(Graphics g)
    {
        var care = S.Care;
        var now = DateTimeOffset.UtcNow;
        Ui.Box(g, new(14, 157, 298, 164), tile, 14);
        void Line(int i, string text, bool highlight = false)
        {
            Ui.Label(g, text, highlight ? normal : info, highlight ? P.Tint : white,
                new(28, 166 + i * 29, 274, 28));
        }
        void Button(int i, string label, Action click)
        {
            RectangleF r = new(14 + 153 * i, 334, 145, 49);
            Ui.Box(g, r, r.Contains(mouse) ? Ui.C("514761") : tile, 12);
            Ui.Label(g, label, normal, white, r, true);
            Add(r, click);
        }
        Action feed = () => Open("food");
        Action rest = CloseDo(() => { if (S.Sleeping) S.Wake(); else S.Sleep(true); });
        if (page == "mood")
        {
            Line(0, care.Feeling switch
            {
                "sad" => T("mood.sad"),
                "happy" => T("mood.happy"),
                _ => T("mood.normal")
            }, true);
            Line(1, T("mood.limits", care.Used(now, 1), care.Used(now, 24)));
            Line(2, care.Grace > 0 ? T("mood.comfort", Minutes(care.Grace)) :
                S.Sleeping ? T("mood.sleep") : care.Fullness <= 20 ? T("mood.hunger") : T("mood.decay"));
            var options = new List<(string Name, CareQuote Quote)> { (T("stroke"), care.Quote(CareKind.Touch, null, now)) };
            options.AddRange(P.Games.Where(i => i.Mood is null or > 0).Select(i => (T("game"), care.Quote(CareKind.Game, i, now))));
            options.AddRange(P.Foods.Where(i => i.Mood is null or > 0).Select(i => (P.LabelOf(i), care.Quote(i.FoodKind, i, now))));
            var next = options.Where(o => o.Quote.Allowed).OrderBy(o => o.Quote.GainWait).ThenByDescending(o => o.Quote.Mood).First();
            Line(3, care.Mood >= 100 ? T("mood.max") :
                next.Quote.GainWait > 0 ? T("mood.wait", Minutes(next.Quote.GainWait), next.Name) :
                T("mood.now", next.Name, Signed(next.Quote.Mood)));
            Line(4, T("mood.rule"));
            Button(0, P.FeedName, feed);
            Button(1, P.Games.Count > 0 ? T("play.together") : T("menu.back"), () => Open(P.Games.Count > 0 ? "game" : "home"));
        }
        else if (page == "fullness")
        {
            var meal = P.Foods.First(f => f.FoodKind == CareKind.Meal && (f.Fullness ?? 45) > 0);
            var q = care.Quote(CareKind.Meal, meal, now);
            Line(0, care.Hungry ? T("food.hungry") : T("food.rate"), true);
            Line(1, T("food.threshold"));
            Line(2, q.TooFull ? T("food.tooFull") : q.DigestSeconds > 0 ?
                T("food.digest", Minutes(q.DigestSeconds)) : T("food.gain", P.LabelOf(meal), Signed(q.Fullness)));
            Line(3, T("food.cool"));
            Line(4, T("food.share"));
            Button(0, P.FeedName, feed);
            Button(1, T("view.mood"), () => Open("mood"));
        }
        else
        {
            Line(0, S.Sleeping ? S.ManualSleep ? T("energy.rest") :
                T("energy.wake", Minutes(Math.Max(0, 75 - care.Energy) * 20)) :
                care.Tired ? T("energy.tired") : T("energy.gain"), true);
            Line(1, T("energy.rate"));
            Line(2, T("energy.games"));
            Line(3, T("energy.auto"));
            Line(4, S.Task == null ? T("energy.manual") : T("energy.stop"));
            Button(0, S.Sleeping ? T("wake") : T("rest.now"), rest);
            Button(1, T("view.mood"), () => Open("mood"));
        }
    }
}
