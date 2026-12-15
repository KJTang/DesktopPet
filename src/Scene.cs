using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace DesktopPet;

internal sealed partial class Scene
{
    public readonly Profile User;
    public readonly Pet Pet;
    public Rectangle Desk;
    public float X, Y;
    public float K => User.Size / 192f;
    public float Unit => User.Size / 128f;
    public bool Right, Air, Dragging, Held, Picking;
    public bool Sleeping => resting;
    public bool ManualSleep { get; private set; }
    bool resting;
    double strokeStart, strokeMove, stayAwake;
    PointF strokeHeading;
    bool reversed;
    public double Now { get; private set; }
    double since, until, decision, nextHeart, nextTail, nextLook, walkUntil;
    public string Action { get; private set; } = "idle";
    public Item? Task => User.Active && User.TaskIndex < Pet.Activities.Count ? Pet.Activities[User.TaskIndex] : null;
    public string Tag => Pet.Title(User.Stage);
    public string Effect => Now < effectUntil ? effect : "";
    double effectUntil;
    string effect = "";
    public Pose Current => MakePose();
    public bool Busy => Food != null || Game != null;
    public bool Moving => Air || Dragging || Held || Picking || InTransit || Action == "run" || Busy || Now < nextHeart;
    float vx, vy, stroke;
    Point last, press;
    PointF grab;
    double mouseTime;
    readonly Random rng = new();
    public Scene(Profile profile, Pet pet, Rectangle desktop)
    {
        User = profile; Pet = pet; Desk = desktop;
        if (profile.Active && Task == null) profile.Stop(DateTimeOffset.UtcNow);
        X = profile.X ?? (desktop.Right - 175); Y = profile.Locked ? profile.Y ?? desktop.Bottom : desktop.Bottom;
        Care.Change(0, 0, 0);
        Clamp(); decision = 8; nextTrip = rng.Next(30, 61);
    }
    public void Clamp()
    {
        float half = Math.Min(Desk.Width / 2f, User.Size * .50f);
        X = Math.Clamp(X, Desk.Left + half, Desk.Right - half);
        Y = Math.Clamp(Y, Math.Min(Desk.Bottom, Desk.Top + User.Size * 1.06f), Desk.Bottom);
    }
    public void ResumeClock()
    {
        if (User.Paused == Busy) return;
        var now = DateTimeOffset.UtcNow; User.Advance(now); User.Paused = Busy && User.Active; User.Save();
    }
    public void Activity(int index)
    {
        StandStill();
        Cancel(); var now = DateTimeOffset.UtcNow;
        if (index < 0) { User.Stop(now); Say(T("say.rest")); }
        else
        {
            var a = Pet.Activities[index]; User.Start(index, a.Minutes * 60, now);
            Say(Pet.LabelOf(a));
        }
        User.Save(); Loop(Task?.Animation ?? "idle");
    }
    public void Save()
    {
        User.X = (int)X; User.Y = (int)Y; User.Advance(DateTimeOffset.UtcNow); User.Save();
    }
    public void Loop(string key)
    {
        if (key is not ("nap" or "sleep")) resting = ManualSleep = false;
        Action = key; since = Now; until = 0; preview = autoPose = false; cueEnd = 0;
    }
    public void Once(string key)
    {
        Loop(key); until = Now + Pet.Duration(key); decision = Now + rng.Next(7, 16);
    }
    bool preview, autoPose;
    public void Preview(string id)
    {
        StandStill(); Cancel(); Once(id); preview = true;
    }
    public void Sleep(bool manual)
    {
        StandStill();
        if (Busy) Cancel();
        if (Task != null) Activity(-1);
        ManualSleep = manual;
        resting = true;
        Once("nap");
    }
    public void Wake()
    {
        stayAwake = Now + 60;
        Once("wake");
        if (!User.Focus) Burst(Current.Mouth, "note", 3);
    }
    public void Cancel()
    {
        bool roaming = DesktopGame;
        if (roaming) { StandStill(); if (Support == null) Clamp(); }
        PlayArea = Rectangle.Empty;
        Game = null; Food = null; Picking = false; parts.Clear(); textEnd = 0; stroke = 0;
        ResumeClock(); Loop(Task?.Animation ?? "idle"); decision = Now + 8;
        if (roaming && !User.Locked && Support == null && Y < Desk.Bottom) BeginFall();
    }
    public void FaceRoom() { Right = Desk.Right - X > X - Desk.Left; }
    public void Click(bool twice = false)
    {
        idleAfter = Now + 8;
        if (Sleeping) { Wake(); return; }
        if (Busy) return;
        Once(twice ? Pet.Signature : Pet.Greeting);
        Burst(Current.At(85, 35), twice ? "spark" : Pet.TouchEffect, twice ? 6 : 2);
    }
    public void Press(Point p)
    {
        if (Busy) { ToyDown(p); return; }
        if (Exploring) StandStill();
        edgeSince = Now; lastWall = float.NaN;
        stroke = 0;
        Held = true; press = last = p; grab = new(p.X - X, p.Y - Y); vx = vy = 0; mouseTime = Now; Air = false;
        if (Action == "run") Loop("idle");
    }
    public void Pull(Point p)
    {
        if (!Held || User.Locked) return;
        if (!Dragging && Dist(press, p) < 5) return;
        if (!Dragging) { Detach(); Dragging = true; Loop("drag"); }
        if (p != last)
        {
            float dt = (float)Math.Clamp(Now - mouseTime, .016, .12);
            vx = (p.X - last.X) / dt; vy = (p.Y - last.Y) / dt;
            mouseTime = Now; last = p;
        }
        X = p.X - grab.X; Y = p.Y - grab.Y; Clamp();
        FindSnap(p);
    }
    public void Release(Point p, bool twice)
    {
        if (Picking) { ToyUp(p); return; }
        if (!Held) return;
        Held = false;
        if (!Dragging)
        {
            if (Y < Desk.Bottom && Support == null && !User.Locked) Drop();
            else Click(twice);
        }
        else
        {
            if (Now - mouseTime > .10) vx = vy = 0;
            Dragging = false; vx = Math.Clamp(vx, -1600, 1600); vy = Math.Clamp(vy, -1150, 1300);
            if (!Place()) Drop();
        }
    }
    public void Drop()
    {
        if (User.Locked) return;
        Air = true; Loop("fall");
    }
    static float Dist(PointF a, PointF b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    void Physics(float dt)
    {
        if (Air)
        {
            float oldY = Y;
            vy += 2100 * dt; float nx = X + vx * dt, ny = Y + vy * dt;
            X = nx; Y = ny; Clamp();
            if (nx != X) vx *= -.42f;
            if (Y > ny) vy = Math.Abs(vy) * .3f;
            if (TryLand(oldY, Y) || Y >= Desk.Bottom) Land();
        }
        else if (Action == "run" && !Busy && !User.Locked && !User.Focus && !Held)
        {
            float old = X; X += (Right ? 1 : -1) * dt * 105 * Unit * Pace; Clamp();
            if (Support is { } ledge) { X = ledge.Nearest(X); localX = X - ledge.Face.Bounds.Left; }
            if (old == X || Now >= walkUntil) { Loop("idle"); decision = Now + 6; }
        }
    }
    void Idle(Point p, bool menu)
    {
        if (Sleeping) { if (!ManualSleep && Care.Energy >= 75) Wake(); return; }
        if (until > 0 || menu) return;
        if (Task != null) { if (Action != Task.Animation) Loop(Task.Animation); return; }
        if (Care.Energy <= 20 && Now >= stayAwake) { Sleep(false); return; }
        if (Action == "run")
        {
            if (User.Locked || User.Focus || Now >= walkUntil) Loop("idle");
            else if (autoPose && !StartScreenWalk()) RespondToPointer(p);
            return;
        }
        if (Action == "watch" && Now >= walkUntil) Loop("idle");
        if (User.Focus || ExternalPress || PointerDisabled || Now < quietUntil) return;
        // Give the reader time without letting an unattended pointer pin the pet.
        if (hovered != Status.None && Now - lastPointerMove < 8) return;
        if (User.AutonomousActivities && Now > nextLook && Math.Abs(p.X - X) > User.Size * .6 && Math.Abs(p.X - X) < User.Size * 2 && Math.Abs(p.Y - Y) < 1.5 * User.Size)
        {
            Right = p.X > X; nextLook = Now + 1;
        }
        if (Now >= decision && ShowNeed()) return;
        if (!User.AutonomousActivities || Pet.IdleActions.Length == 0 || Now < idleAfter) return;
        if (StartScreenWalk()) return;
        if (Now >= decision) Autonomous(p);
        if (Exploring || RespondToPointer(p)) return;
        if (Now >= strollAt && Stroll(p)) return;
        if (Now < decision) return;
        decision = Now + rng.Next(8, 16);
        string action = Pet.IdleActions[rng.Next(Pet.IdleActions.Length)];
        if (action is "nap" or "sleep") action = "stretch";
        if ((Care.Tired || Care.Feeling == "sad") && action != "run")
            action = rng.Next(3) == 0 ? "stretch" : "watch";
        else if (Care.Feeling == "happy" && rng.Next(4) == 0)
            action = Care.Mood >= 90 ? Pet.Signature : "play";
        else if (Care.Mood < 50 && action is "jump" or "wave" or "play") action = "curious";
        if (action == "run") { Stroll(p); return; }
        else if (action == "watch") { Loop(action); walkUntil = Now + 3; }
        else Once(action);
        autoPose = true;
    }
    void Stroke(Point p, Pose pose)
    {
        if (Dist(p, pose.At(Pet.Head[0], Pet.Head[1])) >= 50 * K + ExtraReach * .6f || Now < nextHeart)
        {
            stroke = 0;
            return;
        }
        if (stroke == 0 || Now - strokeMove > .35)
        {
            stroke = .01f;
            strokeStart = strokeMove = Now;
            reversed = false;
            strokeHeading = default;
            return;
        }
        float dx = p.X - last.X, dy = p.Y - last.Y;
        if (dx == 0 && dy == 0) return;
        idleAfter = Now + 8;
        if (strokeHeading == default) strokeHeading = new(dx, dy);
        else if (dx * strokeHeading.X + dy * strokeHeading.Y < 0) reversed = true;
        strokeMove = Now;
        stroke += Math.Min(20, Dist(p, last));
        if (reversed && stroke > 50 * Unit && Now - strokeStart >= .95)
        {
            ApplyCare(CareKind.Touch);
            Once(Pet.StrokeMotion);
            Burst(pose.At(78, 30), Pet.TouchEffect, 4);
            nextHeart = Now + 1;
            stroke = 0;
        }
    }

    public void Step(double now, float dt, Point p, bool menu = false, bool resumed = false)
    {
        resumed |= now - Now > 2;
        double elapsed = resumed ? 0 : Math.Max(0, now - Now);
        Now = now;
        if (ExternalPress) quietUntil = Now + 2;
        Care.Elapse(elapsed, Sleeping && !preview, Task != null && !Busy);
        if (User.Advance(DateTimeOffset.UtcNow))
        {
            User.Save(); if (!User.Focus) { Once("wave"); Burst(new(X, Y - User.Size), "spark", 6); } else Loop("idle");
        }
        if (until > 0 && now >= until)
        {
            if (Action == "nap" && Sleeping) Loop("sleep");
            else Loop(Task != null && !Busy ? Task.Animation : "idle");
        }
        if (Dragging || Held) Pull(p);
        parts.RemoveAll(f => now > f.Start + f.Life);
        if (!Held) Follow();
        UpdateStatusHover(p, menu);
        ObserveActivity(p, menu, resumed);
        if (DesktopGame) { UpdateToy(p, dt); return; }
        if (!Held && !Busy && !preview && Travel(dt, p, menu)) return;
        if (!Held && !menu && !preview) Physics(dt);
        if (Air || Held || preview) return;
        if (Busy) { UpdateToy(p, dt); return; }
        if (!menu && !Sleeping && !User.Focus && !ExternalPress && !PointerDisabled && hovered == Status.None)
        {
            Pose pose = Current;
            Stroke(p, pose);
            if (Dist(p, pose.Tail) < 35 * K + ExtraReach * .6f && Dist(last, p) > 1 && now >= nextTail) { Burst(pose.Tail, Pet.TailEffect, 6); nextTail = now + 1.7; }
        }
        else stroke = 0;
        last = p; Idle(p, menu);
    }

    record Particle(PointF Point, string Icon, double Start, double Life, float Dx, float Dy);
    readonly List<Particle> parts = [];
    string text = ""; double textEnd;
    public void Say(string msg, double seconds = 2.4) { text = msg; textEnd = Now + seconds; }
    void Burst(PointF point, string id, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = (float)((rng.NextDouble() - .5) * 2.9);
            parts.Add(new(point, id, Now, .48 + rng.NextDouble() * .42, MathF.Sin(a) * rng.Next(27, 74), -MathF.Cos(a) * rng.Next(45, 91)));
        }
    }
    public Rectangle Area()
    {
        int extent = (int)Math.Max(156, 185 * Unit);
        int x = (int)X, y = (int)Y;
        var area = new Rectangle(x - extent, y - 2 * extent, 2 * extent, 2 * extent + extent / 3);
        if (!PlayArea.IsEmpty && Game?.Template != "pointer_enter") area = Rectangle.Union(area, PlayArea);
        foreach (var badge in StatusBadges())
        {
            area = Rectangle.Union(area, badge.Bounds);
            var tip = StatusTip(badge);
            if (!tip.IsEmpty) area = Rectangle.Union(area, tip);
        }
        if (route == Route.Load && destination is { } d)
            area = Rectangle.Union(area, new Rectangle((int)goal - User.Size, d.Y - 12, User.Size * 2, 24));
        return area;
    }
    public void Draw(Graphics g, Rectangle area)
    {
        g.TranslateTransform(-area.X, -area.Y);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        if (Busy && !PlayArea.IsEmpty && Game?.Template != "pointer_enter") DrawField(g);
        DrawLanding(g); DrawHint(g);
        Pose pose = Current;
        if (!Air && !Dragging && !OnWall && !TravelLocked)
        {
            using var shade = new SolidBrush(Color.FromArgb(72, 30, 20, 32));
            g.FillEllipse(shade, X - 39 * Unit, Y - 4 * Unit, 78 * Unit, 7 * Unit);
        }
        pose.Draw(g, Pet, Action, Now - since);
        DrawNeed(g);
        float side = Right ? 1 : -1;
        if (Task is { } task && !Busy && !Dragging && !Air)
        {
            float propX = X + side * 64 * Unit;
            if (propX < Desk.Left + 32 * Unit || propX > Desk.Right - 32 * Unit) propX = X - side * 55 * Unit;
            Pet.DrawItem(g, task.Icon, propX, Y - 26 * Unit, 56 * Unit, Now);
            if (!User.Focus) Props.Draw(g, task.Animation == "study" ? "note" : "spark", propX, Y - (61 + 5 * (float)Math.Sin(Now * 3)) * Unit, 18 * Unit, Now);
        }
        if (Sleeping) Props.Draw(g, "zzz", X + side * 28 * Unit, Y - 113 * Unit, 36 * Unit, Now);
        if (Action == "chill" && Now - since > .35) Props.Draw(g, "snow", pose.Mouth.X + side * 25 * Unit, pose.Mouth.Y, 27 * Unit, Now);
        if (!Busy && Effect != "" && Now < effectUntil && Task == null && !Sleeping)
            Props.Draw(g, Effect == "frost" ? "snow" : "spark", X - side * 49 * Unit, Y - 108 * Unit, 19 * Unit, Now);
        if (Busy) DrawToy(g);
        foreach (var f in parts)
        {
            float p = (float)((Now - f.Start) / f.Life);
            Pet.DrawItem(g, f.Icon, f.Point.X + f.Dx * p * Unit, f.Point.Y + (f.Dy * p + 12 * p * p) * Unit, Math.Max(4, (1 - p * .75f) * (f.Icon == "dot" ? 11 : 22) * Unit), Now - f.Start);
        }
        var badges = StatusBadges();
        if (textEnd > Now && hovered == Status.None)
        {
            float size = Math.Clamp(13 * Unit, 12, 18);
            using Font font = new(Locale.FontName, size, FontStyle.Regular, GraphicsUnit.Pixel);
            int w = (int)Math.Min(Math.Min(area.Width - 10, Desk.Width - 10), g.MeasureString(text, font).Width + 28);
            float xx = Math.Clamp(X - w * .5f, Desk.Left + 4, Desk.Right - w - 4);
            float top = Y - Unit * 132 - size - 20;
            if (badges.Length > 0) top = Math.Min(top, badges[0].Bounds.Top - size - 22);
            var rect = new RectangleF(xx, Math.Max(Desk.Top + 3, top), w, size + 16);
            Ui.Box(g, rect, Color.FromArgb(243, 36, 34, 44), 11);
            Ui.Label(g, text, font, Color.White, rect, true);
        }
        DrawStatusBadges(g, badges);
    }
}
