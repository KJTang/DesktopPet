namespace DesktopPet;

internal sealed partial class Scene
{
    public Item? Food { get; private set; }
    public Item? Game { get; private set; }
    public PointF Toy { get; private set; }
    public int Score { get; private set; }
    public bool DesktopGame => Game?.NeedsMovement == true;
    enum Phase { Offer, Approach, Bat, Aim, Flight, Fetch, Pickup, Return, Send, Emit, Float, Chase, Done }
    Phase phase;
    double phaseTime, heat;
    bool roasted;
    PointF from, to;
    string variant = "";
    float Sign => Right ? 1 : -1;
    PointF Offset(float forward, float up) => Safe(new(X + Sign * forward * Unit, Y - up * Unit));
    PointF Safe(PointF point)
    {
        var r = Desk;
        float border = Math.Min(Math.Min(r.Width, r.Height) / 2f, 24 * Unit);
        return new(Math.Clamp(point.X, r.Left + border, r.Right - border), Math.Clamp(point.Y, r.Top + border, r.Bottom - border));
    }
    void Change(Phase value)
    {
        phase = value; phaseTime = Now; from = Toy;
    }
    public void Offer(Item item)
    {
        if (!BeginPlay(null)) return;
        Food = item; ResumeClock();
        roasted = false; heat = 0; Toy = previousPointer;
        Change(Phase.Offer); Loop("watch");
        if (NeedsGrill) PlayArea = GrillBounds;
        Notify(item.Roast.Length > 0 ? T("notice.roast") : T("notice.feed"), 3.4, item.Roast.Length > 0 ? "grill" : item.Icon);
    }
    public void Play(Item item)
    {
        if (!BeginPlay(item)) return;
        Game = item; Score = 0; ResumeClock();
        variant = item.Variants.GetValueOrDefault(Effect) ?? item.Icon;
        Toy = Offset(180, 68);
        switch (item.Template)
        {
            case "pointer_enter":
                effectUntil = 0; Emit(); Notify(T("notice.ring"), icon: variant); break;
            case "throw_return":
                PrepareThrow(); Notify(T("notice.throw"), 3, variant); break;
            case "chase":
                Toy = previousPointer; StartChase(); Notify(T("notice.chase"), 3, variant); break;
        }
    }
    void Emit()
    {
        Change(Phase.Emit); Once("blow");
        if (PlayArea.IsEmpty) PlayArea = TargetBox(Current.Mouth, RingRadius + 8 * Unit);
    }
    public void ToyDown(Point p)
    {
        Interacted();
        if (!CanUseToy(p)) return;
        if (phase == Phase.Float) { WinPoint(); return; }
        Picking = true; press = last = p; mouseTime = Now; velocity = default; popupEnd = 0;
    }
    public void ToyUp(Point p)
    {
        if (!Picking) return;
        Picking = false;
        Throw(p);
    }
    void TryRing(Point p)
    {
        if (!CanUseToy(p) || Dist(Toy, p) > 34 * Unit) return;
        WinPoint();
    }
    void WinPoint()
    {
        var game = Game!;
        if (game.Template != "pointer_enter") Burst(Toy, "spark", 9);
        if (game.Template == "chase") chaseStart = previousPointer;
        Score++; popupEnd = 0;
        if (Score >= game.Rounds)
        {
            ApplyCare(CareKind.Game, game); PlayArea = Rectangle.Empty;
            Change(Phase.Done); Once("jump"); Notify(T("notice.done", Pet.LabelOf(game)), icon: "star");
            Burst(new(X, Y - 80 * Unit), "star", 6); return;
        }
        if (game.Template == "throw_return") { PrepareThrow(returning: true); return; }
        Once(game.Template == "chase" ? "play" : "jump"); Change(Phase.Send);
    }
    void UpdateToy(Point cursor, float dt)
    {
        if (ExternalPress && !Picking)
        {
            heat = catchTime = 0;
            return;
        }
        if (cursor != previousPointer) Interacted();
        previousPointer = cursor;
        if (Picking || HeldInZone || DesktopGame && Exploring) Interacted();
        if (!Picking && Now - lastInput > 30) { Cancel(); return; }
        float t = (float)(Now - phaseTime);
        if (Picking) { TrackThrow(cursor); return; }
        if (HeldInZone) return;
        PointF mouth = Current.Mouth;
        float q;
        switch (phase)
        {
            case Phase.Offer:
                OfferAtPointer(cursor, dt);
                break;
            case Phase.Approach:
                q = Math.Min(1, t / .24f); Toy = Arc(from, mouth, q, 7 * Unit);
                if (q < 1) break;
                Item item = Food!;
                var result = ApplyCare(item.FoodKind, item);
                if (!result.Allowed)
                {
                    Once("full"); Change(Phase.Bat); to = Offset(135, 28);
                    Notify(T(result.TooFull ? "notice.full" : "notice.digest"), icon: "bowl");
                    break;
                }
                Once(item.Animation); Burst(mouth, item.Animation == "chill" ? "snow" : "heart", 5);
                if (item.FoodKind == CareKind.Toy)
                {
                    Change(Phase.Bat); to = Offset(195, 19); ShowReaction("ball");
                }
                else
                {
                    effect = item.Effect; effectUntil = Now + item.Seconds;
                    Change(Phase.Done);
                    if (effect == "frost") Notify(T("notice.frost"), icon: "snow");
                    else ShowReaction("heart");
                }
                break;
            case Phase.Bat:
                q = Math.Min(1, t / .88f); Toy = Arc(from, to, q, 38 * Unit);
                if (t > 1.25 && !HeldInZone) Cancel(keepPopup: true);
                break;
            case Phase.Emit:
                Toy = mouth;
                if (t > .44) { Change(Phase.Float); to = RingTarget(); }
                break;
            case Phase.Float:
                q = Math.Min(1, t / 1.13f); Toy = Arc(from, to, 1 - MathF.Pow(1 - q, 3), 13 * Unit);
                Toy = new(Toy.X, Toy.Y + MathF.Sin(t * 3) * 9 * Unit);
                PlayArea = TargetBox(Toy, RingRadius + 8 * Unit);
                TryRing(cursor);
                if (phase == Phase.Float && t > 5) Emit();
                break;
            case Phase.Send:
                if (t > .88)
                {
                    if (Game!.Template == "chase") StartChase();
                    else Emit();
                }
                break;
            case Phase.Aim: break;
            case Phase.Flight:
            case Phase.Fetch:
            case Phase.Pickup:
            case Phase.Return:
                UpdateFetch(t, dt);
                break;
            case Phase.Chase:
                UpdateChase(cursor, dt);
                break;
            case Phase.Done:
                if (t > 1.55 && !HeldInZone) Cancel(keepPopup: true);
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
        if (NeedsGrill) DrawGrill(g);
    }
    void DrawItem(Graphics g)
    {
        string icon = Food != null ? (roasted ? Food.Roast : Food.Icon) : variant;
        float scale = phase == Phase.Float ? Math.Min(1, (float)(Now - phaseTime) * 3 + .23f) * 65 : Game?.Template == "chase" ? 29 : 40;
        Pet.DrawItem(g, icon, Toy.X, Toy.Y, scale * Unit, Now);
        if (phase == Phase.Aim && !Picking)
            Props.Draw(g, "pointer", Toy.X + 17 * Unit, Toy.Y + (18 + 4 * (float)Math.Sin(Now * 4)) * Unit, 24 * Unit, Now);
    }
}
