namespace DesktopPet;

internal sealed partial class Scene
{
    public readonly Terrain Map = new();
    public Ledge? Support { get; private set; }
    enum Route { Free, Chase, Swipe, Cross, Approach, Load, Leap, Launch, Grip, Ascend, Pause, Hang, Peek, Pull, Slide, Kick, Sit, Seated, Rise, Look, Balance, Lost }
    Route route;
    Ledge? destination, second, snap;
    Wall? climbing, wallHint;
    PointF origin;
    float goal, localX, highest, lastWall;
    bool manual, sittingAfter, skipShelves, restoreSleep, restoreManual, wobble;
    double routeAt, routeLength, edgeSince, placedUntil, nextTrip, stableAt, settleAt;
    readonly Queue<string> memory = new();
    readonly Queue<double> trips = new();
    nint previousWindow;
    public bool Tracking => Support != null || Air || route != Route.Free;
    double quietUntil;
    public void ScanSurfaces()
    {
        var faces = Terrain.Windows();
        if (Support is { } perch && !Busy && !Held && !User.Locked)
        {
            var current = faces.Find(w => perch.Same(w) && w.CanStand);
            if (current.Id != 0)
            {
                var p = new Point(current.Bounds.Left + (int)localX, current.Bounds.Top - 1);
                var next = Screen.FromPoint(p).WorkingArea;
                if (next.Contains(p)) Desk = next;
            }
        }
        Map.Scan(Desk, User.Size, faces);
    }
    public bool TravelLocked => route is Route.Load or Route.Leap or Route.Launch or Route.Pull or Route.Kick or Route.Lost ||
        Crossing && Y < Desk.Bottom;
    public bool Sitting => route is Route.Seated or Route.Sit;
    public bool InTransit => route != Route.Free && route != Route.Seated;
    public bool Exploring => route != Route.Free;
    public bool OnWall => route is Route.Grip or Route.Ascend or Route.Pause or Route.Hang or Route.Peek or Route.Slide;
    public bool HasWindow => Support != null;
    bool CanStand => User.ExploreMode != 0 && User.Ledges && !User.Locked;
    bool CanClimb => User.ExploreMode != 0 && User.Walls && !User.Locked && Pet.Exploration.CanClimb &&
        Pet.Motions.ContainsKey("climb") && Pet.Motions.ContainsKey("wall_grab");
    bool CanSit => Pet.Exploration.CanSit && Pet.Motions.ContainsKey("sit_idle");
    float Progress => (float)Math.Clamp((Now - routeAt) / Math.Max(.001, routeLength), 0, 1);
    float GripX => (96 - Pet.Exploration.Grip[0]) * K;
    float GripY => (197 - Pet.Exploration.Grip[1]) * K;

    Pose MakePose()
    {
        var elapsed = Now - since;
        if (route is Route.Leap or Route.Launch) elapsed = Pet.Duration(Action) * (.22 + .59 * Progress);
        if (route == Route.Load) elapsed = Pet.Duration(Action) * .21 * Progress;
        var f = Pet.Frame(Action, elapsed, until == 0 && (!InTransit || Action is "run" or "climb" or "wall_slide" or "ledge_look"));
        float amount = route switch { Route.Seated => 1, Route.Sit => Progress, Route.Rise => 1 - Progress, _ => 0 };
        float dx = (96 - Pet.Exploration.Seat[0]) * amount * K * (Right ? -1 : 1);
        float dy = Support != null ? (197 - Pet.Exploration.Seat[1]) * K * amount : 0;
        if (GrabbingPointer)
        {
            float reach = 4 * Progress * (1 - Progress);
            dx += grabOffset.X * reach;
            dy += grabOffset.Y * reach;
        }
        // Jump cells already contain a vertical lift. Use one trajectory in world space.
        if ((route is Route.Leap or Route.Launch) && Pet.Motions.ContainsKey("jump")) dy += Pet.FootCorrection(f[0]) * K;
        return new(new(X + dx, Y + dy), K, Right, f);
    }

    void SetRoute(Route next, string action, double seconds = 0)
    {
        route = next; routeAt = Now;
        if (!Pet.Motions.ContainsKey(action)) action = next switch
        {
            Route.Grip or Route.Ascend or Route.Pause or Route.Hang or Route.Peek or Route.Pull => "climb",
            Route.Leap or Route.Kick => "jump",
            Route.Lost => "fall",
            _ => "idle"
        };
        routeLength = seconds > 0 ? seconds : Pet.Duration(action);
        Loop(action);
    }
    public void StandStill()
    {
        if (Crossing) { steps.Clear(); Clamp(); }
        route = Route.Free; destination = second = snap = null; climbing = wallHint = null; sittingAfter = false;
        visiting = null; resumePursuit = false;
        manual = false; walkUntil = 0;
        if (!Busy && !Sleeping) Loop(Task?.Animation ?? "idle");
        decision = Now + 8;
    }
    public void Detach()
    {
        StandStill(); Support = null; restoreSleep = restoreManual = skipShelves = wobble = false;
        nextTrip = Now + 45; placedUntil = Now + 60;
    }
    public void ReconcileSettings()
    {
        if (User.Locked)
        {
            Detach(); Air = false; vx = vy = 0; Clamp();
        }
        else if ((!CanStand && Support != null) || (OnWall && !CanClimb) || User.ExploreMode == 0)
        {
            bool suspended = Support == null && Y < Desk.Bottom;
            if (!CanStand) Support = null;
            StandStill();
            if (Support == null && (suspended || Y < Desk.Bottom)) Drop();
        }
        else if (!AllowTravel) StopAutonomy();
    }
    void Bind(Ledge edge, float x)
    {
        Support = edge; X = edge.Nearest(x); Y = edge.Y; localX = X - edge.Face.Bounds.Left; previousWindow = edge.Face.Id;
        Air = false; vx = vy = 0; stableAt = Now; skipShelves = false;
    }
    void LostSupport()
    {
        if (HeldInZone || Picking) return;
        if (Busy) Cancel();
        restoreSleep = Sleeping; restoreManual = ManualSleep;
        Support = null; StandStill(); vx = vy = 0;
        SetRoute(Route.Lost, "surprise_fall", .23);
    }
    Ledge? Refresh(Ledge old, float desired)
    {
        Ledge? match = null;
        foreach (var candidate in Map.Ledges)
        {
            if (!candidate.Same(old.Face)) continue;
            if (match == null || Math.Abs(candidate.Nearest(desired) - desired) < Math.Abs(match.Value.Nearest(desired) - desired)) match = candidate;
        }
        return match;
    }
    void Follow()
    {
        if (Support is not { } old || Held || Air) return;
        var next = Refresh(old, X);
        if (!CanStand || next == null) { LostSupport(); return; }
        var rect = next.Value.Face.Bounds;
        float preferred = rect.Left + localX;
        next = Refresh(old, preferred);
        var s = next!.Value;
        float shift = rect.Left - old.Face.Bounds.Left;
        float nx = s.Nearest(Exploring && route == Route.Approach || Action == "run" ? X + shift : preferred);
        float travel = Dist(new(nx, s.Y), new(X, Y));
        if (Busy && (!DesktopGame || phase is Phase.Aim or Phase.Return))
        {
            if (travel > 1) LostSupport();
            return;
        }
        if (travel > 0) stableAt = Now;
        if (Math.Abs(nx - (X + shift)) > User.Size * 1.7f) { LostSupport(); return; }
        if (route == Route.Approach) goal = s.Nearest(goal + shift);
        X = nx; Y = s.Y; Support = s;
        if (!s.Fits(preferred)) localX = nx - rect.Left;
        if (travel > Unit * 24 && Now > settleAt && !Busy && !Sleeping && Task == null && !preview &&
            (route is Route.Free or Route.Seated) && !User.Focus)
        {
            wobble = Sitting; settleAt = Now + 1.4;
            SetRoute(Route.Balance, "balance", .65);
        }
    }
    bool TryLand(float previousY, float nextY)
    {
        if (!CanStand || skipShelves || nextY < previousY) return false;
        Ledge? hit = null;
        foreach (var edge in Map.Ledges)
        {
            if (previousY > edge.Y || nextY < edge.Y || !edge.Fits(X)) continue;
            if (hit == null || edge.Y < hit.Value.Y) hit = edge;
        }
        if (hit == null) return false;
        Bind(hit.Value, X); return true;
    }
    void Land()
    {
        Air = false; vx = vy = 0; skipShelves = false;
        if (ResumePursuit()) return;
        if (restoreSleep) { restoreSleep = false; Sleep(restoreManual); }
        else { Once("land"); Burst(new(X, Y - 6), "puff", 5); }
    }

    void FindSnap(Point cursor)
    {
        snap = null; wallHint = null;
        if (!Dragging) return;
        float snapDist = 16 * DpiScale;
        if (CanStand) foreach (var edge in Map.Ledges)
        {
            if (Math.Abs(edge.Y - Y) <= snapDist && Math.Abs(edge.Nearest(X) - X) <= snapDist)
            {
                snap = edge; snapDist = Math.Abs(edge.Y - Y);
            }
        }
        if (snap != null || !CanClimb) { edgeSince = Now; return; }
        foreach (var w in Map.Walls)
        {
            if (!Allowed(w) || Y < w.Top + GripY || Y > w.Bottom + 8) continue;
            float side = w.FaceRight ? 1 : -1;
            float gap = (w.X - X) * side;
            if (Math.Abs(w.X - cursor.X) > 18 * DpiScale && (gap < 0 || gap > User.Size * .66f)) continue;
            if (lastWall != w.X) { edgeSince = Now; lastWall = w.X; }
            if (Now - edgeSince >= .25) wallHint = w;
            return;
        }
        edgeSince = Now; lastWall = float.NaN;
    }
    void DrawHint(Graphics g)
    {
        using var line = new Pen(Color.FromArgb(220, Pet.Tint), Math.Max(3, 3 * Unit));
        if (Dragging && snap is { } shelf)
        {
            float x = shelf.Nearest(X); g.DrawLine(line, x - 42 * Unit, shelf.Y, x + 42 * Unit, shelf.Y);
        }
        else if (Dragging && wallHint is { } w)
        {
            Props.Draw(g, "paw", w.X + (w.FaceRight ? -20 : 20) * Unit, Y - 78 * Unit, 30 * Unit, Now);
        }
    }
    bool Place()
    {
        placedUntil = Now + 60;
        if (Math.Abs(vx) + Math.Abs(vy) > 760 * Unit) return false;
        if (snap is { } ledge && CanStand) { Bind(ledge, X); snap = null; Land(); return true; }
        if (wallHint is { } wall && CanClimb) { manual = true; Grab(wall); return true; }
        return false;
    }
    bool Allowed(Wall wall) => wall.Bottom - wall.Top >= GripY &&
        (wall.ScreenEdge || (CanStand && Pet.Motions.ContainsKey("hang") && Pet.Motions.ContainsKey("pull_up")));
    float WallCenter(Wall w) => w.X + (w.FaceRight ? -GripX : GripX);
    bool OnSurface(float x) => Support?.Fits(x) ?? (x >= Desk.Left + User.Size * .5f && x <= Desk.Right - User.Size * .5f);
    void Grab(Wall w)
    {
        climbing = w; Support = null; wallHint = null; Air = false; vx = vy = 0; Right = w.FaceRight;
        X = WallCenter(w); Y = Math.Clamp(Y, w.Top + GripY, w.Bottom);
        highest = w.ScreenEdge ? Math.Max(w.Top + User.Size * 1.2f, Y - User.Size * 2.5f) : w.Top + GripY;
        origin = new(X, Y); SetRoute(Route.Grip, "wall_grab", .32);
    }
    bool Climb(WindowFace? target = null)
    {
        if (!CanClimb) return false;
        var options = Map.Walls.Where(w => (target == null || w.Exit?.Same(target.Value) == true) &&
            (!resumePursuit || w.Exit is { } top && Math.Abs(top.Nearest(WallCenter(w)) - displayPointer.X) >= ChaseGap) &&
            (Y <= w.Bottom + 4 || Pet.Exploration.CanJump) &&
            Allowed(w) && OnSurface(Math.Clamp(WallCenter(w), Desk.Left + User.Size * .5f, Desk.Right - User.Size * .5f))
            && Y <= w.Bottom + MaxRise && Y > w.Top + User.Size * 1.1f && (Support == null || w.Exit?.Face.Id != Support.Value.Face.Id))
            .OrderBy(w => Math.Abs(WallCenter(w) - X) + (w.ScreenEdge ? 0 : User.Size * .15f)).ToArray();
        if (options.Length == 0) return false;
        var wall = options[0];
        climbing = wall; goal = WallCenter(wall); Right = goal > X;
        SetRoute(Route.Approach, "run"); return true;
    }

    float DistanceTo(Ledge l) => Math.Abs(l.Nearest(X) - X);
    float MaxRise => 1.6f * User.Size;
    float Reach => 3 * User.Size;
    bool Reachable(Ledge edge, float fromY, float fromX) =>
        fromY - edge.Y <= MaxRise && edge.Y - fromY <= User.Size * 3 && Math.Abs(edge.Nearest(fromX) - fromX) <= Reach;
    float ApproachX(Ledge edge) => Support?.Nearest(edge.Nearest(X)) ?? edge.Nearest(X);
    bool PlanJump(WindowFace? window = null)
    {
        if (!CanStand || !Pet.Exploration.CanJump) return false;
        var ordered = Map.Ledges.Where(s => Support?.Face.Id != s.Face.Id)
            .OrderBy(s => DistanceTo(s) + Math.Abs((Desk.Bottom - s.Y) / (double)Desk.Height - Pet.Exploration.PreferredHeight) * User.Size
                + (s.Face.Id == previousWindow ? User.Size : 0)).ToArray();
        foreach (var target in ordered)
        {
            if (window is { } face && !target.Same(face)) continue;
            if (resumePursuit && !ClearLanding(target)) continue;
            if (Reachable(target, Y, ApproachX(target)))
            {
                StartJump(target); return true;
            }
            foreach (var middle in ordered)
            {
                if (middle.Face.Id == target.Face.Id || middle.Y <= target.Y || middle.Y >= Y) continue;
                if (Reachable(middle, Y, ApproachX(middle)) && Reachable(target, middle.Y, middle.Nearest(target.Nearest(X))))
                {
                    second = target; StartJump(middle); return true;
                }
            }
        }
        return false;
    }
    void StartJump(Ledge target)
    {
        destination = target;
        goal = ApproachX(target);
        if (DistanceTo(target) > Reach * .78f && Math.Abs(goal - X) > 2)
        {
            goal += Math.Sign(X - goal) * Math.Min(Reach * .45f, Math.Abs(goal - X));
            if (Support is { } s) goal = s.Nearest(goal);
            Right = goal > X; SetRoute(Route.Approach, "run");
        }
        else LoadJump(target);
    }
    void LoadJump(Ledge edge)
    {
        destination = edge;
        goal = edge.Nearest(X + (Right ? 1 : -1) * User.Size * .8f);
        if (Math.Abs(goal - X) > Reach) goal = edge.Nearest(X);
        if (resumePursuit && second == null && Math.Abs(goal - displayPointer.X) < ChaseGap)
        {
            float x = displayPointer.X;
            float side = X < x ? -1 : 1;
            float landing = x + side * ChaseGap;
            if (!edge.Fits(landing) || Math.Abs(landing - X) > Reach) landing = x - side * ChaseGap;
            if (!edge.Fits(landing) || Math.Abs(landing - X) > Reach)
            {
                StandStill();
                StartPursuit(displayPointer);
                return;
            }
            goal = landing;
        }
        if (Math.Abs(goal - X) > 1) Right = goal > X;
        SetRoute(Route.Load, "jump", .20);
    }
    void BeginLeap(Ledge target)
    {
        if (!Reachable(target, Y, X)) { StandStill(); return; }
        origin = new(X, Y); Support = null;
        float distance = Dist(origin, new(goal, target.Y));
        float duration = Math.Clamp(.43f + distance / (User.Size * 8), .45f, .85f);
        SetRoute(Route.Leap, "jump", duration);
    }
    void BeginFall(bool floorOnly = false)
    {
        Support = null; StandStill(); skipShelves = floorOnly;
        vx = 0; vy = 30; Drop();
    }
    void FinishTrip(Ledge ledge)
    {
        Bind(ledge, X);
        var more = second; second = null; destination = null; climbing = null;
        if (more is { } step && Refresh(step, X) is { } next && Reachable(next, Y, ApproachX(next)))
        {
            StartJump(next); return;
        }
        bool auto = !manual;
        if (ResumePursuit()) return;
        StandStill(); Once("land");
        if (DesktopGame) return;
        placedUntil = Now + (auto ? 8 : 60);
        if (auto && CanSit && Pet.Exploration.Behaviors.GetValueOrDefault("sitOnEdge", 40) > 0) sittingAfter = true;
    }
    void Sit(bool byHand, bool look = false)
    {
        manual = byHand;
        if (look || !CanSit) SetRoute(Route.Look, Pet.Motions.ContainsKey("ledge_look") ? "ledge_look" : "watch",
            byHand ? double.PositiveInfinity : 3);
        else SetRoute(Route.Sit, "sit_down");
    }
    public void Command(string key)
    {
        if (key == "down")
        {
            bool elevated = Support != null || OnWall || Y < Desk.Bottom;
            if (User.Locked) { Notify(T("warn.lock")); return; }
            Detach();
            if (elevated) BeginFall(true); else Once("wave");
            return;
        }
        if (key == "rise") { if (Sitting) SetRoute(Route.Rise, "stand_up"); else StandStill(); placedUntil = Now + 60; return; }
        if (User.Locked || User.ExploreMode == 0) { Notify(T("warn.explore")); return; }
        if (Busy || Task != null || Sleeping || Air || Held || OnWall || TravelLocked) { Notify(T("warn.busy")); return; }
        StandStill(); manual = true; placedUntil = Now + 60;
        if (key == "sit" || key == "look") { Sit(true, key == "look"); return; }
        if (key == "climb" ? Climb() : PlanJump()) return;
        StandStill(); Notify(key == "climb" ? T("warn.wall") : T("warn.ledge"));
    }
    bool TripAvailable()
    {
        while (trips.TryPeek(out double stamp) && stamp <= Now - 600) trips.Dequeue();
        return trips.Count == 0 || Now >= nextTrip && trips.Count < (User.ExploreMode == 3 ? 4 : 2);
    }
    void RecordTrip()
    {
        trips.Enqueue(Now);
        nextTrip = Now + (User.ExploreMode == 3 ? rng.Next(75, 161) : rng.Next(180, 361));
    }
    void Autonomous(Point p)
    {
        if (!ReadyToRoam || Care.Tired || Now < nextTrip || Dist(p, new(X, Y)) < User.Size * 1.3f) return;
        var opts = Pet.Exploration;
        if (!TripAvailable()) { nextTrip = Now + 25; return; }
        nextTrip = Now + 25;
        if (rng.NextDouble() > opts.Activity + (Care.Feeling == "happy" ? .2 : 0)) return;
        List<(string key, double rank)> choices = [];
        void Option(string id, int weight, bool ok)
        {
            int v = opts.Behaviors.GetValueOrDefault(id, weight);
            if (ok && v > 0) choices.Add((id, Math.Pow(rng.NextDouble(), (memory.Contains(id) ? 3 : 1) / (double)v)));
        }
        Option("jumpWindow", 30, Map.Ledges.Count > 0 && CanStand);
        Option("climbWall", 20, CanClimb && Map.Walls.Count > 0);
        Option("sitOnEdge", 40, Support != null && CanSit);
        Option("lookDown", 10, Support != null);
        var ranked = choices.OrderByDescending(c => c.rank).ToArray();
        // Keep the pack's action weights, but try routes to the user's window first.
        if (Map.Foreground is { } active && Now - foregroundSince >= 2 && CanStand)
        {
            foreach (var choice in ranked)
            {
                if (!TryTrip(choice.key, active)) continue;
                visiting = foreground;
                return;
            }
        }
        foreach (var choice in ranked)
            if (TryTrip(choice.key, null)) return;

        bool TryTrip(string key, WindowFace? window)
        {
            manual = false;
            switch (key)
            {
                case "jumpWindow": if (!PlanJump(window)) return false; break;
                case "climbWall": if (!Climb(window)) return false; break;
                default:
                    if (window is { } face && Support?.Same(face) != true) return false;
                    Right = p.X > X;
                    Sit(false, key == "lookDown");
                    break;
            }
            memory.Enqueue(key); if (memory.Count > 3) memory.Dequeue();
            RecordTrip();
            return true;
        }
    }
}
