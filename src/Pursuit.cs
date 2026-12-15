namespace DesktopPet;

internal sealed partial class Scene
{
    PointF velocity;
    Rectangle landingDesk;
    bool bounced, chaseArmed;
    Point chaseStart;
    double catchTime, planAt, nextHint;
    float GameSpeed => Math.Max(380, 530 * Unit) * Pace;

    void PrepareThrow(bool returning = false)
    {
        FaceRoom();
        to = Offset(154, 76);
        PlayArea = TargetBox(to, GrabRadius + 9 * Unit);
        if (returning)
        {
            // Keep the short handoff protected, not the whole flight.
            PlayArea = Rectangle.Union(PlayArea, TargetBox(Toy, 40 * Unit));
            Change(Phase.Return);
        }
        else { Toy = to; Change(Phase.Aim); Loop("watch"); }
    }

    void TrackThrow(Point p)
    {
        Toy = p;
        if (p == last) return;
        float dt = (float)Math.Clamp(Now - mouseTime, .016, .12);
        velocity = new((p.X - last.X) / dt, (p.Y - last.Y) / dt);
        last = p; mouseTime = Now;
    }

    void Throw(Point p)
    {
        TrackThrow(p);
        if (Dist(p, press) < 5) velocity = new(Sign * 640, -480);
        else if (Now - mouseTime > .1) velocity = default;
        else
        {
            float factor = Math.Min(.55f, 1250 / Math.Max(1, Dist(velocity, default)));
            velocity = new(velocity.X * factor, velocity.Y * factor);
        }
        bounced = false;
        landingDesk = WorkAt(p);
        float radius = 18 * Unit;
        Toy = new(Math.Clamp(Toy.X, landingDesk.Left + radius, landingDesk.Right - radius),
            Math.Clamp(Toy.Y, landingDesk.Top + radius, landingDesk.Bottom - radius));
        PlayArea = Rectangle.Empty;
        Change(Phase.Flight);
        Interacted();
    }

    void UpdateFetch(float t, float dt)
    {
        if (phase == Phase.Return)
        {
            float q = Math.Clamp(t / .58f, 0, 1);
            Toy = Arc(from, to, q, 45 * Unit);
            if (q >= 1) PrepareThrow();
            return;
        }
        if (phase == Phase.Pickup)
        {
            float q = Math.Min(1, t / .32f);
            Toy = Arc(from, Current.Mouth, q, 8 * Unit);
            if (q >= 1) WinPoint();
            return;
        }
        if (phase == Phase.Flight)
        {
            float r = 18 * Unit;
            velocity.Y += 1900 * dt;
            float x = Toy.X + velocity.X * dt, y = Toy.Y + velocity.Y * dt;
            if ((velocity.X < 0 && x < landingDesk.Left + r) || (velocity.X > 0 && x > landingDesk.Right - r))
            {
                bool right = velocity.X > 0;
                var neighbor = WorkAt(new(right ? landingDesk.Right : landingDesk.Left - 1, y));
                if ((right ? neighbor.Left == landingDesk.Right : neighbor.Right == landingDesk.Left) &&
                    y > neighbor.Top + r && y < neighbor.Bottom - r)
                    landingDesk = neighbor;
                else
                {
                    x = Math.Clamp(x, landingDesk.Left + r, landingDesk.Right - r);
                    velocity.X *= -.45f;
                }
            }
            if (y < landingDesk.Top + r) { y = landingDesk.Top + r; velocity.Y = Math.Abs(velocity.Y) * .4f; }
            if (y >= landingDesk.Bottom - r)
            {
                y = landingDesk.Bottom - r;
                if (!bounced && velocity.Y > 260)
                {
                    bounced = true;
                    velocity = new(velocity.X * .52f, -Math.Min(410, velocity.Y * .32f));
                }
                else Change(Phase.Fetch);
            }
            Toy = new(x, y);
        }
        if (!Pursue(landingDesk, dt, false) || phase != Phase.Fetch || HeldInZone) return;
        Change(Phase.Pickup); Once("catch");
    }

    void StartChase()
    {
        if (Score == 0) chaseStart = previousPointer;
        chaseArmed = false;
        catchTime = 0; planAt = Now; nextHint = Now + 3;
        Change(Phase.Chase); Loop("watch");
    }

    void UpdateChase(Point cursor, float dt)
    {
        if (Dist(cursor, chaseStart) >= 25 * Unit) chaseArmed = true;
        var work = WorkAt(cursor);
        Toy = WorkAt(Toy) == work ? Arc(Toy, cursor, 1 - MathF.Exp(-18 * dt), 0) : cursor;
        if (!chaseArmed) return;
        bool near = Pursue(work, dt, true);
        bool reachable = Toy.Y >= Y - User.Size * 1.05f && Toy.Y <= Y + 6;
        if (near && !reachable && Now >= nextHint)
        {
            Notify(T("notice.lower"), 2, "light"); nextHint = Now + 6;
        }
        if (!near || !reachable || Dist(Toy, cursor) > 7 * Unit) catchTime = 0;
        else catchTime += dt;
        if (catchTime >= .3) WinPoint();
    }

    // These routes are part of an explicit game. No idle timer or autonomous
    // trip budget is consumed, and the toy keeps moving while the pet travels.
    bool Pursue(Rectangle target, float dt, bool climb)
    {
        if (Air) { Physics(dt); return false; }
        if (Crossing)
        {
            if (target != travelDesk)
            {
                StandStill();
                if (Y < Desk.Bottom) BeginFall(true);
            }
            else WalkScreens(Point.Round(Toy), dt, false);
            return false;
        }
        if (Exploring)
        {
            if (target != Desk || Toy.Y > Y + User.Size * .5f)
            {
                StandStill();
                if (Support == null && Y < Desk.Bottom) BeginFall(true);
            }
            else Travel(dt, Point.Round(Toy), false);
            return false;
        }
        if (target != Desk)
        {
            if (Support != null) { BeginFall(true); return false; }
            var start = Array.Find(displays, d => d.Work == Desk);
            var end = Array.Find(displays, d => d.Work == target);
            if (!start.Fits(User.Size) || !end.Fits(User.Size)) { Cancel(); return false; }
            travelDesk = target;
            PlanScreenWalk(start, end);
            SetRoute(Route.Cross, "run");
            return false;
        }
        if (Support is { } ledge && (!climb || Toy.Y > Y + 6 || Math.Abs(ledge.Nearest(Toy.X) - Toy.X) > User.Size * .55f))
        {
            BeginFall(true);
            return false;
        }
        if (climb && CanStand && Toy.Y < Y - User.Size * 1.05f && Now >= planAt)
        {
            planAt = Now + .3;
            foreach (var edge in Map.Ledges.Where(l => l.Y < Y && l.Y >= Toy.Y - 6 &&
                Math.Abs(l.Nearest(Toy.X) - Toy.X) <= User.Size * .55f).OrderBy(l => l.Y))
            {
                if (!Climb(edge.Face) && !PlanJump(edge.Face)) continue;
                manual = true;
                return false;
            }
        }
        float diff = Toy.X - X;
        if (Math.Abs(diff) > 1) Right = diff > 0;
        if (Math.Abs(diff) > User.Size * .55f)
        {
            X += Math.Clamp(diff, -GameSpeed * dt, GameSpeed * dt);
            Clamp();
            if (Support is { } floor) { X = floor.Nearest(X); localX = X - floor.Face.Bounds.Left; }
            if (Action != "run") Loop("run");
            return false;
        }
        if (Action == "run") Loop("watch");
        return true;
    }
}
