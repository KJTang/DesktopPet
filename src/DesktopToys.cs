namespace DesktopPet;

internal sealed partial class Scene
{
    Rectangle WorkAt(PointF p)
    {
        var best = Desk;
        float distance = float.MaxValue;
        foreach (var d in displays)
        {
            if (!d.Fits(User.Size)) continue;
            var r = d.Work;
            if (r.Contains(Point.Round(p))) return r;
            float gap = Dist(p, new(Math.Clamp(p.X, r.Left, r.Right), Math.Clamp(p.Y, r.Top, r.Bottom)));
            if (gap < distance) { best = r; distance = gap; }
        }
        return best;
    }

    // Only the outlined target is protected. An object following the cursor is
    // painted on a separate transparent layer and never intercepts a new press.
    Rectangle TargetBox(PointF p, float radius)
    {
        int r = (int)Math.Ceiling(radius);
        var box = new Rectangle((int)p.X - r, (int)p.Y - r, r * 2, r * 2);
        box.Intersect(WorkAt(p));
        if (Support is { } ledge && box.IntersectsWith(ledge.Face.Bounds) && p.Y <= ledge.Y)
            box.Height = Math.Max(0, ledge.Y - 5 - box.Top);
        if (box.Width < 8 || box.Height < 8) return Rectangle.Empty;
        return box;
    }

    PointF RingTarget()
    {
        Rectangle work = Desk;
        int start = Array.FindIndex(displays, d => d.Work == Desk);
        if (start >= 0)
        {
            var screen = displays[(start + Score) % displays.Length];
            if (screen.Fits(User.Size)) work = screen.Work;
        }
        float margin = RingRadius + 20 * Unit;
        float x = Score % 2 == 0 ? .26f : .74f;
        if (work == Desk && X < work.Left + work.Width / 2f) x = 1 - x;
        float y = .34f + Score % 3 * .14f;
        var target = new PointF(work.Left + work.Width * x, work.Top + work.Height * y);
        if (Map.Controls.Any(c => Rectangle.Inflate(c, (int)margin, (int)margin).Contains(Point.Round(target))))
            target.Y = work.Top + work.Height * .78f;
        return target;
    }

    bool RingPop => Game?.Template == "pointer_enter" && (phase is Phase.Send or Phase.Done) && Now - phaseTime < .48;
    public bool ShowFlyingToy => Busy && (RingPop || phase != Phase.Done &&
        (Game?.Template == "pointer_enter" ? !PlayArea.IsEmpty : phase != Phase.Send));

    public Rectangle FlyingToyBounds()
    {
        if (Game?.Template == "pointer_enter" && !PlayArea.IsEmpty) return Rectangle.Inflate(PlayArea, 3, 3);
        int r = (int)Math.Ceiling(48 * Unit);
        return new((int)Toy.X - r, (int)Toy.Y - r, r * 2, r * 2);
    }

    public void DrawFlyingToy(Graphics g, Rectangle bounds)
    {
        g.TranslateTransform(-bounds.X, -bounds.Y);
        if (Game?.Template == "pointer_enter" && !PlayArea.IsEmpty) DrawField(g);
        if (RingPop)
        {
            float t = (float)(Now - phaseTime) / .48f;
            for (int i = 0; i < 8; i++)
            {
                float angle = MathF.PI * i / 4 + t * .3f, radius = (20 + 23 * t) * Unit;
                Props.Draw(g, variant == "frost" ? "snow" : "spark", Toy.X + radius * MathF.Cos(angle),
                    Toy.Y + radius * MathF.Sin(angle), 19 * Unit * (1 - t), Now);
            }
            return;
        }
        if (phase is Phase.Send or Phase.Emit) return;
        if (phase == Phase.Flight)
        {
            float speed = Math.Max(1, Dist(velocity, default));
            for (int i = 1; i <= 3; ++i)
                Props.Draw(g, "spark", Toy.X - velocity.X * i * 12 * Unit / speed,
                    Toy.Y - velocity.Y * i * 12 * Unit / speed, (15 - 3 * i) * Unit, Now);
        }
        DrawItem(g);
    }

    internal bool NeedsGrill => Food is { Roast.Length: > 0 } && !roasted && phase == Phase.Offer;
    internal PointF Grill => Offset(112, 47);
    Rectangle GrillBounds => TargetBox(Grill, 40 * Unit);

    void OfferAtPointer(Point cursor, float dt)
    {
        Toy = cursor;
        if (NeedsGrill)
        {
            if (Dist(Toy, Grill) > 36 * Unit + ExtraReach * .4f) heat = 0;
            else heat += dt;
            if (heat >= 1.2)
            {
                roasted = true; heat = 0; PlayArea = Rectangle.Empty;
                Burst(Grill, "spark", 6); Notify(T("notice.toasted"), 2.8, Food!.Roast);
            }
            return;
        }
        if (Dist(Toy, Current.Mouth) > 25 * Unit + ExtraReach * .5f) heat = 0;
        else heat += dt;
        if (heat >= .18) { Change(Phase.Approach); popupEnd = 0; }
    }

    void DrawGrill(Graphics g)
    {
        var p = Grill;
        Props.Draw(g, "grill", p.X, p.Y + 10 * Unit, 58 * Unit, Now);
        var bar = new RectangleF(p.X - 30 * Unit, p.Y - 32 * Unit, 60 * Unit, 7 * Unit);
        Ui.Box(g, bar, Ui.C("302D40"), 3 * Unit);
        bar.Inflate(-Unit, -Unit);
        bar.Width *= (float)Math.Clamp(heat / 1.2, 0, 1);
        if (bar.Width > 0) Ui.Box(g, bar, Ui.C("FFBD52"), Math.Min(bar.Width / 2, 2 * Unit));
    }
}
