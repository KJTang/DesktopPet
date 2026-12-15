using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DesktopPet;

// Optional, interactive integration test. Only our own short-lived peer ever receives
// test messages. Never move the pointer or send system input to the user's desktop.
internal static class WindowChecks
{
    const int Counter = 0x8060, MoveWindow = Counter + 1, Shrink = Counter + 2, Finish = Counter + 3;
    sealed class Peer : Form
    {
        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ExStyle |= 8; return p; }
        }
        readonly System.Windows.Forms.Timer timeout = new() { Interval = 20000 };
        int clicks;
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Counter: m.Result = clicks; return;
                case MoveWindow: Left += 42; Top += 33; return;
                case Shrink: WindowState = FormWindowState.Minimized; return;
                case Finish: BeginInvoke(Close); return;
                case 0x201:
                case 0x202:
                case 0x203:
                case 0x204:
                case 0x205:
                case 0x207:
                case 0x208:
                case 0x7b:
                    clicks++; return;
            }
            base.WndProc(ref m);
        }
        public Peer()
        {
            var desk = Screen.PrimaryScreen!.WorkingArea;
            Text = T("peer");
            StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            BackColor = Ui.C("292634"); TopMost = true;
            Bounds = new(desk.Left + desk.Width / 8, desk.Top + Math.Max(170, desk.Height / 4), desk.Width * 3 / 4, desk.Height / 2);
            timeout.Tick += (_, _) => Close(); timeout.Start();
            Shown += (_, _) => { Activate(); BringToFront(); SetWindowPos(Handle, -1, 0, 0, 0, 0, 0x13); };
        }
        protected override void Dispose(bool disposing) { if (disposing) timeout.Dispose(); base.Dispose(disposing); }
    }

    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] static extern nint SendMessage(nint hwnd, int msg, nint w, nint l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint hwnd, System.Text.StringBuilder text, int len);

    public static int Companion() { using var f = new Peer(); Application.Run(f); return 0; }
    public static int Run()
    {
        var output = Path.GetFullPath("artifacts/windows");
        Directory.CreateDirectory(output);
        Data.Root = Path.Combine(output, "isolated");
        var report = Path.Combine(output, "result.txt"); File.WriteAllText(report, "");
        void Expect(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            File.AppendAllText(report, "PASS " + name + "\n");
        }
        var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        if (Path.GetFileNameWithoutExtension(psi.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            psi.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "desktoppet.dll"));
        psi.ArgumentList.Add("--window-peer");
        using var child = Process.Start(psi)!;
        nint h = 0;
        nint PeerMessage(int msg)
        {
            GetWindowThreadProcessId(h, out uint pid);
            if (pid != child.Id || child.HasExited) throw new InvalidOperationException("Peer no longer running");
            return SendMessage(h, msg, 0, 0);
        }
        try
        {
            WindowFace? found = null;
            for (int j = 0; j < 80 && found == null; j++)
            {
                Thread.Sleep(50);
                foreach (var w in Terrain.Windows()) if (w.Owner == child.Id && w.CanStand) { found = w; break; }
            }
            if (found is not { } face) throw new InvalidOperationException("No test window");
            h = face.Id;
            // The host owns the foreground grant; raise the test surface from
            // here before showing either non-activating pet layer.
            SetWindowPos(h, -1, 0, 0, 0, 0, 0x13);
            var box = face.Bounds;
            var center = new Point(box.Left + box.Width / 2, box.Bottom - 32);
            using var lib = new Library(Path.Combine(AppContext.BaseDirectory, "Pets"));
            using var host = new Desktop(lib, new Profile { Locked = true, X = center.X, Y = center.Y, HideFull = false, ExploreMode = 1 });
            var s = host.World;
            var ring = new Item { Template = "pointer_enter", Icon = "ring", Label = T("ring"), Rounds = 3 };
            var ball = new Item { Template = "throw_return", Icon = "star", Label = T("star"), Rounds = 3 };
            int baseline = 0, i = 0; bool complete = false;
            Point saved = default;
            void Probe(Point point, bool inside, string name)
            {
                nint target = WindowFromPoint(point);
                if (target != h && !host.OwnsInput(target))
                {
                    var cn = new System.Text.StringBuilder(128); GetClassName(target, cn, 128);
                    GetWindowThreadProcessId(target, out var pid);
                    var all = Terrain.Windows();
                    File.AppendAllText(report, $"class={cn}, same={pid == Environment.ProcessId}, child={pid == child.Id}, style={GetWindowLong(h, -20):X}, box={box}, current={all.Find(w => w.Id == h)}, peerRank={all.FindIndex(w => w.Id == h)} targetRank={all.FindIndex(w => w.Id == target)}\n");
                }
                // Dispatch the lower-window sequence only if Windows would route it
                // there. The positive control must increment the real counter.
                if (target == h)
                {
                    foreach (var m in new[] { 0x201, 0x202, 0x203, 0x202, 0x204, 0x205, 0x207, 0x208, 0x7b }) PeerMessage(m);
                }
                Expect(inside ? host.OwnsInput(target) : target == h, name + " " + point + " target=" + (target == h ? "peer" : host.OwnsInput(target) ? "pet" : "other"));
                if (!inside) baseline += 9;
                Expect(PeerMessage(Counter) == baseline, "peer event count " + baseline);
            }
            using var timer = new System.Windows.Forms.Timer { Interval = 200 };
            host.Shown += (_, _) => timer.Start();
            timer.Tick += (_, _) =>
            {
                try
                {
                    switch (++i)
                    {
                        case 1:
                            Probe(new(center.X - 145, center.Y - 105), false, "baseline");
                            var leftmost = s.Pet.Runs(s.Current.Frame[0]).MinBy(row => row.Left);
                            var halo = Point.Round(s.Current.At(leftmost.Left, leftmost.Y));
                            halo.X -= 13;
                            Probe(halo, true, "expanded body padding");
                            Expect(host.CursorAt(halo) == s.Pet.Cursor.Handle(host.DeviceDpi, false), "pet badge over clickable padding");
                            s.User.PetCursor = false;
                            Expect(host.CursorAt(halo) == Cursors.Default.Handle, "pointer preference disabled");
                            s.User.PetCursor = true;
                            s.Care.Change(-43, -16, -51);
                            var status = s.StatusBadges().First();
                            s.Step(s.Now + .02, .02f, status.Center);
                            s.Step(s.Now + .2, .02f, status.Center);
                            host.RenderLayers();
                            Probe(status.Center, false, "care icon is click-through");
                            var tip = s.StatusTip(status);
                            Expect(!tip.IsEmpty, "care tooltip appears without clicking");
                            Probe(new(tip.Left + 20, tip.Top + 20), false, "care tooltip is click-through");
                            s.Care.Change(43, 16, 51);
                            s.Play(ring); break;
                        case 2:
                            Expect(s.Busy, "active round");
                            saved = new(s.PlayArea.Left + 15, s.PlayArea.Top + 15);
                            Probe(saved, true, "empty corner at launch");
                            Expect(host.CursorAt(saved) == Cursors.Default.Handle, "no false highlight on protected blank");
                            Probe(new(center.X - 220, center.Y - 55), false, "outside");
                            break;
                        case 6:
                            Probe(Point.Round(s.Toy), true, "ring center");
                            Probe(new((int)s.Toy.X + 31, (int)s.Toy.Y), true, "ring rim");
                            var expandedRim = new Point((int)s.Toy.X + 43, (int)s.Toy.Y);
                            Probe(expandedRim, true, "extra ring margin");
                            Expect(host.CursorAt(expandedRim) == s.Pet.Cursor.Handle(host.DeviceDpi, false), "ring margin shows interactive badge");
                            saved = Point.Round(s.Toy);
                            s.Press(saved); break;
                        case 7:
                            Probe(saved, true, "between rings"); s.Cancel(); break;
                        case 8:
                            Probe(saved, false, "cleanup");
                            s.Play(ball);
                            Expect(!s.Busy, "position lock prevents fetching");
                            s.User.Locked = false; s.Play(ball); break;
                        case 9:
                            var edge = new Point((int)s.Toy.X - 43, (int)s.Toy.Y);
                            Probe(edge, true, "outside drawn toy within grab radius");
                            Expect(host.CursorAt(edge) == s.Pet.Cursor.Handle(host.DeviceDpi, false), "pickup badge");
                            s.Press(edge);
                            Expect(s.Picking && host.CursorAt(edge) == s.Pet.Cursor.Handle(host.DeviceDpi, true), "pressed badge during drag");
                            s.Release(Point.Round(s.Toy), false); break;
                        case 11:
                            Probe(new(center.X - 330, center.Y - 76), false, "throw leaves desktop usable");
                            Expect(host.CursorAt(Point.Round(s.Toy)) == Cursors.Default.Handle, "no pickup badge while returning");
                            s.Cancel(); s.User.Locked = true;
                            s.X = center.X; s.Y = center.Y; s.ReconcileSettings();
                            s.Offer(new Item { Icon = "sugar", Roast = "toasted" }); break;
                        case 12:
                            Probe(Point.Round(s.Grill), true, "roasting grill");
                            Probe(new(center.X - 220, center.Y - 80), false, "food leaves desktop usable");
                            host.ToggleThrough(); break;
                        case 13:
                            Probe(Point.Round(s.Current.At(78, 135)), false, "through");
                            Expect(host.CursorAt(Point.Round(s.Current.Mouth)) == Cursors.Default.Handle, "no badge in through mode");
                            host.ToggleThrough(); host.ToggleLock();
                            s.X = center.X; s.Y = s.Desk.Bottom; s.Air = false;
                            s.Press(new(center.X, s.Desk.Bottom - 60));
                            var point = new Point(center.X, box.Top - 60);
                            s.Map.Scan(s.Desk, s.User.Size);
                            s.Pull(point); s.Step(s.Now + .16, .016f, point); s.Release(point, false);
                            Expect(s.Support?.Face.Id == h, "snap to external test window");
                            s.Command("sit"); break;
                        case 18:
                            Expect(s.Sitting, "sat on peer");
                            Probe(new((int)s.X, (int)s.Y + 12), false, "title bar below seat");
                            PeerMessage(MoveWindow); break;
                        case 21:
                            Expect(s.Support?.Face.Id == h && Math.Abs(s.Y - box.Top - 33) < 3 && Math.Abs(s.X - center.X - 42) < 3, "follow external window");
                            PeerMessage(Shrink); break;
                        case 24:
                            Expect(!s.HasWindow, "detach on minimize"); complete = true; timer.Stop(); host.Close(); break;
                    }
                }
                catch (Exception ex) { File.AppendAllText(report, ex.ToString()); timer.Stop(); host.Close(); }
            };
            Application.Run(host);
            if (!complete) return 2;
            File.AppendAllText(report, "OK\n"); return 0;
        }
        catch (Exception ex) { File.AppendAllText(report, ex.ToString()); return 2; }
        finally { if (h != 0 && !child.HasExited) PeerMessage(Finish); }
    }
}
