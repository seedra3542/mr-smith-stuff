using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    public partial class MainWindow : Window, IPet
    {
        // window is 260x260; his feet sit at (130,236) inside it, leaving room above for the menu
        const double W = 260, H = 260, FeetX = 130, FeetY = 236, PxPerUnit = 16, TiltDeg = 26;

        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        readonly Smith smith = new Smith();
        readonly Model3DGroup scene = new Model3DGroup();
        readonly Random rng = new Random();
        readonly Dictionary<string, (Item item, Model3D obj)> worn = new Dictionary<string, (Item, Model3D)>();
        readonly List<Ball> balls = new List<Ball>();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double lastTime;

        class Ball { public Node N; public double T; public bool Hit; }
        class Drag { public double SX, SY, PX, PY; public bool Moved; }

        // pet state (X,Y = feet position on screen in DIPs; Hop = height above ground)
        double px, py, hop, hopV, face, t, modeT = 2, reactT, bubbleT;
        string mode = "idle", reactName;
        Point? target;
        Drag drag;
        bool menuOpen;
        Rect wa = SystemParameters.WorkArea;

        public MainWindow()
        {
            InitializeComponent();
            SetupScene();
            px = wa.Left + wa.Width / 2; py = wa.Bottom - 40;
            Surface.MouseLeftButtonDown += OnDown;
            Surface.MouseLeftButtonUp += OnUp;
            Surface.MouseRightButtonDown += (s, e) => { SetMenu(!menuOpen); };
            CompositionTarget.Rendering += (s, e) => Tick();
            Move();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            // keep out of Alt-Tab and never steal keyboard focus from whatever you are working in
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80 | 0x08000000);
        }

        // ---------- scene: orthographic camera tilted down so face and body both show
        void SetupScene()
        {
            double tilt = TiltDeg * Math.PI / 180;
            var target = new Point3D(0, (FeetY - H / 2) / PxPerUnit / Math.Cos(tilt), 0);
            var dir = new Vector3D(0, Math.Sin(tilt), Math.Cos(tilt));
            View.Camera = new OrthographicCamera(target + dir * 30, -dir, new Vector3D(0, 1, 0), W / PxPerUnit);

            scene.Children.Add(new AmbientLight(Color.FromRgb(0x88, 0x88, 0x88)));
            scene.Children.Add(new DirectionalLight(Color.FromRgb(0xB8, 0xB8, 0xB8), new Vector3D(0.35, -0.8, -0.6)));
            var shadow = Geo.Disc(Color.FromArgb(70, 0, 0, 0), 1.2, 14);
            shadow.Transform = new TranslateTransform3D(0, 0.02, 0);
            scene.Children.Add(shadow);
            scene.Children.Add(smith.Root.Group);
            View.Children.Add(new ModelVisual3D { Content = scene });
        }

        // ---------- IPet (used by items)
        public void React(string name, double seconds = 0.7) { reactName = name; reactT = seconds; }
        public void Say(string text, double seconds = 1.8) { BubbleText.Text = text; bubbleT = seconds; }
        public void ThrowBall()
        {
            var n = new Node(6, 9, 3);
            n.Add(Geo.Ball(0xe63946, 0.4, 0.4, 0.4, Matrix3D.Identity));
            scene.Children.Add(n.Group);
            balls.Add(new Ball { N = n });
            Say("Huh?", 0.6);
        }

        // ---------- items + menu
        void ToggleItem(Item it)
        {
            var slot = it.Slot == "eyes" ? smith.EyesSlot : smith.HeadSlot;
            foreach (var kv in new List<KeyValuePair<string, (Item item, Model3D obj)>>(worn))
            {
                if (kv.Key == it.Id || kv.Value.item.Exclusive == it.Exclusive)
                {
                    slot.Group.Children.Remove(kv.Value.obj);
                    worn.Remove(kv.Key);
                    if (kv.Key == it.Id) return;
                }
            }
            var obj = it.Build();
            slot.Add(obj);
            worn[it.Id] = (it, obj);
            if (it.Say != null) Say(it.Say);
        }

        void BuildMenu()
        {
            MenuStack.Children.Clear();
            AddSection("Wear", true);
            AddSection("Mess with him", false);
            var quit = MakeButton("✖ Quit", false);
            quit.Background = new SolidColorBrush(Color.FromRgb(0x5A, 0x2A, 0x2A));
            quit.Margin = new Thickness(2, 6, 2, 0);
            quit.HorizontalAlignment = HorizontalAlignment.Left;
            quit.Width = 70;
            quit.Click += (s, e) => Application.Current.Shutdown();
            MenuStack.Children.Add(quit);
        }

        void AddSection(string title, bool wear)
        {
            MenuStack.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0xA6)), Margin = new Thickness(4, 4, 0, 2) });
            var row = new WrapPanel();
            foreach (var it in Items.All)
            {
                if (it.Wear != wear) continue;
                var item = it;
                var b = MakeButton(item.Name, worn.ContainsKey(item.Id));
                b.Click += (s, e) =>
                {
                    if (item.Wear) ToggleItem(item); else { item.Run(this); SetMenu(false); }
                    if (menuOpen) BuildMenu();
                };
                row.Children.Add(b);
            }
            MenuStack.Children.Add(row);
        }

        Button MakeButton(string text, bool on)
        {
            return new Button
            {
                Style = (Style)FindResource("MenuBtn"), Width = 74, Margin = new Thickness(2),
                Tag = on ? "on" : null,
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 10 }
            };
        }

        void SetMenu(bool open)
        {
            menuOpen = open;
            MenuPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (open) BuildMenu();
        }

        // ---------- input: drag = pick him up, click = menu, right-click = menu too
        static Point Cursor() { POINT p; GetCursorPos(out p); var src = PresentationSource.FromVisual(Application.Current.MainWindow); var m = src.CompositionTarget.TransformFromDevice; return m.Transform(new Point(p.X, p.Y)); }

        void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (menuOpen && MenuPanel.IsMouseOver) return;
            var c = Cursor();
            drag = new Drag { SX = c.X, SY = c.Y, PX = px, PY = py };
            Surface.CaptureMouse();
        }

        void OnUp(object sender, MouseButtonEventArgs e)
        {
            if (drag == null) return;
            Surface.ReleaseMouseCapture();
            if (drag.Moved) { mode = "idle"; modeT = 1.5; hopV = 6; hop = 0.01; Say("Put me down!", 1.2); }
            else SetMenu(!menuOpen);
            drag = null;
        }

        // ---------- behaviour
        void PickTarget()
        {
            target = new Point(wa.Left + 80 + rng.NextDouble() * (wa.Width - 160), wa.Top + 160 + rng.NextDouble() * (wa.Height - 200));
        }

        void Behave(double dt)
        {
            if (drag != null)
            {
                var c = Cursor(); double dx = c.X - drag.SX, dy = c.Y - drag.SY;
                if (!drag.Moved && Math.Sqrt(dx * dx + dy * dy) > 4) { drag.Moved = true; mode = "held"; SetMenu(false); Say("Whoa!"); }
                if (drag.Moved) { px = drag.PX + dx; py = drag.PY + dy; hop = 0; }
                return;
            }
            if (reactT > 0) { reactT -= dt; if (reactT <= 0) reactName = null; }
            if (hop > 0 || hopV > 0) { hopV -= 30 * dt; hop += hopV * dt; if (hop <= 0) { hop = 0; hopV = 0; } }
            modeT -= dt;
            if (mode == "idle" && modeT <= 0 && !menuOpen) { mode = "walk"; PickTarget(); }
            if (mode == "walk")
            {
                if (menuOpen) { mode = "idle"; modeT = 1; return; }
                double dx = target.Value.X - px, dy = target.Value.Y - py, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 4) { mode = "idle"; modeT = 2 + rng.NextDouble() * 4; }
                else { px += dx / d * 60 * dt; py += dy / d * 60 * dt; face = dx > 0 ? 40 : -40; }
            }
        }

        // ---------- animation
        void Animate(double dt)
        {
            t += dt;
            var s = smith;
            bool walking = mode == "walk", held = mode == "held";
            double w = t * 10, deg = 180 / Math.PI;
            s.Root.RY.Angle += (face - s.Root.RY.Angle) * Math.Min(1, dt * 8);

            double bob = walking ? Math.Abs(Math.Sin(w)) * 0.25 : Math.Sin(t * 2) * 0.05;
            s.Body.Pos.OffsetY = bob;
            s.Head.Pos.OffsetY = 3.3 + bob;
            s.ArmL.Pos.OffsetY = s.ArmR.Pos.OffsetY = 1.95 + bob;
            s.Torso.RZ.Angle = walking ? Math.Sin(w) * 0.06 * deg : 0;
            s.LegL.RX.Angle = (held ? Math.Sin(t * 14) * 0.5 : walking ? Math.Sin(w) * 0.7 : 0) * deg;
            s.LegR.RX.Angle = (held ? -Math.Sin(t * 14) * 0.5 : walking ? -Math.Sin(w) * 0.7 : 0) * deg;
            s.ArmL.RX.Angle = (held ? -2.4 : walking ? -Math.Sin(w) * 0.6 : Math.Sin(t * 2) * 0.05) * deg;
            s.ArmR.RX.Angle = (held ? -2.4 : walking ? Math.Sin(w) * 0.6 : -Math.Sin(t * 2) * 0.05) * deg;
            s.Head.RZ.Angle = held ? Math.Sin(t * 6) * 0.15 * deg : 0;
            s.Eyes.Scale.ScaleY = (t % 4) < 0.12 ? 0.1 : 1;   // blink

            double sq = 1, shake = 0;
            if (reactName == "squish") sq = 1 - Math.Sin((1 - reactT / 0.7) * Math.PI) * 0.35;
            if (reactName == "giggle") shake = Math.Sin(t * 40) * 0.12;
            if (reactName == "bonk") { sq = 1 - Math.Sin((1 - reactT / 0.7) * Math.PI) * 0.25; shake = Math.Sin(t * 30) * 0.15; }
            double xz = 1 / Math.Sqrt(sq);
            s.Root.Scale.ScaleX = xz; s.Root.Scale.ScaleY = sq; s.Root.Scale.ScaleZ = xz;
            s.Root.RZ.Angle = shake * deg;
            s.Root.Pos.OffsetY = hop * 0.4;

            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i]; b.T += dt;
                if (!b.Hit)
                {
                    double k = Math.Min(1, b.T / 0.6);
                    b.N.Pos.OffsetX = 6 * (1 - k); b.N.Pos.OffsetY = 9 - 5.7 * k; b.N.Pos.OffsetZ = 3 * (1 - k) + 0.8 * k;
                    if (k >= 1) { b.Hit = true; b.T = 0; React("bonk"); Say("Ow!"); }
                }
                else
                {
                    b.N.Pos.OffsetX -= dt * 5;
                    b.N.Pos.OffsetY = 3.3 + Math.Abs(Math.Cos(b.T * 6)) * Math.Max(0, 2 - b.T * 3);
                    if (b.T > 0.9) { scene.Children.Remove(b.N.Group); balls.RemoveAt(i); }
                }
            }
        }

        void Move()
        {
            px = Math.Min(wa.Right - 40, Math.Max(wa.Left + 40, px));
            py = Math.Min(wa.Bottom - 10, Math.Max(wa.Top + 150, py));
            Left = px - FeetX; Top = py - FeetY;
        }

        void Tick()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(0.05, now - lastTime); lastTime = now;
            Behave(dt);
            Animate(dt);
            Move();
            if (bubbleT > 0) bubbleT -= dt;
            Bubble.Opacity = bubbleT > 0 ? 1 : 0;
        }
    }
}
