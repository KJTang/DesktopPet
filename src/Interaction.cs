namespace DesktopPet;

internal sealed partial class Scene
{
    public Item? Food { get; private set; }
    public Item? Game { get; private set; }
    public PointF Toy { get; private set; }
    public int Score { get; private set; }
    enum Phase { Offer, Approach, Bat, Aim, Return, Incoming, Send, Emit, Float, Chase, Done }
    Phase phase;
    double phaseTime, heat;
    float speed;
    bool roasted, high;
    PointF from, to;
    string variant = "";
    float Sign => Right ? 1 : -1;
    PointF Offset(float forward, float up) => Safe(new(X + Sign * forward * Unit, Y - up * Unit));
    PointF Safe(PointF point)
    {
        var r = PlayArea;
        float border = Math.Min(Math.Min(r.Width, r.Height) / 2f, (Game?.Template == "pointer_enter" ? 50 : 40) * Unit + ExtraReach);
        return new(Math.Clamp(point.X, r.Left + border, r.Right - border), Math.Clamp(point.Y, r.Top + border, r.Bottom - border));
    }
    void Change(Phase value)
    {
        phase = value; phaseTime = Now; from = Toy;
    }
    public void Offer(Item item)
    {
        if (!BeginPlay("food")) return;
        Food = item; ResumeClock();
        roasted = false; heat = 0; Toy = Offset(147, 85);
        Change(Phase.Offer); Loop("watch");
        Say(item.Roast.Length > 0 ? T("say.roast") : T("say.feed"), 2.3);
    }
    public void Play(Item item)
    {
        if (!BeginPlay(item.Template)) return;
        Game = item; Score = 0; ResumeClock();
        variant = item.Variants.GetValueOrDefault(Effect) ?? item.Icon;
        Toy = Offset(180, 68);
        switch (item.Template)
        {
            case "pointer_enter":
                effectUntil = 0; Emit(); Say(T("say.ring")); break;
            case "throw_return":
                Change(Phase.Aim); Loop("watch"); Say(T("say.throw"), 3); break;
            case "chase":
                Change(Phase.Chase); Loop("watch"); Say(T("say.chase"), 3); break;
        }
    }
    void Emit() { Change(Phase.Emit); Once("blow"); }
    public void ToyDown(Point p)
    {
        Interacted();
        if (!CanUseToy(p)) return;
        if (phase == Phase.Float) { WinPoint(); return; }
        Picking = true; last = p; mouseTime = Now; speed = 0; textEnd = 0;
    }
    public void ToyUp(Point p)
    {
        if (!Picking) return;
        Picking = false; Toy = Safe(p);
        if (Food != null) { Change(Phase.Approach); return; }
        high = Toy.Y < Y - 130 * Unit || speed > 450;
        Change(Phase.Incoming);
        Once(high ? "bump" : "catch");
    }
    void TryRing(Point p)
    {
        if (Now - phaseTime < .3 || Dist(Toy, p) > 34 * Unit) return;
        WinPoint();
    }
    void WinPoint()
    {
        var game = Game!;
        Burst(Toy, game.Template == "pointer_enter" && variant == "frost" ? "snow" : "spark", 9);
        Score++; textEnd = 0;
        if (Score >= game.Rounds)
        {
            ApplyCare(CareKind.Game, game);
            Change(Phase.Done); Once("jump"); Say(T("say.done", Pet.LabelOf(game)), 1.45);
            Burst(new(X, Y - 80 * Unit), "star", 6); return;
        }
        if (game.Template == "throw_return") { Change(Phase.Return); return; }
        Once(game.Template == "chase" ? "play" : "jump"); Change(Phase.Send);
    }
    void UpdateToy(Point cursor, float dt)
    {
        if (ExternalPress && !Picking) return;
        if (cursor != previousPointer && PlayArea.Contains(cursor)) Interacted();
        previousPointer = cursor;
        if (Picking || HeldInZone) Interacted();
        if (!Picking && Now - lastInput > 30) { Cancel(); return; }
        float t = (float)(Now - phaseTime);
        if (Picking)
        {
            Toy = Safe(cursor);
            if (Dist(cursor, last) > 1) { speed = Dist(cursor, last) / (float)Math.Max(.01, Now - mouseTime); last = cursor; mouseTime = Now; }
            var m = Current.Mouth;
            if (Food is { Roast.Length: > 0 } && !roasted)
            {
                float dx = (Toy.X - m.X) * Sign / Unit;
                if (dx is > 17 and < 78 && Math.Abs(Toy.Y - m.Y) < 37 * Unit)
                {
                    heat += dt;
                    if (heat >= 1.2) { roasted = true; Burst(Toy, "spark", 6); Say(T("say.toasted"), 1); }
                }
                else heat = 0;
            }
            return;
        }
        PointF mouth = Current.Mouth;
        float q;
        switch (phase)
        {
            case Phase.Offer:
                if (t > 2.6) Change(Phase.Approach);
                break;
            case Phase.Approach:
                q = Math.Min(1, t / .56f); Toy = Arc(from, mouth, q, 18 * Unit);
                if (q < 1) break;
                Item item = Food!;
                if (!ApplyCare(item.FoodKind, item))
                {
                    Once("full"); Change(Phase.Bat); to = Offset(135, 28);
                    break;
                }
                Once(item.Animation); Burst(mouth, item.Animation == "chill" ? "snow" : "heart", 5);
                if (item.FoodKind == CareKind.Toy)
                {
                    Change(Phase.Bat); to = Offset(195, 19); Say(T("say.toy"), 1.25);
                }
                else
                {
                    effect = item.Roast.Length == 0 || roasted ? item.Effect : ""; effectUntil = Now + item.Seconds;
                    Change(Phase.Done);
                    if (effect == "frost") Say(T("say.frost"), 1.6);
                }
                break;
            case Phase.Bat:
                q = Math.Min(1, t / .88f); Toy = Arc(from, to, q, 38 * Unit);
                if (t > 1.25 && !HeldInZone) Cancel();
                break;
            case Phase.Emit:
                Toy = mouth;
                if (t > .44) { Change(Phase.Float); to = Offset(184 + (Score % 2) * 45, 54 + (Score % 3) * 44); }
                break;
            case Phase.Float:
                q = Math.Min(1, t / 1.13f); Toy = Arc(from, to, 1 - MathF.Pow(1 - q, 3), 13 * Unit);
                Toy = Safe(new(Toy.X, Toy.Y + MathF.Sin(t * 3) * 9 * Unit));
                TryRing(cursor);
                if (phase == Phase.Float && t > 5) Emit();
                break;
            case Phase.Send:
                if (t > .88)
                {
                    if (Game!.Template == "chase") { Change(Phase.Chase); Loop("watch"); }
                    else Emit();
                }
                break;
            case Phase.Aim: break;
            case Phase.Incoming:
                q = Math.Min(1, t / .32f);
                Toy = Arc(from, high ? Current.At(Pet.Head[0], Pet.Head[1] - 37) : Current.At(45, 119), q, (high ? 47 : 20) * Unit);
                if (q >= 1) WinPoint();
                break;
            case Phase.Return:
                q = Math.Clamp((t - .23f) / .64f, 0, 1); Toy = Arc(from, Offset(186, 48), q, 72 * Unit);
                if (q >= 1) { Change(Phase.Aim); Loop("watch"); }
                break;
            case Phase.Chase:
                if (!PlayArea.Contains(cursor))
                {
                    phaseTime = Now;
                    if (Action == "run") Loop("watch");
                    break;
                }
                var target = Safe(cursor);
                float distance = Dist(target, Toy);
                Toy = Arc(Toy, target, Math.Min(1, dt * 12), 0);
                float dx2 = Toy.X - X;
                if (!User.Locked && Math.Abs(dx2) > 75 * Unit)
                {
                    Right = dx2 > 0; X += Sign * dt * Unit * 170; Clamp();
                    X = Math.Clamp(X, PlayArea.Left + User.Size * .5f, PlayArea.Right - User.Size * .5f);
                    if (Support is { } platform) X = platform.Nearest(X);
                    if (Action != "run") Loop("run");
                }
                else if (Action == "run") Loop("watch");
                if (distance > 8 * Unit || Math.Abs(dx2) > 96 * Unit && !User.Locked && Support == null) phaseTime = Now;
                else if (t > .6) WinPoint();
                break;
            case Phase.Done:
                if (t > 1.55 && !HeldInZone) Cancel();
                break;
        }
    }
    static PointF Arc(PointF a, PointF b, float p, float height) =>
        new(a.X + p * (b.X - a.X), a.Y + p * (b.Y - a.Y) - height * 4 * p * (1 - p));
    void DrawToy(Graphics g)
    {
        if (Game != null && Score > 0 && Game.Rounds <= 6)
        {
            for (int i = 0; i < Score; i++)
                Props.Draw(g, "star", X + (i - (Score - 1) * .5f) * 18 * Unit, Y - 137 * Unit, 16 * Unit, Now);
        }
        if (phase is Phase.Emit or Phase.Send or Phase.Done) return;
        string icon = Food != null ? (roasted ? Food.Roast : Food.Icon) : variant;
        float scale = phase == Phase.Float ? Math.Min(1, (float)(Now - phaseTime) * 3 + .23f) * 65 : Game?.Template == "chase" ? 29 : 40;
        Pet.DrawItem(g, icon, Toy.X, Toy.Y, scale * Unit, Now);
        if (Picking && heat > 0 && !roasted) Props.Draw(g, "dot", Toy.X, Toy.Y + 21 * Unit, 22 * Unit, Now);
        if (phase is Phase.Aim or Phase.Offer && !Picking)
            Props.Draw(g, "pointer", Toy.X + 17 * Unit, Toy.Y + (18 + 4 * (float)Math.Sin(Now * 4)) * Unit, 24 * Unit, Now);
    }
}
