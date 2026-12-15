namespace DesktopPet;

internal sealed partial class Scene
{
    internal enum Status { None, Hungry, Sad, Tired }
    internal readonly record struct Badge(Status Kind, Rectangle Bounds)
    {
        public Point Center => new(Bounds.Left + Bounds.Width / 2, Bounds.Top + Bounds.Height / 2);
        public string Icon => Kind switch { Status.Hungry => "bowl", Status.Sad => "brokenheart", _ => "moon" };
        public Color Accent => Kind switch
        {
            Status.Hungry => Ui.C("FFC481"), Status.Sad => Ui.C("FF9DAC"), _ => Ui.C("91E3D6")
        };
    }

    Status hovered;
    double hoverSince;
    bool menuOpen;
    float BadgeScale => Math.Clamp(Math.Max(Unit, DpiScale), .9f, 1.65f);

    // Reuse the care flags, including their recovery thresholds. The row belongs
    // to the click-through artwork only. It never adds to the native input mask.
    internal Badge[] StatusBadges()
    {
        if (menuOpen || Busy || Held || Air || preview || (InTransit && route != Route.Look) || Action == "run") return [];
        var care = Care;
        Span<Status> active = stackalloc Status[3];
        int count = 0;
        if (care.Hungry) active[count++] = Status.Hungry;
        if (care.Feeling == "sad") active[count++] = Status.Sad;
        if (care.Tired || Sleeping && !ManualSleep) active[count++] = Status.Tired;
        if (count == 0) return [];

        int size = (int)Math.Round(28 * BadgeScale), gap = (int)Math.Round(5 * BadgeScale);
        int width = count * (size + gap) - gap;
        int x = (int)X - width / 2;
        int y = (int)(Y - Math.Max(User.Size * .90f + BodyPadding, 130 * Unit)) - gap - size;
        if (y < Desk.Top + gap)
        {
            // On a high ledge the space beside the pet is safer than the title bar.
            int offset = (int)(User.Size * .55f + BodyPadding) + gap;
            x = Desk.Right - X > X - Desk.Left ? (int)X + offset : (int)X - offset - width;
            y = (int)(Y - User.Size * .78f) - size / 2;
        }
        x = Math.Clamp(x, Desk.Left + gap, Math.Max(Desk.Left + gap, Desk.Right - width - gap));
        y = Math.Clamp(y, Desk.Top + gap, Math.Max(Desk.Top + gap, Desk.Bottom - size - gap));
        var row = new Badge[count];
        for (int i = 0; i < count; i++) row[i] = new(active[i], new(x + i * (size + gap), y, size, size));
        return row;
    }

    void UpdateStatusHover(Point p, bool menu)
    {
        menuOpen = menu;
        var next = Status.None;
        if (!ExternalPress)
            foreach (var badge in StatusBadges())
                if (badge.Bounds.Contains(p)) { next = badge.Kind; break; }
        if (next != hovered) { hovered = next; hoverSince = Now; }
    }

    internal Rectangle StatusTip(Badge badge)
    {
        if (hovered != badge.Kind || Now - hoverSince < .15) return Rectangle.Empty;
        int gap = (int)(6 * BadgeScale);
        int width = Math.Min(Desk.Width - 2 * gap, (int)(286 * BadgeScale));
        int height = Math.Min(Desk.Height - 2 * gap, (int)(88 * BadgeScale));
        int x = badge.Center.X - width / 2, y = badge.Bounds.Top - height - gap;
        if (y < Desk.Top + gap)
        {
            int offset = (int)(User.Size * .55f + BodyPadding) + gap;
            x = Desk.Right - X > X - Desk.Left ? (int)X + offset : (int)X - offset - width;
            y = badge.Bounds.Bottom + gap;
        }
        return new(Math.Clamp(x, Desk.Left + gap, Desk.Right - width - gap),
            Math.Clamp(y, Desk.Top + gap, Desk.Bottom - height - gap), width, height);
    }

    internal (string Title, string Value, string Effect, string Help) StatusText(Status kind)
    {
        var n = Care;
        string Value(string key, double v) => T("status.value", T(key), Math.Round(v, 1));
        return kind switch
        {
            Status.Hungry => (n.FoodName, Value("fullness", n.Fullness), T("status.slow"), T("status.food")),
            Status.Sad => (n.MoodName, Value("mood", n.Mood), T("status.slow"), T("status.mood")),
            Status.Tired when Sleeping => (T("sleeping"), Value("energy", n.Energy), T("status.asleep"),
                T(ManualSleep ? "status.manualWake" : "status.autoWake")),
            Status.Tired => (n.EnergyName, Value("energy", n.Energy),
                T(n.Energy <= 20 ? "status.drained" : "status.tired"), T("status.rest")),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    void DrawStatusBadges(Graphics g, Badge[] badges)
    {
        float k = BadgeScale;
        foreach (var badge in badges)
        {
            RectangleF r = badge.Bounds;
            bool active = badge.Kind == hovered;
            Ui.Box(g, r, active ? badge.Accent : Ui.C("605B70"), 9 * k);
            float edge = active ? 2 * k : k;
            r.Inflate(-edge, -edge);
            Ui.Box(g, r, active ? Ui.C("484058") : Ui.C("252331"), 8 * k);
            Props.Draw(g, badge.Icon, badge.Center.X, badge.Center.Y, 21 * k, 0);
            var tip = StatusTip(badge);
            if (tip.IsEmpty) continue;
            var lines = StatusText(badge.Kind);
            Ui.Box(g, tip, Ui.C("625B75"), 12 * k);
            Ui.Box(g, RectangleF.Inflate(tip, -k, -k), Ui.C("252331"), 11 * k);
            if (tip.Bottom < badge.Bounds.Top && tip.Left + 12 * k < badge.Center.X && badge.Center.X < tip.Right - 12 * k)
            {
                using var accent = new SolidBrush(badge.Accent);
                float x = badge.Center.X;
                g.FillPolygon(accent, new PointF[] { new(x - 5 * k, tip.Bottom - k), new(x + 5 * k, tip.Bottom - k),
                    new(x, tip.Bottom + 4 * k) });
            }
            using Font title = new(Locale.FontName, 15 * k, FontStyle.Bold, GraphicsUnit.Pixel);
            using Font body = new(Locale.FontName, 13 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            RectangleF Line(float x, float y, float w) => new(tip.Left + x * k, tip.Top + y * k, w * k, 21 * k);
            Ui.Label(g, lines.Title, title, badge.Accent, Line(14, 9, 134));
            Ui.Label(g, lines.Value, body, badge.Accent, Line(150, 9, 126), true);
            Ui.Label(g, lines.Effect, body, Ui.C("FFF7E9"), Line(14, 34, 258));
            Ui.Label(g, lines.Help, body, Ui.C("CAC5D9"), Line(14, 57, 258));
        }
    }
}
