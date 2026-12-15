namespace DesktopPet;

internal sealed partial class Scene
{
    // Returning true means that the travel animation owns this tick. Player input,
    // care clocks and platform invalidation are resolved before this method.
    bool Travel(float dt, Point mouse, bool menu)
    {
        if (route == Route.Free)
        {
            if (sittingAfter && until == 0 && !menu && !Air && !Busy && Task == null && !Sleeping && Support != null)
            {
                sittingAfter = false;
                if (AllowTravel && Care.Energy > 20) Sit(false);
            }
            return false;
        }
        if (Crossing) { WalkScreens(mouse, dt, menu); return true; }
        if (route == Route.Chase) { ChasePointer(mouse, dt); return true; }
        if (GrabbingPointer)
        {
            if (Progress >= 1 || menu || !CanFollowPointer) StandStill();
            return true;
        }
        if (menu && !TravelLocked && !OnWall) return true;
        if (route == Route.Lost) { if (Progress >= 1) BeginFall(); return true; }
        if (route == Route.Balance)
        {
            if (Progress >= 1)
            {
                if (wobble) Sit(manual);
                else StandStill();
            }
            return true;
        }
        if (route == Route.Sit && Progress >= 1) SetRoute(Route.Seated, "sit_idle", manual ? double.PositiveInfinity : rng.Next(13, 32));
        if (Sitting || route == Route.Look || route == Route.Rise)
        {
            if (route == Route.Rise)
            {
                if (Progress >= 1) StandStill();
            }
            else if (Care.Energy <= 20 && Now >= stayAwake) { StandStill(); Sleep(false); }
            else if (Progress >= 1 || Support != null && Math.Abs(mouse.X - X) < User.Size * .5 && Math.Abs(mouse.Y - Y) < User.Size * .12)
            {
                if (Sitting) SetRoute(Route.Rise, "stand_up");
                else StandStill();
            }
            return true;
        }
        if (!manual && (ExternalPress || User.Focus || Care.Tired || Dist(mouse, new(X, Y)) < User.Size * .8f) &&
           route is Route.Approach or Route.Load) { StandStill(); return true; }

        if (destination is { } old)
        {
            float x = goal;
            Ledge? updated = Refresh(old, x);
            if (updated == null || !CanStand)
            {
                if (route is Route.Leap or Route.Pull) BeginFall();
                else StandStill();
                return true;
            }
            var target = updated.Value;
            float dx = target.Face.Bounds.Left - old.Face.Bounds.Left;
            if (route != Route.Approach)
            {
                float next = target.Nearest(goal + dx);
                if ((route is Route.Leap or Route.Pull) &&
                  (Math.Abs(next - goal) > User.Size * .55 || Math.Abs(target.Y - old.Y) > User.Size * .55 ||
                   route == Route.Leap && !Reachable(target, origin.Y, origin.X)))
                {
                    BeginFall(); return true;
                }
                goal = next;
            }
            destination = target;
        }
        if (climbing is { } w)
        {
            Wall? next = null;
            foreach (var candidate in Map.Walls)
            {
                if (!Allowed(candidate) || candidate.FaceRight != w.FaceRight) continue;
                if (w.Exit is { } oldExit ? candidate.Exit?.Same(oldExit.Face) == true :
                    candidate.ScreenEdge && candidate.X == w.X && candidate.Top == w.Top)
                {
                    next = candidate; break;
                }
            }
            if (!CanClimb || next == null)
            {
                if (route == Route.Approach) StandStill();
                else BeginFall();
                return true;
            }
            var nw = next.Value;
            if (route == Route.Approach) goal = WallCenter(nw);
            else if (route != Route.Launch)
            {
                float shift = nw.Top - w.Top;
                Y += shift; origin.Y += shift;
                X = WallCenter(nw); highest += shift;
                if (Y > nw.Bottom + 6 || Y < Desk.Top || X < Desk.Left || X > Desk.Right) { BeginFall(); return true; }
            }
            climbing = nw;
        }
        switch (route)
        {
            case Route.Approach:
                if (!OnSurface(Math.Clamp(goal, Desk.Left + User.Size * .5f, Desk.Right - User.Size * .5f))) { StandStill(); break; }
                float diff = goal - X;
                Right = diff > 0;
                float distance = dt * (DesktopGame ? GameSpeed : Unit * 220);
                X += Math.Clamp(diff, -distance, distance);
                if (Support is { } floor) localX = X - floor.Face.Bounds.Left;
                if (Math.Abs(diff) > distance) break;
                if (climbing is { } wall)
                {
                    if (Y > wall.Bottom + 4)
                    {
                        if (Y - wall.Bottom > MaxRise || !Pet.Exploration.CanJump) { StandStill(); break; }
                        origin = new(X, Y); Right = wall.FaceRight; Support = null;
                        SetRoute(Route.Launch, "jump", .52);
                    }
                    else Grab(wall);
                }
                else if (destination is { } dst) LoadJump(dst);
                else StandStill();
                break;
            case Route.Load:
                if (Progress >= 1 && destination is { } target) BeginLeap(target);
                break;
            case Route.Leap:
                if (destination is not { } land) { BeginFall(); break; }
                float t = Progress;
                float apex = Math.Max(0, Math.Min(origin.Y, land.Y) - Desk.Top - User.Size * 1.05f);
                var p = Arc(origin, new(goal, land.Y), t, Math.Min(apex, Unit * 80 + Math.Abs(land.Y - origin.Y) * .26f));
                float oldY = Y; X = p.X; Y = p.Y;
                if (t >= 1) FinishTrip(land);
                else if (Y > oldY && TryLand(oldY, Y)) { FinishTrip(Support!.Value); }
                break;
            case Route.Launch:
                if (climbing is not { } launch) { BeginFall(); break; }
                var air = Arc(origin, new(WallCenter(launch), launch.Bottom), Progress, User.Size * .27f);
                X = air.X; Y = air.Y;
                if (Progress >= 1) Grab(launch);
                break;
            case Route.Grip:
                if (Progress >= 1) SetRoute(Route.Ascend, "climb");
                break;
            case Route.Ascend:
                Y = Math.Max(highest, Y - Unit * dt * (DesktopGame ? 240 : 104));
                if (Y <= highest)
                {
                    if (climbing?.Exit != null) SetRoute(Route.Hang, "hang", .75);
                    else SetRoute(Route.Pause, "climb_look", 1.3);
                }
                else if (origin.Y - Y > 1.12f * User.Size && highest + User.Size * .65f < Y)
                    SetRoute(Route.Pause, "climb_look", .76);
                break;
            case Route.Pause:
                if (Progress < 1) break;
                if (Y > highest + 1) { origin.Y = Y; SetRoute(Route.Ascend, "climb"); }
                else if (Pet.Exploration.CanJump) SetRoute(Route.Slide, "wall_slide", .37);
                else SetRoute(Route.Slide, "wall_slide", 6);
                break;
            case Route.Hang:
                if (Progress >= 1) SetRoute(Route.Peek, "peek", .7);
                break;
            case Route.Peek:
                if (Progress >= 1 && climbing?.Exit is { } exit)
                {
                    origin = new(X, Y); destination = exit;
                    goal = exit.Nearest(X); climbing = null; SetRoute(Route.Pull, "pull_up");
                }
                break;
            case Route.Pull:
                if (destination is not { } edge) { BeginFall(); break; }
                float u = Math.Clamp((Progress - .2f) / .8f, 0, 1);
                X = origin.X + (goal - origin.X) * u * u * (3 - 2 * u);
                Y = origin.Y + (edge.Y - origin.Y) * (1 - (1 - u) * (1 - u)) - Unit * 16 * MathF.Sin(u * MathF.PI);
                if (u >= 1) FinishTrip(edge);
                break;
            case Route.Slide:
                Y += dt * Unit * 117;
                if (Y >= Desk.Bottom || climbing is { } slide && Y >= slide.Bottom) { Y = Math.Min(Desk.Bottom, Y); BeginFall(); break; }
                if (Progress >= 1)
                {
                    Right = !Right; climbing = null;
                    origin = new(X, Y); SetRoute(Route.Kick, "wall_jump", .42);
                }
                break;
            case Route.Kick:
                var kick = Arc(origin, new(origin.X + Sign * User.Size * 1.05f, origin.Y), Progress, User.Size * .43f);
                X = kick.X; Y = kick.Y; Clamp();
                if (Progress >= 1) { BeginFall(); vx = Sign * Unit * 170; }
                break;
        }
        return true;
    }
    void DrawLanding(Graphics g)
    {
        if (route != Route.Load || destination is not { } ledge) return;
        using var line = new Pen(Color.FromArgb(215, Pet.Tint), 3);
        g.DrawLine(line, goal - 36 * Unit, ledge.Y, goal + 36 * Unit, ledge.Y);
    }
}
internal sealed partial class Pet
{
    readonly Dictionary<int, int> footCache = [];
    public int FootCorrection(int frame)
    {
        if (footCache.TryGetValue(frame, out int cached)) return cached;
        var rows = Runs(frame);
        int bottom = rows.Length > 0 ? rows[^1].Bottom - 1 : 197;
        return footCache[frame] = Math.Clamp(197 - bottom, -8, 90);
    }
}
