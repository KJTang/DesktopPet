namespace DesktopPet;

internal sealed partial class Scene
{
    // All observations are local to this scene. A reused HWND alone is not an identity.
    (nint Id, uint Owner)? foreground, visiting;
    double foregroundSince, idleAfter = 8, nextResponse, sampledAt, motionAt = double.NegativeInfinity;
    double strollAt = 8;
    Point? pointerSample;

    bool AllowTravel => User.AutonomousActivities && User.ExploreMode >= 2 && !User.Focus &&
        !User.Locked && !PointerDisabled && Pet.Exploration.Activity > 0 && Pet.IdleActions.Length > 0;
    bool ReadyToRoam => AllowTravel && !ExternalPress && Now >= quietUntil && Now >= idleAfter &&
        Now >= placedUntil && Now - stableAt >= 1 && Care.Energy > 20;
    float Pace => Care.Tired || Care.Hungry || Care.Feeling == "sad" ? .75f : 1f;

    void StopAutonomy()
    {
        sittingAfter = false;
        if (manual || route is Route.Lost or Route.Balance || Held || Busy || Sleeping || Task != null || preview) return;
        if (Exploring)
        {
            if (Support == null && Y < Desk.Bottom) BeginFall();
            else StandStill();
        }
        else if (autoPose && (!User.AutonomousActivities || Action == "run")) StandStill();
    }

    void ObserveActivity(Point p, bool menu, bool resumed)
    {
        ObserveDisplay(p);
        (nint, uint)? active = AllowTravel && Map.ActiveWindow is { } w ? (w.Id, w.Owner) : null;
        if (foreground != active || resumed)
        {
            foreground = active;
            foregroundSince = Now;
        }
        if (menu || resumed || Held || Busy || Sleeping || Task != null || preview)
            idleAfter = Now + 8;
        if (AllowTravel && (Exploring || autoPose && Action == "run"))
            strollAt = Now + (User.ExploreMode == 3 ? 24 : 40) / Pet.Exploration.Activity;
        if (!AllowTravel || resumed || visiting != null && visiting != foreground ||
            (ExternalPress || menu) && Action == "run")
            StopAutonomy();

        if (!ReadyToRoam || menu || Air || Exploring || hovered != Status.None || !Desk.Contains(p))
        {
            pointerSample = null;
            motionAt = double.NegativeInfinity;
            return;
        }
        // Ignore small jitters and don't turn a stationary pointer into a standing target.
        if (pointerSample is { } sample && Now - sampledAt < .65)
        {
            if (Dist(sample, p) < User.Size * .32f) return;
            motionAt = Now;
        }
        pointerSample = p;
        sampledAt = Now;
    }

    float ChaseGap => User.Size * .68f + BodyPadding;

    // A motionless pointer and a desktop with no reachable windows still allow
    // a short walk. Keep the path on the current surface and clear of the pointer.
    bool Stroll(Point p)
    {
        if (!ReadyToRoam || !Pet.Motions.ContainsKey("run") || !Pet.IdleActions.Contains("run")) return false;
        float left = X - (Support?.Left ?? Desk.Left + User.Size * .5f);
        float right = (Support?.Right ?? Desk.Right - User.Size * .5f) - X;
        if (p.Y > Y - User.Size * 1.25f && p.Y < Y + BodyPadding)
        {
            if (p.X < X) left = Math.Min(left, X - p.X - ChaseGap);
            else right = Math.Min(right, p.X - X - ChaseGap);
        }
        if (Math.Max(left, right) < User.Size * .35f) return false;
        Right = right > left;
        double duration = Math.Min(1.8 + rng.NextDouble() * .8, Math.Max(left, right) / (105 * Unit * Pace));
        Loop("run"); autoPose = true; walkUntil = Now + duration;
        return true;
    }

    float ChaseTarget(Point p)
    {
        float target = p.X - Math.Sign(p.X - X) * ChaseGap;
        float half = Math.Min(Desk.Width, User.Size) * .5f;
        return Support?.Nearest(target) ?? Math.Clamp(target, Desk.Left + half, Desk.Right - half);
    }
    bool RespondToPointer(Point p)
    {
        if (Now - motionAt > 1.2 || Now < nextResponse || !ReadyToRoam) return false;
        float dx = Math.Abs(p.X - X), above = (Y - p.Y) / User.Size;
        if (dx >= ChaseGap + User.Size * .5f && Math.Abs(ChaseTarget(p) - X) >= User.Size * .35f &&
            Pet.Motions.ContainsKey("run"))
        {
            Right = p.X > X;
            SetRoute(Route.Chase, "run", 3.5);
        }
        else if (dx < User.Size && above is > 1.25f and < 2.5f && Now - motionAt >= .45 &&
            Pet.Motions.ContainsKey("wave"))
        {
            Right = p.X > X;
            Once("wave");
            autoPose = true;
            Burst(Current.At(85, 35), "note", 2);
        }
        else return false;
        nextResponse = Now + (User.ExploreMode == 3 ? 24 : 45) / Pet.Exploration.Activity;
        return true;
    }
    void ChasePointer(Point p, float dt)
    {
        if (!Desk.Contains(p) && StartScreenWalk(chasing: true)) return;
        if (!ReadyToRoam || !Desk.Contains(p)) { StandStill(); return; }
        float diff = ChaseTarget(p) - X;
        if (Progress >= 1 || Math.Abs(p.X - X) <= ChaseGap || Math.Abs(diff) < 1)
        {
            StandStill();
            Right = p.X > X;
            Once(Pet.Motions.ContainsKey("curious") ? "curious" : "watch");
            autoPose = true;
            return;
        }
        Right = diff > 0;
        float step = 210 * Unit * Pace * dt;
        X += Math.Clamp(diff, -step, step);
        if (Support is { } ledge) localX = X - ledge.Face.Bounds.Left;
    }
}
