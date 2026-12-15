namespace DesktopPet;

internal sealed partial class Scene
{
    // All observations are local to this scene. A reused HWND alone is not an identity.
    (nint Id, uint Owner)? foreground, visiting;
    double foregroundSince, idleAfter = 8, nextResponse, sampledAt, motionAt = double.NegativeInfinity;
    double strollAt = 8;
    Point? pointerSample;
    Point? dwellAnchor;
    double dwellSince, nextGrab;
    bool grabbedHere, resumePursuit;
    Point grabTarget;
    PointF grabOffset;
    public bool GrabbingPointer => route == Route.Swipe;

    bool AllowTravel => User.AutonomousActivities && User.ExploreMode >= 2 && !User.Focus &&
        !User.Locked && !PointerDisabled && Pet.Exploration.Activity > 0 && Pet.IdleActions.Length > 0;
    bool CanFollowPointer => AllowTravel && !ExternalPress && Now >= quietUntil && Now >= idleAfter &&
        Now >= placedUntil && Care.Energy > 20;
    bool ReadyToRoam => CanFollowPointer && Now - stableAt >= 1;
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
            (ExternalPress || menu) && (Action == "run" || GrabbingPointer || resumePursuit))
            StopAutonomy();

        if (!CanFollowPointer || menu || Held || Busy || resumed) resumePursuit = false;
        if (!CanFollowPointer || menu || Held || Busy || Air || !Desk.Contains(p) ||
            PointerDistance(p) > User.Size * 1.4f)
        {
            dwellAnchor = null;
            if (!GrabbingPointer && (!Desk.Contains(p) || PointerDistance(p) > User.Size * 1.65f)) grabbedHere = false;
        }
        else if (dwellAnchor is not { } anchor || Dist(p, anchor) > Math.Max(6, User.Size * .07f))
        {
            dwellAnchor = p;
            dwellSince = Now;
        }

        if (!ReadyToRoam || menu || Air || Exploring || !Desk.Contains(p))
        {
            pointerSample = null;
            motionAt = double.NegativeInfinity;
            return;
        }
        // Only substantial motion starts a long chase. Nearby grabs use dwell instead.
        if (pointerSample is { } sample && Now - sampledAt < .65)
        {
            if (Dist(sample, p) < User.Size * .32f) return;
            motionAt = Now;
        }
        pointerSample = p;
        sampledAt = Now;
    }

    float ChaseGap => User.Size * .68f + BodyPadding;
    float PointerDistance(Point p) => Dist(p, new(X, Y - User.Size * .55f));
    bool ClearLanding(Ledge edge) => edge.Left <= displayPointer.X - ChaseGap || edge.Right >= displayPointer.X + ChaseGap;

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

    bool TryGrabPointer(Point p)
    {
        if (dwellAnchor == null || grabbedHere || Now < nextGrab || !CanFollowPointer) return false;
        string motion = Pet.Motions.ContainsKey("catch") ? "catch" : "bump";
        if (!Pet.Motions.ContainsKey(motion)) return false;
        Right = p.X > X;
        if (Now - dwellSince < .7)
        {
            if (Action == "run") Loop("watch");
            return true;
        }
        grabbedHere = true;
        nextGrab = Now + 8;
        grabTarget = p;
        float safe = User.Size * .52f + BodyPadding + 3;
        float dx = Sign * Math.Clamp(Math.Abs(p.X - X) - safe, 0, User.Size * .44f);
        float clearance = Math.Abs(p.X - X) >= safe ? User.Size * .78f : User.Size * 1.16f + BodyPadding;
        float lift = Pet.Exploration.CanJump && !Care.Tired ? Math.Clamp(Y - p.Y - clearance, 0,
            Math.Max(0, Y - Desk.Top - User.Size * 1.08f)) : 0;
        grabOffset = new(dx, -lift);
        SetRoute(Route.Swipe, motion);
        return true;
    }

    void StartPursuit(Point p)
    {
        Right = p.X > X;
        SetRoute(Route.Chase, "run");
        nextResponse = Now + (User.ExploreMode == 3 ? 24 : 45) / Pet.Exploration.Activity;
    }

    bool ResumePursuit()
    {
        if (!resumePursuit || !CanFollowPointer) return false;
        StandStill();
        StartPursuit(displayPointer);
        return true;
    }

    void DrawSwipe(Graphics g)
    {
        // Reach toward the cursor and retract without drawing over its tip.
        float t = Progress;
        if (t < .1f || t > .85f) return;
        var paw = Current.At(48, 114);
        float distance = Dist(paw, grabTarget);
        if (distance < 28 * Unit) return;
        float amount = MathF.Sin((t - .1f) / .75f * MathF.PI);
        var point = Arc(paw, grabTarget, amount * (1 - 26 * Unit / distance), 0);
        Props.Draw(g, "paw", point.X, point.Y, 26 * amount * Unit, Now);
    }

    bool RespondToPointer(Point p)
    {
        if (!ReadyToRoam || !Desk.Contains(p)) return false;
        if (TryGrabPointer(p)) return true;
        if (Now - motionAt > 1.2 || Now < nextResponse || !Pet.Motions.ContainsKey("run") ||
            PointerDistance(p) <= User.Size * 1.4f) return false;
        // A pointer already overhead should not spend the chase cooldown when
        // there is no route to a higher surface.
        if (Math.Abs(p.X - X) <= ChaseGap && Support == null)
            return Now - lastPointerMove >= .25 && Y - p.Y > User.Size * 1.5f && TryPointerLedge(p);
        StartPursuit(p);
        return true;
    }

    void ChasePointer(Point p, float dt)
    {
        if (!Desk.Contains(p) && StartScreenWalk(chasing: true)) return;
        if (!CanFollowPointer || !Desk.Contains(p)) { StandStill(); return; }
        if (Support is { } perch && (p.Y > Y + User.Size * .25f || Math.Abs(perch.Nearest(p.X) - p.X) > ChaseGap))
        {
            BeginFall(true);
            resumePursuit = true;
            return;
        }
        if (Now - lastPointerMove >= .25 && Y - p.Y > User.Size * 1.5f && TryPointerLedge(p)) return;
        float dx = p.X - X;
        float remaining = Math.Abs(dx) - ChaseGap;
        if (remaining <= 1)
        {
            if (TryGrabPointer(p)) return;
            if (Now - lastPointerMove < .35)
            {
                if (Action == "run") Loop("watch");
                return;
            }
            StandStill(); Right = dx > 0;
            Once(Pet.Motions.ContainsKey("curious") ? "curious" : "watch");
            autoPose = true;
            return;
        }
        if (Action != "run") Loop("run");
        Right = dx > 0;
        // Progress depends on remaining distance, not elapsed animation time.
        float speed = Math.Clamp(remaining * 1.6f, 255 * Unit, 630 * Math.Max(1, Unit)) * Pace;
        X += Sign * Math.Min(remaining, speed * dt);
        if (Support is { } ledge) localX = X - ledge.Face.Bounds.Left;
    }

    bool TryPointerLedge(Point p)
    {
        if (!CanStand || Care.Tired || Now < planAt || !TripAvailable()) return false;
        planAt = Now + .3;
        var weights = Pet.Exploration.Behaviors;
        resumePursuit = true;
        foreach (var edge in Map.Ledges.Where(l => l.Y < Y && l.Y >= p.Y && ClearLanding(l) &&
            l.Y - p.Y <= User.Size * 1.5f && Math.Abs(l.Nearest(p.X) - p.X) <= ChaseGap)
            .OrderBy(l => Math.Abs(l.Y - p.Y - User.Size * .55f)))
        {
            if (!(weights.GetValueOrDefault("jumpWindow", 30) > 0 && PlanJump(edge.Face)) &&
                !(weights.GetValueOrDefault("climbWall", 20) > 0 && Climb(edge.Face))) continue;
            RecordTrip();
            return true;
        }
        resumePursuit = false;
        return false;
    }
}
