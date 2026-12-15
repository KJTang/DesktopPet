namespace DesktopPet;

internal sealed partial class PetMenu
{
    int PageSize => page is "food" or "game" ? 3 : 6;
    static string Minutes(double seconds) => $"{Math.Ceiling(seconds / 60)} 分钟";
    static string Signed(double value) => value switch
    {
        > 0 and < .05 => "+<0.1",
        < 0 and > -.05 => "−<0.1",
        _ => value.ToString("+0.#;−0.#;0")
    };

    void DrawChoice(Graphics g, int j, Card card)
    {
        bool game = page == "game";
        var item = (game ? P.Games : P.Foods)[offset + j];
        CareKind kind = game ? CareKind.Game : item.FoodKind;
        var q = S.Care.Quote(kind, item, DateTimeOffset.UtcNow);
        string type = kind switch
        {
            CareKind.Toy => "拨着玩",
            CareKind.Meal => "主食",
            CareKind.Snack => item.Roast != "" ? "零食 · 可烤制" : "零食",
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
            detail = q.TooFull ? $"饱食度 ≤ {threshold} 时再喂" : "正在消化";
            if (q.DigestSeconds > 0) detail += " · 还需 " + Minutes(q.DigestSeconds);
        }
        else
        {
            detail = "心情 " + Signed(q.Mood);
            if (q.Fullness != 0) detail += "   饱食 " + Signed(q.Fullness);
            if (q.Energy != 0) detail += "   精力 " + Signed(q.Energy);
            if (q.Mood == 0 && q.GainWait > 0 && S.Care.Mood < 100)
                detail += "   冷却 " + (int)Math.Ceiling(q.GainWait / 60) + "分";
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
                "sad" => "再陪陪它，恢复到 40 就会放松",
                "happy" => "心情很好，回落到 65 才会平静",
                _ => "多来几次，达到 70 就会开心"
            }, true);
            Line(1, $"近 1 小时  +{care.Used(now, 1):0.#} / 4      近 24 小时  +{care.Used(now, 24):0.#} / 14");
            Line(2, care.Grace > 0 ? "安心时间剩余 " + Minutes(care.Grace) :
                S.Sleeping ? "睡眠中，心情保持不变" : care.Fullness <= 20 ? "很饿，每小时下降 2 点" : "很久没互动，每小时下降 1.5 点");
            var options = new List<(string Name, CareQuote Quote)> { ("摸头", care.Quote(CareKind.Touch, null, now)) };
            options.AddRange(P.Games.Where(i => i.Mood is null or > 0).Select(i => ("玩耍", care.Quote(CareKind.Game, i, now))));
            options.AddRange(P.Foods.Where(i => i.Mood is null or > 0).Select(i => (i.Label, care.Quote(i.FoodKind, i, now))));
            var next = options.Where(o => o.Quote.Allowed).OrderBy(o => o.Quote.GainWait).ThenByDescending(o => o.Quote.Mood).First();
            Line(3, care.Mood >= 100 ? "心情已满，有效陪伴仍会刷新安心时间" :
                next.Quote.GainWait > 0 ? $"约 {Minutes(next.Quote.GainWait)}后可再加分 · {next.Name}" :
                $"现在可以{(next.Name is "玩耍" or "摸头" ? "" : "选")}{next.Name}，心情 {Signed(next.Quote.Mood)}");
            Line(4, "抚摸、进食、游戏各自每小时一次");
            Button(0, P.CareLabel, feed);
            Button(1, P.Games.Count > 0 ? "一起玩" : "返回菜单", () => Open(P.Games.Count > 0 ? "game" : "home"));
        }
        else if (page == "fullness")
        {
            var meal = P.Foods.First(f => f.FoodKind == CareKind.Meal && (f.Fullness ?? 45) > 0);
            var q = care.Quote(CareKind.Meal, meal, now);
            Line(0, care.Hungry ? "有点饿了，吃到 40 就舒服了" : "清醒每小时消耗 10，睡觉消耗 4", true);
            Line(1, $"主食 ≤ 55 可吃   ·   零食 ≤ 85 可吃");
            Line(2, q.TooFull ? "现在还吃不下主食" : q.DigestSeconds > 0 ?
                "主食消化剩余 " + Minutes(q.DigestSeconds) : $"{meal.Label}   饱食度 {Signed(q.Fullness)}");
            Line(3, "主食和零食各自消化 30 分钟");
            Line(4, "两类食物共享进食的心情加分次数");
            Button(0, P.CareLabel, feed);
            Button(1, "查看心情", () => Open("mood"));
        }
        else
        {
            Line(0, S.Sleeping ? S.ManualSleep ? "正在休息，点它就能叫醒" :
                "约 " + Minutes(Math.Max(0, 75 - care.Energy) * 20) + "后醒来" :
                care.Tired ? "困了，睡到 40 就会精神些" : "睡眠每分钟恢复 3 点精力", true);
            Line(1, "清醒每小时消耗 6，学习或工作消耗 12");
            Line(2, "30 分钟内只有前 3 局游戏消耗体力");
            Line(3, "精力 ≤ 20 时空闲会睡，恢复到 75 醒来");
            Line(4, S.Task == null ? "主动安排的休息需要手动叫醒" : "现在休息会提前结束当前陪伴");
            Button(0, S.Sleeping ? "叫醒" : "去休息", rest);
            Button(1, "查看心情", () => Open("mood"));
        }
    }
}
