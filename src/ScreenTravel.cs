namespace DesktopPet;

// Physical bounds determine which displays touch. Work areas determine where a pet
// can stand. A taskbar can leave space between two otherwise adjacent work areas.
internal readonly record struct DisplayArea(Rectangle Bounds, Rectangle Work)
{
    public static DisplayArea[] Current() => Screen.AllScreens.Select(s => new DisplayArea(s.Bounds, s.WorkingArea)).ToArray();

    public bool Beside(DisplayArea other) => Bounds.Right == other.Bounds.Left || Bounds.Left == other.Bounds.Right;
    public bool Fits(int size) => Work.Width >= size && Work.Height >= size * 1.06f;

    bool Connected(DisplayArea other, int size, bool climb)
    {
        var a = Work;
        var b = other.Work;
        if (Beside(other))
            return Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) >= size * 1.06f &&
                (climb || a.Bottom - b.Bottom <= size * .25f);
        return (Bounds.Bottom == other.Bounds.Top || climb && Bounds.Top == other.Bounds.Bottom) &&
            Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) >= size;
    }

    public static List<DisplayArea> Path(DisplayArea[] layout, DisplayArea start, DisplayArea end, int size, bool climb)
    {
        // Prefer a sequence of shared edges over a shortcut through an empty
        // corner of the virtual desktop. Each display is visited at most once.
        var previous = new Dictionary<DisplayArea, DisplayArea> { [start] = start };
        Queue<DisplayArea> pending = new();
        pending.Enqueue(start);
        while (pending.TryDequeue(out var here))
        {
            if (here == end)
            {
                List<DisplayArea> path = [];
                for (var d = end; d != start; d = previous[d]) path.Add(d);
                path.Reverse();
                return path;
            }
            foreach (var next in layout)
                if (next.Fits(size) && here.Connected(next, size, climb) && previous.TryAdd(next, here)) pending.Enqueue(next);
        }
        return [];
    }
}

internal sealed partial class Scene
{
    readonly record struct Leg(PointF End, Rectangle Work, string Motion);
    readonly Queue<Leg> steps = new();
    DisplayArea[] displays = [];
    Rectangle pointerDesk, travelDesk;
    double pointerSince, nextCross, lastPointerMove;
    Point displayPointer;
    bool followingWindow, pointerParked, continuingChase;
    public bool Crossing => route == Route.Cross;

    public void SetDisplays(DisplayArea[] layout)
    {
        if (displays.AsSpan().SequenceEqual(layout)) return;
        displays = layout;
        pointerDesk = Rectangle.Empty;
        if (!Crossing) return;
        if (DesktopGame) Cancel(); else StopAutonomy();
        if (layout.Length == 0 || layout.Any(d => d.Work == Desk)) return;
        // An unplug can remove the surface under an unfinished crossing.
        Desk = layout.MinBy(d => Dist(new(X, Y), new(Math.Clamp(X, d.Work.Left, d.Work.Right),
            Math.Clamp(Y, d.Work.Top, d.Work.Bottom)))).Work;
        Air = false; Y = Desk.Bottom; Clamp(); StandStill();
    }

    void ObserveDisplay(Point p)
    {
        var work = Rectangle.Empty;
        foreach (var display in displays)
            if (display.Work.Contains(p)) { work = display.Work; break; }
        if (pointerDesk != work)
        {
            pointerDesk = work;
            pointerSince = Now;
        }
        if (displayPointer != p)
        {
            displayPointer = p;
            lastPointerMove = Now;
            pointerParked = false;
        }
    }

    bool StartScreenWalk(bool chasing = false)
    {
        if (displays.Length < 2 || !CanFollowPointer || !Pet.Motions.ContainsKey("run") ||
            !chasing && (!ReadyToRoam || Now < nextCross)) return false;
        var target = pointerDesk;
        bool window = false;
        if (target.IsEmpty || target == Desk || pointerParked || !chasing && Now - pointerSince < 1.5)
        {
            // Keyboard focus can move to another display while the pointer stays put.
            var opts = Pet.Exploration;
            bool canVisit = CanClimb && opts.Behaviors.GetValueOrDefault("climbWall", 20) > 0 ||
                opts.CanJump && opts.Behaviors.GetValueOrDefault("jumpWindow", 30) > 0;
            if (chasing || Care.Tired || !canVisit || !CanStand || Now < nextTrip || Now - lastPointerMove < 5 ||
                Now - foregroundSince < 2 || Map.Foreground != null || Map.ActiveWindow is not { } remote) return false;
            target = Rectangle.Empty;
            int width = User.Size + 24;
            foreach (var display in displays)
            {
                var work = display.Work;
                var b = remote.Bounds;
                if (work == Desk || b.Top - work.Top < User.Size * 1.08f + 5 || b.Top >= work.Bottom - 12) continue;
                int span = Math.Min(b.Right - remote.Buttons, work.Right) - Math.Max(b.Left, work.Left);
                if (span >= width) { target = work; width = span; }
            }
            if (target.IsEmpty) return false;
            window = true;
        }
        var start = Array.Find(displays, d => d.Work == Desk);
        var end = Array.Find(displays, d => d.Work == target);
        if (!start.Fits(User.Size) || !end.Fits(User.Size)) return false;
        if (Support != null) { BeginFall(true); resumePursuit = chasing; return true; }

        travelDesk = target;
        followingWindow = window;
        continuingChase = chasing;
        if (window) visiting = foreground;
        PlanScreenWalk(start, end);
        SetRoute(Route.Cross, "run");
        return true;
    }

    void PlanScreenWalk(DisplayArea start, DisplayArea end)
    {
        float half = User.Size * .5f;
        float x = X;
        void LegTo(float left, float bottom, Rectangle work, string motion)
        {
            steps.Enqueue(new(new(left, bottom), work, motion));
            x = left;
        }
        var path = DisplayArea.Path(displays, start, end, User.Size, CanClimb);
        if (path.Count == 0)
        {
            // Detached islands, corner-only contact or too little clearance.
            // Exit and reappear at safe edges instead of walking through a void.
            var target = end.Work;
            float entry = Math.Clamp(x, target.Left + half, target.Right - half);
            float at = Math.Clamp(entry, Desk.Left + half, Desk.Right - half);
            LegTo(at, Desk.Bottom, Desk, "run");
            LegTo(entry, target.Bottom, target, "land");
        }
        foreach (var next in path)
        {
            var a = start.Work;
            var b = next.Work;
            if (start.Beside(next))
            {
                bool right = b.Left >= a.Right;
                float exit = right ? a.Right - half : a.Left + half;
                float entry = right ? b.Left + half : b.Right - half;
                LegTo(exit, a.Bottom, a, "run");
                bool level = Math.Abs(a.Bottom - b.Bottom) <= User.Size * .25f;
                if (!level && a.Bottom > b.Bottom) LegTo(exit, b.Bottom, a, "climb");
                LegTo(entry, level ? b.Bottom : Math.Min(a.Bottom, b.Bottom), b, "run");
                if (!level && b.Bottom > a.Bottom) LegTo(entry, b.Bottom, b, "fall");
            }
            else
            {
                float left = Math.Max(a.Left, b.Left) + half, right = Math.Min(a.Right, b.Right) - half;
                float lane = Math.Clamp(x, left, right);
                if (b.Bottom < a.Bottom) lane = x - left < right - x ? left : right;
                LegTo(lane, a.Bottom, a, "run");
                LegTo(lane, b.Bottom, b, b.Bottom < a.Bottom ? "climb" : "fall");
            }
            start = next;
        }
    }

    void WalkScreens(Point p, float dt, bool menu)
    {
        bool changedTarget = !followingWindow && !pointerDesk.IsEmpty && pointerDesk != travelDesk && Now - pointerSince > .5;
        if (!DesktopGame && continuingChase && changedTarget && CanFollowPointer && !menu)
        {
            StandStill();
            if (Y < Desk.Bottom) { BeginFall(true); resumePursuit = true; }
            else StartPursuit(p);
            return;
        }
        if (!DesktopGame && (!ReadyToRoam || menu || changedTarget))
        {
            StopAutonomy();
            return;
        }
        var leg = steps.Peek();
        float dx = leg.End.X - X, dy = leg.End.Y - Y;
        // A cursor resting just across the seam can be closer than the landing
        // point. Stay on this side when crossing would cover it.
        if (!DesktopGame && !followingWindow && Desk != travelDesk && leg.Work == travelDesk &&
            leg.Motion == "run" && travelDesk.Contains(p) && Math.Abs(p.X - X) <= ChaseGap &&
            Math.Abs(p.Y - Y + User.Size * .55f) < User.Size * .8f)
        {
            nextCross = Now + (User.ExploreMode == 3 ? 6 : 12);
            StopAutonomy();
            return;
        }
        if (dx != 0) Right = dx > 0;
        if (leg.Motion == "land") Burst(new(X, Y - 6), "puff", 4);
        else
        {
            if (Action != leg.Motion)
            {
                if (leg.Motion == "climb") Right = Desk.Right - X < X - Desk.Left;
                Loop(leg.Motion);
            }
            float distance = MathF.Sqrt(dx * dx + dy * dy);
            float stride = Math.Max(1, Unit) * dt * (leg.Motion == "fall" ? 460 : Pace * (leg.Motion == "climb" ? 280 : 460));
            if (distance > stride)
            {
                X += dx * stride / distance;
                Y += dy * stride / distance;
                if (leg.Work.Contains((int)Math.Floor(X), (int)Math.Ceiling(Y) - 1)) Desk = leg.Work;
                return;
            }
        }
        X = leg.End.X; Y = leg.End.Y; Desk = leg.Work;
        steps.Dequeue();
        if (steps.Count != 0) return;
        StandStill();
        if (DesktopGame) { Loop("watch"); return; }
        nextCross = Now + (User.ExploreMode == 3 ? 6 : 12);
        if (followingWindow)
        {
            pointerParked = true;
            decision = Now + 2.2;
        }
        else if (Desk.Contains(p) && (continuingChase || PointerDistance(p) > User.Size * 1.4f))
        {
            StartPursuit(p);
        }
    }
}
