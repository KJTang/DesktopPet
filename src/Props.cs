using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesktopPet;

/// <summary>Small animated items shared by the pet, games and menus. Times are in seconds.</summary>
internal static class Props
{
    const int Side = 24, Frames = 8;
    enum Item
    {
        Spark, Berry, Sugar, Toasted, Fish, Star, Yarn, Light, Ring, Frost, Caramel,
        Scroll, Lamp, Book, Books, Heart, Snow, Dot, Zzz, Note, Question, Happy,
        Puff, Pointer, Moon, Bowl, Home, Ball, Badge, Gear, Feather, Paw, Pudding, BrokenHeart, Grill
    }

    // Cache *source* pixels only. Arbitrary display sizes and mod ids cannot grow this cache.
    static readonly Bitmap?[,] Cache = new Bitmap?[Enum.GetValues<Item>().Length, Frames];

    static Props()
    {
        Application.ApplicationExit += (_, _) =>
        {
            lock (Cache)
            {
                foreach (Bitmap? image in Cache) image?.Dispose();
                Array.Clear(Cache);
            }
        };
    }

    public static void Draw(Graphics g, string id, float x, float y, float size, double t)
    {
        if (size <= 0) return;
        if (string.IsNullOrEmpty(id) || !char.IsAsciiLetter(id[0]) || id.Contains(',') ||
            !Enum.TryParse(id, true, out Item item)) item = Item.Spark;
        int phase = (int)Math.Floor(t * Frames) & (Frames - 1);
        int span = Math.Max(1, (int)MathF.Round(size));
        var rect = new Rectangle((int)MathF.Round(x - span * .5f), (int)MathF.Round(y - span * .5f), span, span);
        var state = g.Save();
        try
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            lock (Cache)
            {
                var image = Cache[(int)item, phase] ??= new Tile(phase).Render(item);
                g.DrawImage(image, rect, 0, 0, Side, Side, GraphicsUnit.Pixel);
            }
        }
        finally { g.Restore(state); }
    }

    // The tiles use a fixed logical pixel grid, including a one-pixel silhouette.
    // Build a pose only on first use, without creating a GDI object per pixel.
    sealed class Tile(int frame)
    {
        const int Ink = 0x412637, Cream = 0xfff6da, White = 0xfffefa, Gold = 0xffc348,
            Peach = 0xff9952, Honey = 0xc76733, Wine = 0x9e3f50, Pink = 0xff7681,
            Blue = 0x5199e3, Ice = 0x9deaef, Navy = 0x344473, Mint = 0x5dc898;
        readonly int[] pixels = new int[Side * Side];
        int Pulse => frame < 4 ? frame : 7 - frame;
        double Angle => Math.PI * frame / 4;

        public Bitmap Render(Item item)
        {
            switch (item)
            {
                case Item.Berry: Berry(); break;
                case Item.Sugar: case Item.Toasted: Mallow(item == Item.Toasted); break;
                case Item.Fish: Fish(); break;
                case Item.Star: Star(); break;
                case Item.Yarn: Yarn(); break;
                case Item.Light: Firefly(); break;
                case Item.Ring: case Item.Frost: case Item.Caramel: Ring(item); break;
                case Item.Scroll: Scroll(); break;
                case Item.Lamp: Lantern(); break;
                case Item.Book: Book(); break;
                case Item.Books: Stack(); break;
                case Item.Heart: Heart(); break;
                case Item.BrokenHeart:
                    Heart();
                    Poly(Ink, 11, 6, 8, 13, 12, 13, 10, 20, 16, 11, 12, 11, 15, 5);
                    break;
                case Item.Snow: Crystal(12, 12, 9, frame * Math.PI / 24); Edge(Navy); break;
                case Item.Dot: Ember(); break;
                case Item.Zzz: Snooze(); break;
                case Item.Note: Note(); break;
                case Item.Question: Question(); break;
                case Item.Happy: Flower(); break;
                case Item.Puff: Puff(); break;
                case Item.Pointer: Hand(); break;
                case Item.Moon: Moon(); break;
                case Item.Bowl: Bowl(); break;
                case Item.Grill: Grill(); break;
                case Item.Pudding: Pudding(); break;
                case Item.Home: Home(); break;
                case Item.Ball: Ball(); break;
                case Item.Badge: Badge(); break;
                case Item.Gear: Gear(); break;
                case Item.Feather: Feather(); break;
                case Item.Paw: Paw(); break;
                default: Glint(12, 12, 6 + Pulse, Gold); Edge(Honey); break;
            }
            var bmp = new Bitmap(Side, Side, PixelFormat.Format32bppArgb);
            var bits = bmp.LockBits(new Rectangle(0, 0, Side, Side), ImageLockMode.WriteOnly, bmp.PixelFormat);
            try { Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length); }
            finally { bmp.UnlockBits(bits); }
            return bmp;
        }

        static int Round(double n) => (int)Math.Round(n);
        void P(int x, int y, int rgb, int a = 255)
        {
            if ((uint)x < Side && (uint)y < Side) pixels[y * Side + x] = (a << 24) | rgb;
        }
        void Rect(int x, int y, int w, int h, int c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) P(i, j, c);
        }
        void Oval(int x, int y, int rx, int ry, int c, int alpha = 255)
        {
            for (int j = -ry; j <= ry; j++)
                for (int i = -rx; i <= rx; i++)
                    if (i * i * ry * ry + j * j * rx * rx <= rx * rx * ry * ry + rx * ry / 3)
                        P(x + i, y + j, c, alpha);
        }
        void Line(int x, int y, int x1, int y1, int c)
        {
            int n = Math.Max(Math.Abs(x1 - x), Math.Abs(y1 - y));
            if (n == 0) { P(x, y, c); return; }
            for (int i = 0; i <= n; i++)
                P(x + Round((x1 - x) * i / (double)n), y + Round((y1 - y) * i / (double)n), c);
        }
        void Poly(int c, params int[] xy)
        {
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    bool fill = false;
                    for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                    {
                        int y1 = xy[i + 1], y2 = xy[j + 1];
                        if ((y1 > y) != (y2 > y) &&
                            x < xy[i] + (xy[j] - xy[i]) * (y - y1) / (double)(y2 - y1)) fill = !fill;
                    }
                    if (fill) P(x, y, c);
                }
            for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                Line(xy[j], xy[j + 1], xy[i], xy[i + 1], c);
        }
        void Edge(int c = Ink)
        {
            var mask = (int[])pixels.Clone();
            for (int i = 0; i < mask.Length; i++)
            {
                if (mask[i] == 0) continue;
                int x = i % Side, y = i / Side;
                if (x > 0 && mask[i - 1] == 0) P(x - 1, y, c);
                if (x + 1 < Side && mask[i + 1] == 0) P(x + 1, y, c);
                if (y > 0 && mask[i - Side] == 0) P(x, y - 1, c);
                if (y + 1 < Side && mask[i + Side] == 0) P(x, y + 1, c);
            }
        }
        void Halo(int x, int y, int r, int c)
        {
            for (int j = 0; j < Side; j++)
                for (int i = 0; i < Side; i++)
                {
                    if (pixels[j * Side + i] != 0) continue;
                    double d = Math.Sqrt((i - x) * (i - x) + (j - y) * (j - y));
                    if (d < r) P(i, j, c, Round(164 * (1 - d / r)));
                }
        }
        void Glint(int x, int y, int r, int c = Cream)
        {
            for (int j = -r; j <= r; j++)
            {
                int w = Math.Max(0, (r - 2 * Math.Abs(j)) / 2);
                Rect(x - w, y + j, w * 2 + 1, 1, c);
            }
            Line(x - r, y, x + r, y, c);
            if (r > 4) Glint(x, y, r / 2, White);
            P(x, y, White);
        }

        void Berry()
        {
            Oval(12, 14, 8, 7, 0x453686);
            Oval(11, 13, 7, 6, 0x425bc2);
            Oval(10, 12, 6, 5, Blue);
            Poly(Ice, 5, 12, 8, 8, 12, 9, 9, 13, 6, 15);
            Poly(0x7dc4ff, 13, 11, 17, 10, 17, 14, 12, 17);
            Rect(14, 18, 2, 1, Ice);
            Poly(0x265653, 11, 8, 6, 7, 4, 3, 9, 3, 12, 6, 16, 2, 20, 2, 18, 6, 15, 8);
            Poly(Mint, 13, 6, 17, 3, 19, 3, 16, 6);
            Line(5, 4, 9, 5, 0xb2ed8c);
            Edge();
            Glint(8, 11, 1 + Pulse, White);
            if (frame >= 4) Glint(20, 12, 2 - Pulse / 2, Ice);
        }
        void Mallow(bool cooked)
        {
            // Keep the end of the skewer clear of the feed contact at the right.
            Poly(Honey, 2, 20, 14, 8, 16, 10, 4, 22);
            Line(3, 20, 12, 11, Gold);
            Poly(cooked ? 0xb44e30 : 0xd08d89, 5, 10, 12, 3, 16, 3, 21, 8, 21, 12, 13, 19, 9, 18, 5, 14);
            Poly(cooked ? Peach : 0xffd4b8, 6, 10, 13, 3, 16, 3, 20, 7, 20, 10, 13, 17, 10, 17, 6, 13);
            Poly(cooked ? Gold : Cream, 6, 10, 13, 3, 16, 3, 18, 6, 10, 14, 7, 13);
            Line(8, 9, 13, 4, White);
            Line(13, 4, 19, 10, cooked ? Honey : 0xedb3a1);
            if (cooked)
            {
                Line(8, 11, 10, 13, Honey); Line(9, 11, 10, 12, Honey);
                Line(13, 13, 15, 15, Honey); P(14, 12, Wine);
                P(12, 7, Peach); P(11, 8, Peach);
            }
            Edge();
            Glint(18, 5, 1 + Pulse / 2);
        }
        void Fish()
        {
            Poly(Honey, 15, 11, 21, 7, 20, 13, 21, 18, 15, 15);
            Line(17, 12, 20, 10, Gold); Line(17, 14, 20, 16, Peach);
            Poly(Honey, 6, 8, 9, 4, 13, 4, 15, 10);
            Line(9, 6, 11, 8, Gold); Line(12, 5, 13, 7, Gold);
            Oval(10, 13, 8, 6, Honey); Oval(9, 12, 7, 5, Peach); Oval(8, 11, 6, 4, Gold);
            Line(3, 15, 6, 15, Wine); Line(8, 9, 9, 12, Honey); Line(9, 12, 8, 16, Honey);
            for (int i = 10; i <= 13; i += 3)
                for (int j = 10; j <= 14; j += 4) { P(i, j, Honey); P(i + 1, j + 1, Honey); P(i, j + 2, Honey); }
            Rect(5, 10, 2, 2, Ink); P(5, 10, Cream); Edge(); Glint(10, 7, Pulse);
        }
        void Star()
        {
            Poly(Honey, 11, 2, 13, 2, 16, 8, 22, 9, 22, 11, 17, 15, 18, 21, 16, 21, 12, 18,
                 7, 21, 5, 21, 6, 15, 2, 11, 2, 9, 9, 8);
            Poly(Gold, 12, 2, 15, 8, 21, 9, 16, 14, 17, 19, 12, 16, 6, 19, 7, 14, 2, 9, 9, 8);
            Poly(0xffe67f, 12, 3, 12, 13, 6, 18, 7, 14, 3, 9, 9, 9);
            Line(9, 12, 9, 13, Ink); Line(15, 12, 15, 13, Ink);
            Rect(11, 14, 3, 1, Honey); P(8, 14, Pink); P(16, 14, Pink);
            Edge(); Glint(9, 8, 1 + Pulse);
        }
        void Yarn()
        {
            int tip = 15 + Pulse;
            Line(10, 18, 16, 21, Wine); Rect(16, 20, 5, 2, Pink); Line(20, 20, 21, tip, Pink);
            Oval(10, 12, 9, 8, Wine); Oval(10, 11, 8, 7, 0xed5376); Oval(9, 10, 7, 6, Pink);
            for (int i = 0; i < 3; i++)
            {
                int x = 3 + i * 2;
                Line(x, 10 - i, x + 6, 15 - i, 0xb83260); Line(x + 1, 10 - i, x + 5, 13 - i, 0xffb695);
                Line(9 + i * 3, 6 + i, 15 + i, 8 + i * 2, Wine);
            }
            for (int i = 0; i < 3; i++)
            {
                int y = 7 + i * 3;
                Line(12 + 2 * i, y, 5 + 2 * i, y + 8, Wine);
                Line(13 + 2 * i, y, 6 + 2 * i, y + 8, 0xffb5a4);
            }
            Edge(); Glint(6, 7, Pulse);
        }
        void Firefly()
        {
            int wing = 4 + frame % 3 * 2;
            Oval(7, wing + 2, 4, 3, Navy); Oval(6, wing + 1, 3, 2, Ice);
            Oval(17, wing + 2, 4, 3, Navy); Oval(16, wing + 1, 3, 2, Ice);
            Oval(12, 9, 4, 4, Ink); Rect(10, 8, 1, 2, Cream); Rect(14, 8, 1, 2, Cream);
            Rect(9, 12, 7, 2, 0x7e5943); Oval(12, 16, 3, 3, Gold);
            Oval(12, 16, 1 + Pulse / 2, 2, Cream); Edge(); Halo(12, 15, 8 + Pulse, Gold);
            if (Pulse > 1) Glint(19, 16, 2);
        }
        void Ring(Item item)
        {
            bool cold = item == Item.Frost, warm = item == Item.Caramel;
            int border = cold ? Navy : warm ? Honey : 0x796c83;
            int fill = cold ? Ice : warm ? Gold : 0xf0e2d6;
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    double dx = x - 11.5, dy = y - 11.5, a = Math.Atan2(dy, dx);
                    double r = Math.Sqrt(dx * dx + dy * dy) - .24 * Math.Sin(a * 4 + Angle);
                    if (r > 7.05 && r < 10.6)
                        P(x, y, r < 8 || r > 9.7 ? border : Math.Cos(3 * a - Angle) > .55 ? White : fill);
                    else if (r > 10 && r < 11.5 && Math.Cos(a * 4 + Angle) > .55) P(x, y, fill, 110);
                }
            for (int k = 0; k < 6; k++)
            {
                double a = k * Math.PI / 3 + frame * Math.PI / 12;
                int x = Round(11.5 + 9 * Math.Cos(a)), y = Round(11.5 + 9 * Math.Sin(a));
                if (cold) Glint(x, y, 2, Ice);
                else if (warm || k % 2 == 0) Glint(x, y, k % 2 + 1, White);
            }
        }
        void Crystal(int x, int y, int r, double angle)
        {
            for (int i = 0; i < 6; i++)
            {
                double a = angle + i * Math.PI / 3;
                int dx = Round(r * Math.Cos(a)), dy = Round(r * Math.Sin(a));
                Line(x, y, x + dx, y + dy, Ice);
                int j = x + Round(dx * .57), k = y + Round(dy * .57);
                foreach (int sign in new[] { -1, 1 })
                    Line(j, k, j + Round(3 * Math.Cos(a + sign)), k + Round(3 * Math.Sin(a + sign)), White);
            }
            Oval(x, y, 2, 2, White);
        }

        void Scroll()
        {
            Rect(5, 4, 15, 16, Honey); Rect(5, 5, 14, 14, Gold);
            Rect(6, 6, 12, 12, Navy); Rect(6, 6, 11, 11, 0x535191);
            Line(7, 14, 9, 9, Blue); Line(9, 9, 14, 13, Blue); Line(14, 13, 16, 8, Blue);
            Glint(9, 9, 1 + Pulse / 2, Gold); Glint(14, 13, 2 - Pulse / 2, Gold);
            P(7, 14, Cream); P(16, 8, Cream); P(11, 15, Ice);
            foreach (int y in new[] { 2, 17 })
            {
                Rect(3, y, 18, 5, Honey); Rect(3, y, 17, 4, Gold); Rect(5, y + 1, 15, 1, Cream);
                Rect(4, y + 1, 2, 3, Wine); P(5, y + 2, Peach); P(19, y + 2, Honey);
            }
            Edge();
        }
        void Lantern()
        {
            Oval(12, 5, 4, 4, Honey); Oval(12, 5, 3, 3, Gold);
            Rect(10, 3, 5, 4, Ink);
            Rect(5, 8, 15, 11, Wine); Rect(7, 9, 11, 10, Peach); Rect(8, 9, 9, 9, Gold);
            int top = 13 - Pulse;
            Poly(Cream, 11, 17, 9, 15, 11, top + 1, 12, top, 14, 14, 15, 12, 15, 16, 14, 17);
            Rect(11, 15, 3, 3, White);
            Rect(6, 10, 1, 6, Gold); Rect(17, 10, 1, 6, Honey);
            Poly(0x813e47, 4, 9, 4, 8, 9, 5, 15, 5, 20, 8, 20, 9);
            Rect(7, 7, 10, 1, Peach); Rect(10, 6, 5, 1, Gold);
            Rect(4, 18, 17, 4, 0x743345); Rect(5, 18, 15, 2, Honey); Rect(7, 18, 7, 1, Gold);
            Edge(); Halo(12, 14, 10 + Pulse, Gold);
        }
        void Book()
        {
            Poly(Wine, 2, 6, 9, 6, 12, 8, 15, 6, 22, 6, 22, 19, 15, 19, 12, 21, 9, 19, 2, 19);
            Poly(0xecad6c, 3, 5, 8, 5, 12, 7, 16, 5, 21, 5, 21, 17, 16, 17, 12, 19, 8, 17, 3, 17);
            Poly(Cream, 3, 4, 8, 4, 11, 6, 11, 16, 8, 15, 3, 15);
            Poly(0xffe2ab, 13, 6, 16, 4, 21, 4, 21, 15, 16, 15, 13, 16);
            Line(12, 7, 12, 18, Honey);
            for (int i = 7; i <= 13; i += 3)
            {
                Rect(5, i, 4, 1, 0xb6745d); Rect(15, i, 5, 1, Honey);
            }
            if (frame is >= 3 and <= 6)
            {
                int x = 19 - 4 * (frame - 3);
                Poly(White, 12, 6, x, 2, x, 13, 12, 16);
                Line(x, 2, x, 13, Honey);
            }
            Poly(Pink, 15, 14, 17, 14, 17, 21, 16, 20, 15, 21);
            Edge();
        }
        void Stack()
        {
            for (int i = 0; i < 3; i++)
            {
                int x = i switch { 0 => 3, 1 => 1, _ => 4 };
                int y = 16 - 6 * i;
                int c = i switch { 0 => Blue, 1 => Pink, _ => Mint };
                Rect(x, y, 18, 6, Ink); Rect(x, y, 18, 1, c); Rect(x, y + 4, 18, 1, c);
                Rect(x + 1, y + 1, 16, 3, 0xefba81); Rect(x + 1, y + 1, 16, 2, Cream);
                Rect(x + (i == 1 ? 14 : 0), y + 1, 4, 3, c);
                Rect(x + (i == 1 ? 15 : 2), y + 1, 1, 3, Gold);
            }
            Rect(15, 6, 2, 6, Wine); Line(15, 6, 15, 10, Gold);
            Edge(); Glint(7, 4, Pulse);
        }
        void Heart()
        {
            Poly(0xb22f55, 2, 8, 5, 5, 9, 5, 12, 8, 15, 5, 19, 5, 22, 8, 22, 12, 12, 21, 2, 12);
            int top = Pulse > 1 ? 3 : 4;
            Poly(0xf94f6b, 2, 8, 5, top, 9, top, 12, 7, 15, top, 19, top, 21, 8, 21, 11, 12, 19, 2, 11);
            Poly(0xff8893, 3, 8, 5, top, 9, top, 12, 8, 16, top, 19, top, 19, 7, 8, 14, 3, 11);
            Edge(); Rect(6, 6, 3, 2, Cream); Rect(5, 8, 2, 2, Cream); P(16, 6, White);
        }
        void Ember()
        {
            int x = 11 + Round(2 * Math.Sin(Angle));
            Poly(0xf85725, 5, 14, 7, 10, 8, 13, x, 3 + Pulse, 15, 11, 17, 8, 19, 13, 18, 18, 15, 21, 9, 21, 6, 18);
            Poly(Gold, 8, 17, 9, 13, 11, 14, x + 2, 8 + Pulse, 16, 14, 16, 18, 14, 20, 10, 20);
            Oval(12, 17, 2, 3, Cream); Edge(Wine); Halo(12, 14, 11, Peach);
            P(17, 5 - Pulse, Gold); P(7, 7 - Pulse, Peach);
        }
        void Snooze()
        {
            int y = 13 - Pulse / 2;
            Rect(2, y, 7, 2, Ice); Rect(2, y + 6, 7, 2, Blue);
            Line(8, y + 1, 2, y + 6, Ice); Line(8, y + 2, 3, y + 6, Ice);
            y = 4 - Pulse / 2;
            Rect(11, y, 10, 3, White); Rect(11, y + 8, 10, 3, Ice);
            for (int k = 0; k < 3; k++) Line(18 + k, y + 2, 11 + k, y + 8, White);
            Edge(Navy);
        }
        void Note()
        {
            int y = 5 - Pulse / 2;
            Poly(Wine, 8, y, 20, y - 2, 20, y + 11, 18, y + 11, 18, y + 2, 10, y + 4, 10, y + 14, 8, y + 14);
            Line(8, y, 20, y - 2, Pink); Line(8, y + 1, 20, y - 1, Pink);
            Oval(6, y + 13, 4, 3, Wine); Oval(6, y + 12, 4, 2, Pink); Rect(4, y + 11, 2, 1, Cream);
            Oval(16, y + 10, 4, 3, Wine); Oval(16, y + 9, 4, 2, Pink); Rect(14, y + 8, 2, 1, Cream);
            Edge();
        }
        void Question()
        {
            int y = 4 - Pulse / 2;
            Poly(Gold, 5, y + 3, 8, y, 16, y, 19, y + 3, 19, y + 7, 14, y + 10, 14, y + 12,
                10, y + 12, 10, y + 8, 15, y + 5, 15, y + 4, 14, y + 3, 10, y + 3, 9, y + 5, 5, y + 5);
            Rect(9, y, 7, 1, Cream); Rect(10, y + 11, 5, 2, Peach);
            Rect(10, 18, 5, 4, Peach); Rect(10, 18, 4, 3, Gold); Rect(10, 18, 2, 1, Cream);
            Edge();
        }
        void Flower()
        {
            for (int i = 0; i < 5; i++)
            {
                double a = i * Math.Tau / 5 - Math.PI / 2 + .13 * Math.Sin(Angle);
                int x = 12 + Round(6 * Math.Cos(a)), y = 12 + Round(6 * Math.Sin(a));
                Oval(x, y, 4, 4, Wine); Oval(x, y - 1, 4, 3, Pink); Rect(x - 2, y - 2, 2, 1, Cream);
            }
            Oval(12, 12, 5, 5, Honey); Oval(12, 11, 5, 4, Gold); Edge();
            P(10, 10, Ink); P(14, 10, Ink); Rect(11, 13, 3, 1, Wine); P(10, 12, Wine); P(14, 12, Wine);
        }
        void Puff()
        {
            int gap = 5 + frame / 2, r = 5 - frame / 2;
            foreach (int sign in new[] { -1, 1 })
            {
                int x = 12 + gap * sign, y = 16 - frame;
                Oval(x, y, r, r - 1, 0xb99f95, 200 - frame * 18);
                Oval(x, y - 1, r - 1, r - 1, Cream, 240 - frame * 24);
                P(x - sign * 3, y - 4, Cream, 220 - frame * 15);
            }
            if (frame < 6) Oval(12, 14 - frame, 5 - frame / 2, 4 - frame / 2, 0xffdec2, 200 - frame * 22);
        }
        void Hand()
        {
            int top = 2 + Pulse;
            Poly(0xf4a96e, 9, 21, 4, 14, 4, 12, 6, 12, 9, 14, 9, top, 12, top,
                12, 9, 15, 9, 15, 10, 18, 10, 18, 12, 20, 12, 20, 17, 18, 21);
            Rect(10, top, 2, 13 - top, Cream);
            Rect(10, 11, 8, 7, Cream); Rect(12, 10, 2, 3, Cream); Rect(15, 11, 2, 2, Cream);
            Rect(18, 13, 2, 3, Cream); Line(5, 13, 10, 17, Cream);
            Rect(12, 9, 1, 4, Honey); Rect(15, 10, 1, 4, Honey); Rect(18, 12, 1, 3, Honey);
            Rect(9, 19, 10, 3, Blue); Rect(10, 19, 6, 1, Ice); Edge();
        }
        void Moon()
        {
            Poly(Peach, 12, 2, 9, 6, 9, 10, 12, 14, 16, 16, 21, 15, 17, 20, 12, 21, 6, 19, 3, 15, 2, 10, 5, 5);
            Poly(Gold, 12, 2, 8, 6, 8, 11, 12, 15, 17, 17, 19, 16, 15, 19, 9, 19, 4, 15, 3, 10, 6, 5);
            Line(4, 10, 6, 6, Cream); Line(6, 6, 10, 3, Cream);
            Edge(); Glint(17, 7, 2 + Pulse, Gold);
        }
        void Grill()
        {
            Line(9, 15, 6, 21, Navy); Line(15, 15, 18, 21, Navy);
            Line(8, 19, 16, 19, Ink);
            Poly(Wine, 3, 12, 21, 12, 19, 16, 15, 18, 9, 18, 5, 16);
            Rect(5, 14, 14, 2, Pink);
            for (int i = 0; i < 3; i++)
            {
                int x = 7 + 5 * i, y = 5 - (frame + i * 2) % 4;
                Poly(Peach, x - 2, 11, x + 1, y, x + 2, 9, x + 2, 12, x - 2, 12);
                Rect(x - 1, 9, 2, 3, Gold);
            }
            Rect(2, 11, 20, 2, Navy); Rect(3, 11, 18, 1, Cream);
            for (int x = 5; x < 21; x += 4) Rect(x, 11, 1, 2, Ink);
            Edge(); Halo(12, 9, 9, Gold);
        }
        void Bowl()
        {
            Oval(12, 11, 8, 5, 0x994339); Oval(11, 10, 7, 4, Peach);
            Rect(6, 8, 4, 2, Gold); Rect(13, 8, 3, 2, Honey); Rect(11, 6, 2, 2, Cream);
            Poly(Wine, 2, 11, 22, 11, 22, 14, 18, 20, 6, 20, 2, 14);
            Poly(0xf06453, 3, 12, 20, 12, 17, 18, 7, 18);
            Rect(2, 11, 21, 2, Cream); Rect(8, 20, 9, 2, Ink); Rect(11, 15, 3, 2, Cream);
            Edge(); Glint(6, 12, Pulse);
        }
        void Home()
        {
            Rect(5, 10, 15, 11, Honey); Rect(5, 10, 13, 10, 0xffce82);
            Rect(16, 4, 3, 6, Wine);
            Poly(Wine, 2, 11, 11, 3, 13, 3, 22, 11, 22, 13, 19, 13, 12, 7, 5, 13, 2, 13);
            Line(3, 11, 12, 3, Peach); Line(12, 3, 21, 11, Pink);
            Oval(12, 16, 4, 4, Ink); Rect(8, 16, 9, 6, Ink);
            Oval(12, 16, 3, 3, 0x7a4741); Rect(9, 16, 7, 5, 0x7a4741);
            Edge(); Glint(12, 16, 1 + Pulse / 2, Gold);
        }
        void Ball()
        {
            Oval(12, 12, 10, 10, Wine); Oval(11, 11, 9, 9, Pink);
            Poly(Cream, 4, 7, 7, 4, 14, 8, 18, 7, 21, 11, 15, 14, 8, 12);
            Poly(Blue, 4, 16, 6, 12, 11, 10, 14, 11, 20, 17, 16, 20, 12, 15, 8, 15, 6, 18);
            Oval(11, 11, 3, 3, Ink); Oval(11, 11, 2, 2, Gold); Edge(); Glint(8, 6, 1 + Pulse);
        }
        void Badge()
        {
            Poly(Wine, 6, 13, 12, 16, 8, 22, 7, 19, 3, 20); Poly(Pink, 7, 15, 9, 16, 7, 19, 5, 18);
            Poly(Wine, 18, 13, 12, 16, 16, 22, 17, 19, 21, 20); Poly(Pink, 17, 15, 15, 16, 17, 19, 19, 18);
            Oval(12, 10, 8, 8, Honey); Oval(12, 9, 8, 7, Gold); Oval(12, 9, 6, 6, 0xc17330);
            Oval(12, 10, 6, 5, Peach);
            Poly(Cream, 12, 4, 14, 8, 17, 8, 14, 11, 15, 14, 12, 12, 9, 14, 10, 11, 7, 8, 10, 8);
            Edge(); Glint(6, 5, Pulse);
        }
        void Gear()
        {
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                int x = 10 + Round(9 * Math.Cos(a)), y = 10 + Round(9 * Math.Sin(a));
                Rect(x, y, 4, 4, 0x97a8c2);
                Rect(x, y, 4, 1, 0xd8dcea);
            }
            Oval(12, 12, 8, 8, 0x97a8c2); Oval(11, 11, 7, 7, 0xd8dcea);
            Oval(12, 12, 5, 5, Navy); Oval(12, 12, 3, 3, Ink); Oval(12, 12, 2, 2, 0xfad397); Edge();
            Glint(8, 7, Pulse);
        }
        void Feather()
        {
            Poly(0x26747e, 5, 18, 5, 12, 8, 7, 9, 10, 11, 5, 16, 2, 21, 2,
                20, 8, 16, 11, 19, 11, 14, 16, 10, 17);
            Poly(Mint, 6, 17, 6, 12, 8, 8, 9, 11, 11, 6, 16, 3, 20, 3);
            Poly(Ice, 9, 15, 19, 5, 16, 9, 13, 12, 16, 12);
            Line(3, 21, 16, 8, Honey); Line(3, 20, 17, 6, Cream);
            Edge(); Glint(17, 4, Pulse);
        }
        void Pudding()
        {
            int d = Round(Math.Sin(Angle));
            Oval(12, 18, 10, 3, Blue); Oval(12, 17, 10, 3, Cream);
            Poly(Gold, 7 + d, 7, 16 + d, 7, 19, 16, 16, 18, 7, 18, 5, 16);
            Line(8 + d, 10, 7, 15, Cream); Line(16 + d, 10, 17, 16, Peach);
            Oval(12 + d, 8, 5, 2, Honey); Rect(13 + d, 8, 2, 4, Honey);
            Oval(11 + d, 5, 2, 2, Pink); P(10 + d, 4, White);
            Line(12 + d, 3, 14 + d, 2, Mint); Edge();
        }
        void Paw()
        {
            foreach (var (x, y) in new[] { (4, 10), (9, 6), (15, 6), (20, 10) })
            {
                Oval(x, y, 2, 3, Wine); Oval(x, y - 1, 2, 2, Peach); P(x - 1, y - 2, Cream);
            }
            Oval(12, 15, 5, 5, Wine); Oval(9, 18, 4, 3, Wine); Oval(15, 18, 4, 3, Wine);
            Oval(12, 15, 4, 4, Peach); Oval(9, 17, 3, 2, Peach); Oval(15, 17, 3, 2, Peach);
            Edge(); Glint(10, 14, Pulse);
        }
    }
}
