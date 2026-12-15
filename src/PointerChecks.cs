using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

internal static class PointerChecks
{
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int IsIcon, X, Y; public nint Mask, Color; }
    [DllImport("user32.dll")] static extern bool GetIconInfo(nint handle, out Info info);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint h);
    static bool Valid(nint handle, Point expected)
    {
        if (handle == 0 || handle == Cursors.Hand.Handle || !GetIconInfo(handle, out var info)) return false;
        try { return info.IsIcon == 0 && info.X == expected.X && info.Y == expected.Y; }
        finally { DeleteObject(info.Mask); DeleteObject(info.Color); }
    }

    public static void Run(Action<bool, string> check, Pet pet, string dest)
    {
        var desk = new Rectangle(-1700, 0, 1600, 980);
        var user = new Profile { ClickSize = 1 };
        var scene = new Scene(user, pet, desk);
        check(scene.BodyPadding == 16 && scene.GrabRadius == 46 && scene.RingRadius == 48, "comfortable target defaults");
        foreach (int size in new[] { 80, 128, 256 })
            foreach (float dpi in new[] { 1f, 1.25f, 1.5f, 2f })
            {
                user.Size = size;
                scene.DpiScale = dpi;
                var bounds = scene.BodyBounds();
                var pose = scene.Current;
                var span = pet.Runs(pose.Frame[0]).MinBy(row => row.Left);
                var edge = Point.Round(pose.At(span.Left, span.Y));
                using var image = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
                bool Inside(int gap)
                {
                    using (var g = Graphics.FromImage(image)) { g.Clear(Color.Transparent); scene.PaintInput(g, bounds, Rectangle.Empty); }
                    return image.GetPixel(edge.X - gap - bounds.X, edge.Y - bounds.Y).A > 0;
                }
                int gap = (int)(scene.BodyPadding * .8f);
                bool padded = Inside(gap);
                user.ClickSize = 0; bool tight = Inside(gap);
                user.ClickSize = 2; bool wide = Inside(gap);
                user.ClickSize = 1;
                check(padded && wide && !tight, $"adjustable body mask at {size} px and {dpi * 100}%");
            }
        user.Size = 128; scene.DpiScale = 1;
        scene.Offer(pet.Foods[0]);
        var near = Point.Round(scene.Toy); near.X += 44;
        check(!scene.CanUseToy(near), "cursor food needs no pickup");
        scene.Press(near);
        check(!scene.Picking && !scene.CanUseToy(near), "press cannot pick up cursor food");
        scene.Cancel();
        scene.Play(new Item { Template = "throw_return", Icon = "star" });
        var toy = Point.Round(scene.Toy);
        Point miss = new(toy.X + 49, toy.Y), hit = new(toy.X + 44, toy.Y);
        scene.Press(miss);
        check(!scene.Picking && !scene.CanUseToy(miss) && scene.PlayArea.Contains(miss), "guarded miss stays neutral");
        scene.Press(hit);
        check(scene.Picking, "edge grab uses the cursor radius");
        scene.Release(hit, false);
        check(!scene.CanUseToy(hit), "neutral during return");
        scene.Cancel();
        scene.Play(new Item { Template = "pointer_enter", Icon = "ring" });
        var away = new Point(0, 0);
        scene.Step(.45f, .02f, away);
        check(!scene.CanUseToy(Point.Round(scene.Toy)), "ring not yet ready");
        scene.Step(1.6, .02f, away);
        var rim = Point.Round(scene.Toy); rim.X += 44;
        check(scene.CanUseToy(rim), "expanded ring click radius");
        scene.Press(rim);
        check(scene.Score == 1 && !scene.CanUseToy(rim), "ring scored once then returned to neutral");
        scene.Cancel();
        scene.PointerDisabled = true;
        check(!scene.CanUseToy(rim), "global click-through overrides target");
        user.ClickSize = 2; user.PetCursor = false; user.Save();
        check(Profile.Load() is { ClickSize: 2, PetCursor: false }, "preferences saved");

        var folder = Path.Combine(dest, "pointer-test");
        Directory.CreateDirectory(folder);
        List<string> warnings = [];
        using (var sample = new Bitmap(32, 32))
        {
            using var g = Graphics.FromImage(sample);
            g.FillEllipse(Brushes.Coral, 3, 3, 24, 24);
            sample.Save(Path.Combine(folder, "cursor.png"), ImageFormat.Png);
            g.Clear(Color.SkyBlue);
            sample.Save(Path.Combine(folder, "cursor-down.png"), ImageFormat.Png);
        }
        using (var custom = new PetPointer { Hotspot = [14, 11] })
        {
            custom.Load(folder, warnings);
            check(warnings.Count == 0 && Valid(custom.Handle(144, false), new(21, 16)) &&
                  Valid(custom.Handle(144, true), new(21, 16)), "PNG override and scaled native hot spot");
            using var normal = custom.Render(32, false, out _);
            using var pressed = custom.Render(32, true, out _);
            check(normal.GetPixel(14, 11) != pressed.GetPixel(14, 11), "separate held artwork");
        }
        using (var invalid = new PetPointer { Hotspot = [90, 90] })
        {
            invalid.Load(folder, warnings);
            check(warnings.Count == 1 && Valid(invalid.Handle(96, false), new(1, 1)), "invalid cursor falls back to built-in");
        }
        using var preview = new Bitmap(384, 128);
        for (int j = 0; j < 2; j++)
        {
            using var template = pet.Cursor.Render(32, j == 1, out _);
            template.Save(Path.Combine(dest, j == 0 ? "cursor.png" : "cursor-down.png"), ImageFormat.Png);
        }
        using (var g = Graphics.FromImage(preview))
        {
            g.Clear(Ui.C("292635"));
            g.FillRectangle(Brushes.FloralWhite, 256, 0, 128, 128);
            for (int i = 0; i < 3; i++)
            {
                using var frame = pet.Cursor.Render(96, i == 1, out var tip);
                g.DrawImageUnscaled(frame, 16 + i * 128, 16);
                check(Valid(pet.Cursor.Handle(288, i == 1), tip), "native pet cursor with matching hotspot");
            }
        }
        preview.Save(Path.Combine(dest, "pointers.png"), ImageFormat.Png);
    }
}
