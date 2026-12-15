using System.Text.Json.Serialization;

namespace DesktopPet;

internal enum CareKind { Touch, Toy, Meal, Snack, Game }
internal readonly record struct Credit(DateTimeOffset At, double Points);
internal readonly record struct CareQuote(double Fullness, double Mood, double Energy,
    double DigestSeconds, bool TooFull, double GainWait, bool Refreshes)
{
    public bool Allowed => !TooFull && DigestSeconds <= 0;
}

// Cooldowns use UTC. Grace and the three meters only advance during visible simulation.
internal sealed class Needs : IJsonOnDeserialized
{
    public const double GraceLength = 90 * 60;
    public const double HourBudget = 4, DayBudget = 14;
    public double Fullness { get; set; } = 72;
    public double Mood { get; set; } = 40;
    public double Energy { get; set; } = 75;
    public double Grace { get; set; } = GraceLength;
    public bool Hungry { get; set; }
    public bool Tired { get; set; }
    public string Feeling { get; set; } = "normal";
    public double CueDelay { get; set; }
    public DateTimeOffset? LastTouch { get; set; }
    public DateTimeOffset? LastFood { get; set; }
    public DateTimeOffset? LastGame { get; set; }
    public DateTimeOffset? LastMeal { get; set; }
    public DateTimeOffset? LastSnack { get; set; }
    public List<Credit> Gains { get; set; } = [];
    public List<DateTimeOffset> Costs { get; set; } = [];

    [JsonIgnore]
    public string MoodName => Feeling switch
    {
        "sad" => T("low"),
        "happy" => Mood >= 90 ? T("delighted") : T("happy"),
        _ => Mood >= 50 ? T("cheerful") : T("calm")
    };
    [JsonIgnore]
    public string FoodName => Fullness <= 20 ? T("starving") : Hungry ? T("hungry") :
        Fullness >= 85 ? T("full") : Fullness <= 55 ? T("peckish") : T("satisfied");
    [JsonIgnore]
    public string EnergyName => Tired ? T("sleepy") : Energy < 40 ? T("tired") :
        Energy >= 75 ? T("energetic") : T("normal");

    public void OnDeserialized()
    {
        Gains ??= [];
        Costs ??= [];
        Gains.RemoveAll(c => c.Points <= 0);
        if (Feeling is not ("happy" or "sad")) Feeling = "normal";
        Grace = Math.Clamp(Grace, 0, GraceLength);
        CueDelay = Math.Clamp(CueDelay, 0, 1200);
        Change(0, 0, 0);
    }

    public void Change(double fullness, double mood, double energy)
    {
        // Sub-frame integration must not miss a threshold by a rounding error.
        static double Bound(double value, double floor = 0)
        {
            var nearest = Math.Round(value);
            return Math.Clamp(Math.Abs(value - nearest) < 1e-7 ? nearest : value, floor, 100);
        }
        Fullness = Bound(Fullness + fullness);
        Mood = Bound(Mood + mood, 20);
        Energy = Bound(Energy + energy);
        // Enter and leave at different thresholds, including after a large jump.
        Hungry = Fullness <= 30 || (Hungry && Fullness < 40);
        Tired = Energy <= 25 || (Tired && Energy < 40);
        if (Mood <= 35) Feeling = "sad";
        else if (Mood >= 70) Feeling = "happy";
        else if ((Feeling == "sad" && Mood >= 40) || (Feeling == "happy" && Mood <= 65)) Feeling = "normal";
    }

    public void Elapse(double seconds, bool resting, bool working)
    {
        if (seconds <= 0) return;
        // Integrate across both cutoffs even if grace and very hungry start mid-step.
        double hungryAt = Math.Max(0, (Fullness - 20) * 360);
        double loss = Math.Max(0, seconds - Grace) * 1.5 +
                      Math.Max(0, seconds - Math.Max(Grace, hungryAt)) * .5;
        Grace = Math.Max(0, Grace - seconds);
        CueDelay = Math.Max(0, CueDelay - seconds);
        double hours = seconds / 3600;
        Change(-hours * (resting ? 4 : 10), resting ? 0 : -loss / 3600,
            hours * (resting ? 180 : working ? -12 : -6));
    }

    public double Used(DateTimeOffset now, int hours) =>
        Gains.Where(c => (now - c.At).TotalHours < hours).Sum(c => c.Points);

    // An exact boundary releases the old credit. With two full budgets, both must have room.
    double BudgetWait(DateTimeOffset now, int hours, double limit)
    {
        if (Used(now, hours) < limit) return 0;
        return Gains.Where(c => (now - c.At).TotalHours < hours)
            .Min(c => hours * 3600 - (now - c.At).TotalSeconds);
    }

    static double Wait(DateTimeOffset now, DateTimeOffset? last, int seconds) =>
        last.HasValue ? Math.Max(0, seconds - (now - last.Value).TotalSeconds) : 0;

    public double NextGain(DateTimeOffset now, CareKind kind)
    {
        double wait = Wait(now, Last(kind), 3600);
        return Math.Max(wait, Math.Max(BudgetWait(now, 1, HourBudget), BudgetWait(now, 24, DayBudget)));
    }

    DateTimeOffset? Last(CareKind kind) => kind switch
    {
        CareKind.Game => LastGame,
        CareKind.Meal or CareKind.Snack => LastFood,
        _ => LastTouch
    };

    // Shared by menu previews and the actual bite / final successful round.
    public CareQuote Quote(CareKind kind, Item? item, DateTimeOffset now)
    {
        var (food, mood, energy) = kind switch
        {
            CareKind.Meal => (45, 2, 0),
            CareKind.Snack => (12, 1, 0),
            CareKind.Game => (-2, 3, -4),
            _ => (0, 1, 0)
        };
        double digest = kind switch
        {
            CareKind.Meal => Wait(now, LastMeal, 1800),
            CareKind.Snack => Wait(now, LastSnack, 1800),
            _ => 0
        };
        bool full = (kind == CareKind.Meal && Fullness > 55) || (kind == CareKind.Snack && Fullness > 85);
        double gainWait = NextGain(now, kind);
        if (full || digest > 0) return new(0, 0, 0, digest, full, gainWait, false);
        bool eligible = Wait(now, Last(kind), 3600) == 0;
        int request = Math.Min(item?.Mood ?? mood, mood);
        double points = eligible ? Math.Min(request, Math.Max(0,
            Math.Min(HourBudget - Used(now, 1), DayBudget - Used(now, 24)))) : 0;
        bool charge = kind != CareKind.Game || Costs.Count(t => (now - t).TotalMinutes < 30) < 3;
        double df = kind == CareKind.Toy || !charge ? 0 : item?.Fullness ?? food;
        double de = !charge ? 0 : item?.Energy ?? energy;
        return new(Math.Clamp(df, -Fullness, 100 - Fullness), Math.Clamp(points, 20 - Mood, 100 - Mood),
            Math.Clamp(de, -Energy, 100 - Energy), 0, false, gainWait, eligible);
    }

    public CareQuote Settle(CareKind kind, Item? item, DateTimeOffset now)
    {
        var q = Quote(kind, item, now);
        if (!q.Allowed) return q;
        Gains.RemoveAll(c => (now - c.At).TotalHours >= 24);
        Costs.RemoveAll(t => (now - t).TotalMinutes >= 30);
        if (kind == CareKind.Meal) LastMeal = now;
        if (kind == CareKind.Snack) LastSnack = now;
        if (kind == CareKind.Game && Costs.Count < 3) Costs.Add(now);
        if (q.Refreshes)
        {
            if (kind == CareKind.Game) LastGame = now;
            else if (kind is CareKind.Meal or CareKind.Snack) LastFood = now;
            else LastTouch = now;
            Grace = GraceLength;
            if (q.Mood > 0) Gains.Add(new(now, q.Mood));
        }
        Change(q.Fullness, q.Mood, q.Energy);
        return q;
    }
}

internal sealed partial class Scene
{
    public Needs Care => User.GetNeeds(Pet.Id);
    double cueEnd;
    string cueIcon = "";
    bool alternateNeed;

    bool ApplyCare(CareKind kind, Item? item = null)
    {
        var quote = Care.Settle(kind, item, DateTimeOffset.UtcNow);
        if (!quote.Allowed) return false;
        if (quote.Refreshes || kind != CareKind.Touch) User.Save();
        return true;
    }

    bool ShowNeed()
    {
        var n = Care;
        if (n.CueDelay > 0) return false;
        var state = n.Tired ? "tired" : n.Hungry ? "hungry" : n.Feeling;
        if (state == "normal") return false;
        n.CueDelay = 1200;
        var (motion, icon) = state switch
        {
            "hungry" => ("curious", "bowl"),
            "sad" => ("watch", "puff"),
            "tired" => ("stretch", "zzz"),
            _ => ("play", "happy")
        };
        if (Pet.Reactions.TryGetValue(state, out var custom))
            (motion, icon) = (custom.Animation, custom.Icon);
        // Combine a physical cue with the emotional pose, or alternate for old packs.
        if (n.Hungry && !n.Tired && n.Feeling != "normal")
        {
            string emotion = Pet.Reactions.GetValueOrDefault(n.Feeling)?.Animation ??
                             (n.Feeling == "sad" ? "watch" : "play");
            if (Pet.Motions.ContainsKey(emotion)) motion = emotion;
            else if (alternateNeed) icon = n.Feeling == "sad" ? "puff" : "happy";
            alternateNeed = !alternateNeed;
        }
        Once(motion);
        if (n.Feeling == "happy" && !n.Tired) Burst(Current.At(85, 40), state == "happy" ? icon : "heart", 3);
        if (state == "happy" && Pet.Games.Count > 0) icon = Pet.Games[rng.Next(Pet.Games.Count)].Icon;
        cueIcon = icon;
        cueEnd = Now + 2.6;
        return true;
    }

    void DrawNeed(Graphics g)
    {
        if (Now >= cueEnd || User.Focus || Held || Busy || preview || Air || Task != null || Sleeping) return;
        float age = (float)(2.6 - cueEnd + Now);
        float side = Right ? 1 : -1;
        float lift = Care.Feeling == "sad" ? 102 - age * 13 : 108 + MathF.Sin(age * 6) * 6;
        Pet.DrawItem(g, cueIcon, X + side * 43 * Unit, Y - lift * Unit, 30 * Unit, age);
    }
}
