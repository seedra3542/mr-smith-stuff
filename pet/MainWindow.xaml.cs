using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    public partial class MainWindow : Window
    {
        // window is 300x300; his feet sit at (150,276) inside it, leaving room above for the menu
        const double W = 300, H = 300, FeetX = 150, FeetY = 276, TiltDeg = 26;

        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        readonly Smith smith = new Smith();
        readonly Model3DGroup scene = new Model3DGroup();
        readonly Random rng = new Random();
        readonly Settings S = Settings.Load();
        readonly Dictionary<string, KeyValuePair<Item, Model3D>> worn = new Dictionary<string, KeyValuePair<Item, Model3D>>();
        readonly Dictionary<string, Model3DGroup> props = new Dictionary<string, Model3DGroup>();
        readonly Dictionary<string, double> propT = new Dictionary<string, double>();
        readonly List<Ball> balls = new List<Ball>();
        readonly List<Particle> parts = new List<Particle>();
        readonly List<Fx> fx = new List<Fx>();
        readonly List<Bug> bugs = new List<Bug>();
        readonly List<Node> stars = new List<Node>();
        readonly List<KeyValuePair<double, Action>> later = new List<KeyValuePair<double, Action>>();
        readonly Queue<Tuple<string, double, bool>> sayQueue = new Queue<Tuple<string, double, bool>>();
        readonly Stopwatch clock = Stopwatch.StartNew();
        OrthographicCamera cam;
        IntPtr hwnd;
        double lastTime, now;

        class Ball { public Node N; public double T; public bool Hit; }
        class Drag { public double SX, SY, PX, PY; public bool Moved; }
        class Particle { public Node N; public double VX, VY, VZ, G, Life; }
        class Fx { public Node N; public double T, Dur; public bool Hit; public Action<Fx> Upd; }
        class Bug { public Node N; public double X, Z, VX, VZ, DeadT; public bool Dead; }

        // pet state: px,py = feet position on screen (DIPs); hop = height above ground
        double ppu, px, py, hop, hopV, face, t, modeT = 2, actT, reactT, bubbleT, sizeCur = 1, sizeTarget = 1, sizeT;
        double emitT, zzzT, noteT, waterT, pieT, rocketV, rocketY0, perchX, perchWait;
        int rocketPhase;
        string mode = "idle", reactName;
        Point? target;
        Drag drag;
        bool menuOpen, follow, perch, perchMoving, quizPage;
        Rect wa = SystemParameters.WorkArea;
        Model3D pie;

        public MainWindow()
        {
            InitializeComponent();
            ppu = Math.Max(10, Math.Min(20, S.Size));
            SetupScene();
            px = wa.Left + wa.Width / 2; py = wa.Bottom - 40;
            foreach (var id in S.Worn.ToList()) { var it = Items.All.FirstOrDefault(i => i.Id == id && i.Wear); if (it != null) ToggleItem(it, true, false); }
            Surface.MouseLeftButtonDown += OnDown;
            Surface.MouseLeftButtonUp += OnUp;
            Surface.MouseRightButtonDown += (s, e) => { SetMenu(!menuOpen); };
            CompositionTarget.Rendering += (s, e) => Tick();
            Move();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            hwnd = new WindowInteropHelper(this).Handle;
            // keep out of Alt-Tab and never steal keyboard focus from whatever you are working in
            SetWindowLong(hwnd, -20, GetWindowLong(hwnd, -20) | 0x80 | 0x08000000);
        }

        // ================= scene
        void SetupScene()
        {
            cam = new OrthographicCamera();
            View.Camera = cam;
            UpdateCamera();
            scene.Children.Add(new AmbientLight(Color.FromRgb(0x88, 0x88, 0x88)));
            scene.Children.Add(new DirectionalLight(Color.FromRgb(0xB8, 0xB8, 0xB8), new Vector3D(0.35, -0.8, -0.6)));
            var shadow = Geo.Disc(Color.FromArgb(70, 0, 0, 0), 1.2, 14);
            shadow.Transform = new TranslateTransform3D(0, 0.02, 0);
            scene.Children.Add(shadow);
            scene.Children.Add(smith.Root.Group);
            View.Children.Add(new ModelVisual3D { Content = scene });
        }

        void UpdateCamera()
        {
            double tilt = TiltDeg * Math.PI / 180;
            var tg = new Point3D(0, (FeetY - H / 2) / ppu / Math.Cos(tilt), 0);
            var dir = new Vector3D(0, Math.Sin(tilt), Math.Cos(tilt));
            cam.Position = tg + dir * 30; cam.LookDirection = -dir; cam.UpDirection = new Vector3D(0, 1, 0); cam.Width = W / ppu;
        }

        // ================= speech
        public void Say(string text, double seconds = 1.8, bool mono = false) { sayQueue.Clear(); Show(text, seconds, mono); }
        void Show(string text, double seconds, bool mono)
        {
            BubbleText.Text = text; bubbleT = seconds;
            BubbleText.FontFamily = mono ? new FontFamily("Consolas") : new FontFamily("Segoe UI");
        }
        public void SayLines(string[] lines, double each = 2.2, bool mono = false)
        {
            sayQueue.Clear();
            foreach (var l in lines) sayQueue.Enqueue(Tuple.Create(l, each, mono));
        }
        void Later(double secs, Action a) { later.Add(new KeyValuePair<double, Action>(now + secs, a)); }
        void Beep(string kind)
        {
            if (S.Mute) return;
            try { (kind == "bad" ? System.Media.SystemSounds.Hand : kind == "bell" ? System.Media.SystemSounds.Exclamation : System.Media.SystemSounds.Asterisk).Play(); } catch { }
        }

        // ================= public actions (used by Items)
        public void React(string name, double seconds = 0.7) { reactName = name; reactT = seconds; }
        public void Act(string m, double secs)
        {
            perch = false; EndPomodoroModeOnly(); ClearStars();
            mode = m; actT = secs;
            if (m == "sleep") zzzT = 0; if (m == "dance") noteT = 0;
        }
        public void Stand() { perch = false; follow = false; ClearStars(); mode = "idle"; modeT = 1; Say("Ahh, that's better."); }
        public void Jump() { hopV = 11; hop = 0.01; }
        public void ThrowBall()
        {
            var n = new Node(6, 9, 3);
            n.Add(Geo.Ball(0xe63946, 0.4, 0.4, 0.4, Matrix3D.Identity));
            scene.Children.Add(n.Group); balls.Add(new Ball { N = n }); Say("Huh?", 0.6);
        }
        public void Confetti()
        {
            int[] cols = { 0xff5ea8, 0xffd23f, 0x4aa8ff, 0x7cff7a, 0xb07cff, 0xff8a1f };
            for (int i = 0; i < 45; i++)
                Emit(cols[rng.Next(cols.Length)], 0.2, new Point3D(Rnd(-1.2, 1.2), 6.5, Rnd(-0.5, 0.8)), new Vector3D(Rnd(-3, 3), Rnd(0.5, 4), Rnd(-1, 1)), 6, 2.2);
        }
        public void Fish()
        {
            var n = new Node(); n.Add(Props.Make("fish")); scene.Children.Add(n.Group);
            fx.Add(new Fx { N = n, Dur = 0.9, Upd = f =>
            {
                double k = f.T / f.Dur; Point3D a = new Point3D(-4.5, 5.5, 1.8), b = new Point3D(0.2, 3.1, 1.8), c = new Point3D(4.5, 6, 1.5);
                Point3D p = k < 0.45 ? Lerp(a, b, k / 0.45) : Lerp(b, c, (k - 0.45) / 0.55);
                f.N.Pos.OffsetX = p.X; f.N.Pos.OffsetY = p.Y; f.N.Pos.OffsetZ = p.Z; f.N.RZ.Angle = k * 700;
                if (!f.Hit && k >= 0.45) { f.Hit = true; React("bonk"); Say("Slapped with a fish!"); Beep("ok"); }
            } });
        }
        public void Water() { waterT = 1.6; Say("Hey! Cold!", 1.6); React("giggle", 1.6); }
        public void Spin() { Act("spin", 1.4); }
        public void Rocket() { Act("rocket", double.PositiveInfinity); rocketPhase = 1; rocketY0 = py; rocketV = 0; Say("3... 2... 1...", 0.8); }
        public void Pie()
        {
            if (pie != null) smith.Head.Group.Children.Remove(pie);
            pie = Props.Make("cream"); smith.Head.Add(pie); pieT = 4.5; React("squish"); Say("Blegh!", 2);
        }
        public void Whoopee()
        {
            Say("*pfffffft*", 1.6); React("giggle", 1.2);
            for (int i = 0; i < 12; i++) Emit(0x9bbf5a, 0.35, new Point3D(Rnd(-0.3, 0.3), 0.8, -0.8), new Vector3D(Rnd(-1.5, 1.5), Rnd(0, 1.5), Rnd(-2.5, -0.5)), -0.5, 1.3);
        }
        public void Resize(double factor, double secs) { sizeTarget = factor; sizeT = secs; }
        public void Eat()
        {
            Act("eat", 3.2); Say("Nom nom 🍪", 2.5);
            for (int i = 0; i < 8; i++) Emit(0x8b5a2b, 0.15, new Point3D(Rnd(-0.3, 0.3), 2.6, 1.0), new Vector3D(Rnd(-1, 1), Rnd(0, 2), Rnd(0, 1)), 8, 1);
        }
        public bool IsFollow { get { return follow; } }
        public bool IsPerch { get { return perch; } }
        public void ToggleFollow()
        {
            follow = !follow;
            if (follow) { perch = false; if (mode == "perch") mode = "idle"; Say("I'll follow you!"); } else Say("Okay, staying.");
        }
        public void TogglePerch()
        {
            if (perch) { perch = false; mode = "idle"; modeT = 1; Say("Down I go."); return; }
            perch = true; follow = false; mode = "perch"; perchMoving = false; perchWait = 0.5; Say("Up here!");
        }

        // ---- props
        public bool HasProp(string id) { return props.ContainsKey(id); }
        public void ToggleProp(string id, double secs = double.PositiveInfinity)
        {
            if (props.ContainsKey(id)) { scene.Children.Remove(props[id]); props.Remove(id); propT.Remove(id); return; }
            var g = Props.Make(id); scene.Children.Add(g); props[id] = g; propT[id] = secs;
        }
        void TempProp(string id, double secs) { if (HasProp(id)) ToggleProp(id); ToggleProp(id, secs); }

        // ---- teacher stuff
        public void Lesson()
        {
            if (!HasProp("board")) ToggleProp("board");
            var l = Quiz.Lessons[rng.Next(Quiz.Lessons.Length)];
            SayLines(l, 2.6, true);
            Act("sit", 0); mode = "idle"; Jump();
        }
        public void Joke() { Say(Quiz.Jokes[rng.Next(Quiz.Jokes.Length)], 5); React("giggle", 1); }
        public void CompileGag()
        {
            Say("> Compiling...", 1.8, true); Act("type", 2.2);
            Later(2.0, () =>
            {
                if (rng.NextDouble() < 0.65) { Say("Build succeeded. 0 errors 🎉", 2.5, true); Confetti(); Jump(); Beep("ok"); }
                else { Say("Segmentation fault (core dumped)", 2.5, true); Spin(); Beep("bad"); }
            });
        }
        public void Grade()
        {
            TempProp("papers", 20); Act("grade", 20);
            string[] g = { "B+, nice work.", "See me after class.", "Plagiarism? ...This is mine.", "A! Finally.", "Where's your name?" };
            SayLines(g.OrderBy(x => rng.Next()).Take(4).ToArray(), 3);
        }
        public void LaptopMode()
        {
            TempProp("laptop", 20); Act("type", 20);
            SayLines(new[] { "> print(\"Hello, World!\")", "Hello, World!", "Works first try. Suspicious." }, 3, true);
        }
        public void RubberDuck()
        {
            ToggleProp("duck");
            if (HasProp("duck")) Say("Rubber duck, let me explain my code to you...", 3.5);
        }

        // ---- bug hunt
        public void BugHunt()
        {
            ClearBugs();
            for (int i = 0; i < 3; i++)
            {
                var n = Props.Bug(); scene.Children.Add(n.Group);
                double ang = rng.NextDouble() * Math.PI * 2;
                bugs.Add(new Bug { N = n, X = Rnd(-6, 6), Z = Rnd(-2.5, 2.5), VX = Math.Cos(ang) * 1.8, VZ = Math.Sin(ang) * 1.2 });
            }
            Say("A bug in my code! Squash them!", 3);
        }
        void ClearBugs() { foreach (var b in bugs) scene.Children.Remove(b.N.Group); bugs.Clear(); }
        bool TrySquash(Point p)
        {
            double sin = Math.Sin(TiltDeg * Math.PI / 180);
            foreach (var b in bugs)
            {
                if (b.Dead) continue;
                double sx = W / 2 + b.X * ppu, sy = FeetY + b.Z * sin * ppu - 4;
                if (Math.Abs(p.X - sx) < 16 && Math.Abs(p.Y - sy) < 14)
                {
                    b.Dead = true; b.N.Scale.ScaleY = 0.15; Beep("ok");
                    if (bugs.All(x => x.Dead)) { Say("All bugs fixed! 🐛✔", 3); Confetti(); Act("dance", 3); }
                    else Say("Gotcha!", 1);
                    return true;
                }
            }
            return false;
        }

        // ---- pomodoro
        string pomoPhase = ""; double pomoEnd; int pomoMinShown;
        public void StartPomodoro()
        {
            pomoPhase = "focus"; pomoEnd = now + 25 * 60; pomoMinShown = 25;
            Act("type", double.PositiveInfinity); pomoPhase = "focus";
            Say("Focus time: 25 min. Let's code.", 3);
        }
        public void StopPomodoro() { if (pomoPhase != "") Say("Timer stopped."); pomoPhase = ""; if (mode == "type" || mode == "sit") { mode = "idle"; modeT = 1; } }
        void EndPomodoroModeOnly() { /* a manual action does not cancel the timer itself */ }
        void TickPomodoro()
        {
            if (pomoPhase == "") return;
            double left = pomoEnd - now;
            if (left <= 0)
            {
                Beep("bell");
                if (pomoPhase == "focus") { pomoPhase = "break"; pomoEnd = now + 5 * 60; pomoMinShown = 5; Act("dance", 3); pomoPhase = "break"; Say("🔔 Time's up! 5 minute break.", 4); Later(3.2, () => { if (pomoPhase == "break") Act("sit", double.PositiveInfinity); }); }
                else { pomoPhase = ""; mode = "idle"; modeT = 1; Say("Break over! Great job today.", 4); }
                return;
            }
            int min = (int)Math.Ceiling(left / 60);
            if (min != pomoMinShown && min > 0) { pomoMinShown = min; if (!menuOpen && sayQueue.Count == 0) Say("⏱ " + min + " min left", 1.5); }
        }

        // ================= items
        Node SlotNode(string slot)
        {
            switch (slot)
            {
                case "eyes": return smith.EyesSlot;
                case "neck": return smith.NeckSlot;
                case "back": return smith.BackSlot;
                case "hand": return smith.HandSlot;
                case "face": return smith.FaceSlot;
                default: return smith.HeadSlot;
            }
        }

        void ToggleItem(Item it, bool quiet = false, bool save = true)
        {
            var slot = SlotNode(it.Slot);
            bool removedSelf = false;
            foreach (var kv in worn.ToList())
                if (kv.Key == it.Id || kv.Value.Key.Slot == it.Slot)
                {
                    SlotNode(kv.Value.Key.Slot).Group.Children.Remove(kv.Value.Value);
                    worn.Remove(kv.Key);
                    if (kv.Key == it.Id) removedSelf = true;
                }
            if (!removedSelf)
            {
                var obj = it.Build(); slot.Add(obj);
                worn[it.Id] = new KeyValuePair<Item, Model3D>(it, obj);
                if (!quiet && it.Say != null) Say(it.Say);
            }
            if (save) { S.Worn = worn.Keys.ToList(); S.Save(); }
        }

        void ClearWorn()
        {
            foreach (var kv in worn.ToList()) SlotNode(kv.Value.Key.Slot).Group.Children.Remove(kv.Value.Value);
            worn.Clear();
        }

        void ApplyPreset(string[] ids)
        {
            ClearWorn();
            foreach (var id in ids) { var it = Items.All.First(i => i.Id == id); ToggleItem(it, true, false); }
            S.Worn = worn.Keys.ToList(); S.Save();
            Say("New look!"); React("giggle", 0.8);
        }

        // ================= menu
        string tab = "wear";
        static readonly string[][] Tabs = { new[] { "wear", "👕", "Wear" }, new[] { "mess", "🎯", "Mess with him" }, new[] { "act", "🎭", "Actions" }, new[] { "teach", "🎓", "Teach" }, new[] { "set", "⚙", "Settings" } };

        void SetMenu(bool open)
        {
            menuOpen = open;
            if (!open) quizPage = false;
            MenuPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (open) BuildMenu();
        }

        Button MakeButton(string text, bool on, double width = 84)
        {
            return new Button
            {
                Style = (Style)FindResource("MenuBtn"), Width = width, Margin = new Thickness(2),
                Tag = on ? "on" : null,
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 10 }
            };
        }

        void BuildMenu()
        {
            MenuStack.Children.Clear();
            if (quizPage) { BuildQuizPage(); return; }
            var bar = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var tb in Tabs)
            {
                string id = tb[0];
                var b = new Button { Style = (Style)FindResource("MenuBtn"), Width = 52, Margin = new Thickness(2), Tag = id == tab ? "on" : null, ToolTip = tb[2], Content = new TextBlock { Text = tb[1], FontSize = 14 } };
                b.Click += (s, e) => { tab = id; BuildMenu(); };
                bar.Children.Add(b);
            }
            MenuStack.Children.Add(bar);
            var content = new WrapPanel();
            if (tab == "wear")
            {
                foreach (var pr in Items.Presets)
                {
                    var ids = pr.Value; var b = MakeButton(pr.Key, false, 62); b.Click += (s, e) => { ApplyPreset(ids); BuildMenu(); }; content.Children.Add(b);
                }
                var clr = MakeButton("🧹 Clear", false, 62); clr.Click += (s, e) => { ClearWorn(); S.Worn = new List<string>(); S.Save(); BuildMenu(); }; content.Children.Add(clr);
            }
            if (tab == "set") BuildSettings(content);
            else foreach (var it in Items.All.Where(i => i.Tab == tab)) content.Children.Add(ItemButton(it));
            MenuStack.Children.Add(new ScrollViewer { Content = content, MaxHeight = 142, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }

        Button ItemButton(Item it)
        {
            bool on = it.Wear ? worn.ContainsKey(it.Id) : (it.IsOn != null && it.IsOn(this));
            var b = MakeButton(it.Name, on);
            b.Click += (s, e) =>
            {
                if (it.Wear) ToggleItem(it);
                else { it.Run(this); if (!it.KeepMenu) SetMenu(false); }
                if (menuOpen) BuildMenu();
            };
            return b;
        }

        void BuildSettings(Panel content)
        {
            Action<string, Action> add = (label, act) => { var b = MakeButton(label, false); b.Click += (s, e) => { act(); S.Save(); if (menuOpen) BuildMenu(); }; content.Children.Add(b); };
            add("➖ Smaller", () => { ppu = Math.Max(10, ppu - 2); UpdateCamera(); S.Size = ppu; });
            add("➕ Bigger", () => { ppu = Math.Min(20, ppu + 2); UpdateCamera(); S.Size = ppu; });
            add(S.Wander ? "🚶 Wander: on" : "🧍 Wander: off", () => { S.Wander = !S.Wander; });
            add(S.Mute ? "🔇 Sounds: off" : "🔊 Sounds: on", () => { S.Mute = !S.Mute; });
            add("📍 Reset position", () => { px = wa.Left + wa.Width / 2; py = wa.Bottom - 40; perch = false; mode = "idle"; });
            var q = MakeButton("✖ Quit", false); q.Background = new SolidColorBrush(Color.FromRgb(0x5A, 0x2A, 0x2A));
            q.Click += (s, e) => Application.Current.Shutdown(); content.Children.Add(q);
        }

        // ---- quiz
        Question qCur; bool qAnswered; int qScore, qTotal; readonly List<int> qDeck = new List<int>();
        public void ShowQuiz() { NextQuestion(); quizPage = true; SetMenu(true); Say("Pop quiz!", 1.2); }
        void NextQuestion()
        {
            if (qDeck.Count == 0) qDeck.AddRange(Enumerable.Range(0, Quiz.All.Length).OrderBy(x => rng.Next()));
            qCur = Quiz.All[qDeck[0]]; qDeck.RemoveAt(0); qAnswered = false;
        }
        void BuildQuizPage()
        {
            MenuStack.Children.Add(new TextBlock { Text = "📝 POP QUIZ   score " + qScore + "/" + qTotal, FontSize = 10, Foreground = Brushes.LightGray, Margin = new Thickness(4, 2, 4, 2) });
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = qCur.Q, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 2, 4, 4) });
            var order = Enumerable.Range(0, qCur.A.Length).OrderBy(x => rng.Next()).ToList();
            foreach (int idx in order)
            {
                int i = idx;
                var b = MakeButton(qCur.A[i], false, 262);
                b.IsEnabled = !qAnswered;
                b.Click += (s, e) =>
                {
                    qAnswered = true; qTotal++;
                    if (i == qCur.Correct) { qScore++; qResult = "✅ Correct!"; React("squish", 0.4); Jump(); Confetti(); Beep("ok"); Say("Well done!", 1.5); }
                    else { qResult = "❌ Not quite: " + qCur.A[qCur.Correct]; React("no", 1.0); Beep("bad"); Say("See me after class.", 1.8); }
                    BuildMenu();
                };
                panel.Children.Add(b);
            }
            if (qAnswered)
            {
                panel.Children.Add(new TextBlock { Text = qResult, Foreground = Brushes.White, FontSize = 11, Margin = new Thickness(4, 2, 4, 2), TextWrapping = TextWrapping.Wrap });
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                var n = MakeButton("Next ▶", true, 100); n.Click += (s, e) => { NextQuestion(); BuildMenu(); };
                var d = MakeButton("Done", false, 100); d.Click += (s, e) => { quizPage = false; BuildMenu(); };
                row.Children.Add(n); row.Children.Add(d); panel.Children.Add(row);
            }
            MenuStack.Children.Add(new ScrollViewer { Content = panel, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }
        string qResult = "";

        // ================= input
        static Point Cursor()
        {
            POINT p; GetCursorPos(out p);
            var src = PresentationSource.FromVisual(Application.Current.MainWindow);
            return src.CompositionTarget.TransformFromDevice.Transform(new Point(p.X, p.Y));
        }

        void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (menuOpen && MenuPanel.IsMouseOver) return;
            if (TrySquash(e.GetPosition(Surface))) return;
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

        // ================= helpers
        double Rnd(double a, double b) { return a + rng.NextDouble() * (b - a); }
        static Point3D Lerp(Point3D a, Point3D b, double k) { return new Point3D(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.Z + (b.Z - a.Z) * k); }

        void Emit(int rgb, double size, Point3D p, Vector3D v, double gravity, double life)
        {
            if (parts.Count > 160) return;
            var n = new Node(p.X, p.Y, p.Z);
            n.Add(Geo.Box(rgb, size, size, size, Geo.Xf(0, 0, 0, rng.Next(360), rng.Next(360), 0)));
            scene.Children.Add(n.Group);
            parts.Add(new Particle { N = n, VX = v.X, VY = v.Y, VZ = v.Z, G = gravity, Life = life });
        }

        void ClearStars() { foreach (var s in stars) scene.Children.Remove(s.Group); stars.Clear(); }

        // ================= behaviour
        void PickTarget()
        {
            target = new Point(wa.Left + 80 + rng.NextDouble() * (wa.Width - 160), wa.Top + 160 + rng.NextDouble() * (wa.Height - 200));
        }

        void EndAction()
        {
            if (mode == "spin")
            {
                smith.Root.RY.Angle = 0; mode = "dizzy"; actT = 3; Say("Whoa... so dizzy...", 3);
                for (int i = 0; i < 3; i++) { var n = new Node(); n.Add(Props.Make("star")); scene.Children.Add(n.Group); stars.Add(n); }
                return;
            }
            ClearStars(); mode = "idle"; modeT = 1;
        }

        void Behave(double dt)
        {
            if (drag != null)
            {
                var c = Cursor(); double dx = c.X - drag.SX, dy = c.Y - drag.SY;
                if (!drag.Moved && Math.Sqrt(dx * dx + dy * dy) > 4) { drag.Moved = true; mode = "held"; perch = false; SetMenu(false); Say("Whoa!"); }
                if (drag.Moved) { px = drag.PX + dx; py = drag.PY + dy; hop = 0; }
                return;
            }
            if (reactT > 0) { reactT -= dt; if (reactT <= 0) reactName = null; }
            if (hop > 0 || hopV > 0) { hopV -= 30 * dt; hop += hopV * dt; if (hop <= 0) { hop = 0; hopV = 0; } }
            switch (mode)
            {
                case "idle": case "walk": Locomote(dt); break;
                case "perch": Perching(dt); break;
                case "rocket": Rocketing(dt); break;
                case "held": mode = "idle"; modeT = 1; break;
                default: actT -= dt; if (actT <= 0) EndAction(); break;
            }
        }

        void Locomote(double dt)
        {
            if (follow)
            {
                var c = Cursor(); double dx = c.X - px, dy = c.Y - py, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 110) { mode = "walk"; px += dx / d * 110 * dt; py += dy / d * 110 * dt; face = dx > 0 ? 40 : -40; }
                else mode = "idle";
                return;
            }
            modeT -= dt;
            if (mode == "idle" && modeT <= 0 && !menuOpen && S.Wander) { mode = "walk"; PickTarget(); }
            if (mode == "walk")
            {
                if (menuOpen || !S.Wander || !target.HasValue) { mode = "idle"; modeT = 1; return; }
                double dx = target.Value.X - px, dy = target.Value.Y - py, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 4) { mode = "idle"; modeT = 2 + rng.NextDouble() * 4; }
                else { px += dx / d * 60 * dt; py += dy / d * 60 * dt; face = dx > 0 ? 40 : -40; }
            }
        }

        void Perching(double dt)
        {
            Rect r;
            if (!WindowTracker.TryGetForeground(hwnd, out r) || r.Top < wa.Top + 100 || r.Width < 160)
            { perch = false; mode = "idle"; modeT = 1; Say("No good perch here."); return; }
            double dy = r.Top - py; py += Math.Sign(dy) * Math.Min(Math.Abs(dy), 500 * dt);
            perchWait -= dt;
            if (px < r.Left + 10 || px > r.Right - 10) { perchX = Math.Min(Math.Max(px, r.Left + 30), r.Right - 30); perchMoving = true; }
            if (perchMoving)
            {
                double dx = perchX - px;
                if (Math.Abs(dx) < 3) { perchMoving = false; perchWait = 2 + rng.NextDouble() * 4; }
                else { px += Math.Sign(dx) * Math.Min(Math.Abs(dx), 50 * dt); face = dx > 0 ? 40 : -40; }
            }
            else if (perchWait <= 0) { perchX = r.Left + 30 + rng.NextDouble() * Math.Max(1, r.Width - 60); perchMoving = true; }
        }

        void Rocketing(double dt)
        {
            Emit(0xff8a1f, 0.3, new Point3D(Rnd(-0.2, 0.2), 1.0 + hop * 0.4, -0.7), new Vector3D(Rnd(-0.4, 0.4), -4, 0), 0, 0.3);
            if (rocketPhase == 1)
            {
                py -= 800 * dt;
                if (py <= wa.Top + 100) { py = wa.Top + 100; rocketPhase = 2; rocketV = 0; actT = 0.4; }
            }
            else if (rocketPhase == 2) { actT -= dt; if (actT <= 0) { rocketPhase = 3; Say("Aaaaah!", 1.2); } }
            else
            {
                rocketV += 1500 * dt; py += rocketV * dt;
                if (py >= rocketY0) { py = rocketY0; mode = "idle"; modeT = 1; React("squish"); Say("Ow...", 1.5); hopV = 5; hop = 0.01; }
            }
        }

        // ================= animation
        void Animate(double dt)
        {
            t += dt;
            var s = smith; double deg = 180 / Math.PI;
            bool walking = mode == "walk" || (mode == "perch" && perchMoving);
            double w = t * 10, bob = walking ? Math.Abs(Math.Sin(w)) * 0.25 : Math.Sin(t * 2) * 0.05;
            double drop = 0, legL = 0, legR = 0, aLx = 0, aRx = 0, aLz = 0, aRz = 0, headRx = 0, headRz = 0, torsoZ = 0, rootZ = 0, eyes = 1, faceT = face;
            if (walking) { legL = Math.Sin(w) * 0.7; legR = -legL; aLx = -Math.Sin(w) * 0.6; aRx = -aLx; torsoZ = Math.Sin(w) * 0.06; }
            else { aLx = Math.Sin(t * 2) * 0.05; aRx = -aLx; }

            string m = mode == "perch" && !perchMoving ? "sit" : mode;
            switch (m)
            {
                case "held": legL = Math.Sin(t * 14) * 0.5; legR = -legL; aLx = aRx = -2.4; headRz = Math.Sin(t * 6) * 0.15; break;
                case "sit": drop = 0.55; legL = legR = -1.4; break;
                case "sleep":
                    drop = 0.55; legL = legR = -1.4; headRx = 0.5; eyes = 0.1; aLx = aRx = 0;
                    zzzT -= dt; if (zzzT <= 0) { Show("Zzz...", 1.8, false); zzzT = 2.6; } break;
                case "type": case "grade":
                    drop = 0.55; legL = legR = -1.4; aLx = -1.2 + Math.Sin(t * 18) * 0.1; aRx = -1.2 - Math.Sin(t * 18) * 0.1; headRx = 0.15;
                    if (m == "grade") aRz = Math.Sin(t * 8) * 0.25; break;
                case "dance":
                    { double w2 = t * 9; bob = Math.Abs(Math.Sin(w2)) * 0.35; aLx = -2.6 + Math.Sin(w2) * 0.6; aRx = -2.6 - Math.Sin(w2) * 0.6;
                      legL = Math.Sin(w2) * 0.4; legR = -legL; torsoZ = Math.Sin(w2) * 0.15; headRz = Math.Sin(w2) * 0.2; faceT = Math.Sin(t * 3) * 45;
                      noteT -= dt; if (noteT <= 0) { Show("♪ ♫ ♪", 1.2, false); noteT = 1.4; } break; }
                case "wave": aRx = -2.7; aRz = Math.Sin(t * 12) * 0.45; headRz = 0.1; break;
                case "angry":
                    rootZ = Math.Sin(t * 45) * 0.08; aLx = aRx = -0.5; headRx = 0.1;
                    emitT -= dt; if (emitT <= 0) { emitT = 0.12; foreach (int sg in new[] { -1, 1 }) Emit(0xffffff, 0.3, new Point3D(sg * 1.4, 3.8, 0), new Vector3D(sg * 0.5, 2, 0), 0, 0.8); } break;
                case "eat": aRx = -2.2 + Math.Sin(t * 6) * 0.2; headRx = Math.Sin(t * 10) * 0.08; break;
                case "spin": s.Root.RY.Angle += 1000 * dt; aLx = aRx = -1.5; faceT = s.Root.RY.Angle; break;
                case "dizzy": headRz = Math.Sin(t * 4) * 0.3; torsoZ = Math.Sin(t * 3) * 0.15; rootZ = Math.Sin(t * 3) * 0.1; eyes = 0.5; break;
                case "rocket": aLx = aRx = -2.8; legL = legR = 0.4; faceT = 0; break;
            }
            if (m != "spin") s.Root.RY.Angle += (faceT - s.Root.RY.Angle) * Math.Min(1, dt * 8);

            s.Body.Pos.OffsetY = bob - drop;
            s.Head.Pos.OffsetY = 3.3 + bob - drop;
            s.ArmL.Pos.OffsetY = s.ArmR.Pos.OffsetY = 1.95 + bob - drop;
            s.LegL.Pos.OffsetY = s.LegR.Pos.OffsetY = 0.95 - drop;
            s.Torso.RZ.Angle = torsoZ * deg;
            s.LegL.RX.Angle = legL * deg; s.LegR.RX.Angle = legR * deg;
            s.ArmL.RX.Angle = aLx * deg; s.ArmR.RX.Angle = aRx * deg;
            s.ArmL.RZ.Angle = aLz * deg; s.ArmR.RZ.Angle = aRz * deg;
            s.Head.RX.Angle = headRx * deg;
            s.Head.RZ.Angle = headRz * deg;
            s.Eyes.Scale.ScaleY = eyes < 1 ? eyes : ((t % 4) < 0.12 ? 0.1 : 1);

            // reactions
            double sq = 1, shake = rootZ, headNo = 0;
            if (reactName == "squish") sq = 1 - Math.Sin((1 - reactT / 0.7) * Math.PI) * 0.35;
            if (reactName == "giggle") shake += Math.Sin(t * 40) * 0.12;
            if (reactName == "bonk") { sq = 1 - Math.Sin((1 - reactT / 0.7) * Math.PI) * 0.25; shake += Math.Sin(t * 30) * 0.15; }
            if (reactName == "no") headNo = Math.Sin(t * 25) * 0.5;
            s.Head.RY.Angle = headNo * deg;
            double sz = sizeCur;
            sizeCur += (sizeTarget - sizeCur) * Math.Min(1, dt * 6);
            if (sizeT > 0) { sizeT -= dt; if (sizeT <= 0) sizeTarget = 1; }
            double xz = 1 / Math.Sqrt(sq);
            s.Root.Scale.ScaleX = xz * sizeCur; s.Root.Scale.ScaleY = sq * sizeCur; s.Root.Scale.ScaleZ = xz * sizeCur;
            s.Root.RZ.Angle = shake * deg;
            s.Root.Pos.OffsetY = hop * 0.4;

            // water gun
            if (waterT > 0)
            {
                waterT -= dt; shake += 0;
                for (int i = 0; i < 2; i++) Emit(0x4aa8ff, 0.22, new Point3D(5, 3.2, 1.5), new Vector3D(Rnd(-10, -8), Rnd(2, 3.5), Rnd(-2, -1)), 9, 0.8);
            }
            // pie in face
            if (pie != null) { pieT -= dt; if (pieT <= 0) { smith.Head.Group.Children.Remove(pie); pie = null; } }
            // stars orbit head
            for (int i = 0; i < stars.Count; i++)
            {
                double a = t * 6 + i * 2.09;
                stars[i].Pos.OffsetX = Math.Cos(a) * 1.4; stars[i].Pos.OffsetZ = Math.Sin(a) * 1.0; stars[i].Pos.OffsetY = 5.0 + bob;
            }
            // balls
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
            // timed fx (fish)
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var f = fx[i]; f.T += dt; f.Upd(f);
                if (f.T >= f.Dur) { scene.Children.Remove(f.N.Group); fx.RemoveAt(i); }
            }
            // particles
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.Life -= dt;
                p.N.Pos.OffsetX += p.VX * dt; p.N.Pos.OffsetY += p.VY * dt; p.N.Pos.OffsetZ += p.VZ * dt; p.VY -= p.G * dt;
                double sc = Math.Max(0.01, Math.Min(1, p.Life * 2)); p.N.Scale.ScaleX = p.N.Scale.ScaleY = p.N.Scale.ScaleZ = sc;
                if (p.Life <= 0 || p.N.Pos.OffsetY < -0.5) { scene.Children.Remove(p.N.Group); parts.RemoveAt(i); }
            }
            // bugs crawl
            for (int i = bugs.Count - 1; i >= 0; i--)
            {
                var b = bugs[i];
                if (b.Dead) { b.DeadT += dt; if (b.DeadT > 1.2) { scene.Children.Remove(b.N.Group); bugs.RemoveAt(i); } continue; }
                if (rng.NextDouble() < dt * 1.5) { double a = rng.NextDouble() * Math.PI * 2; b.VX = Math.Cos(a) * 1.8; b.VZ = Math.Sin(a) * 1.2; }
                b.X += b.VX * dt; b.Z += b.VZ * dt;
                if (b.X < -6.5 || b.X > 6.5) b.VX = -b.VX; if (b.Z < -2.8 || b.Z > 2.8) b.VZ = -b.VZ;
                b.N.Pos.OffsetX = b.X; b.N.Pos.OffsetZ = b.Z; b.N.RY.Angle = Math.Atan2(b.VX, b.VZ) * deg;
            }
            // temporary props
            foreach (var id in propT.Keys.ToList())
                if (!double.IsPositiveInfinity(propT[id])) { propT[id] -= dt; if (propT[id] <= 0) ToggleProp(id); }
        }

        void Move()
        {
            px = Math.Min(wa.Right - 40, Math.Max(wa.Left + 40, px));
            py = Math.Min(wa.Bottom - 10, Math.Max(wa.Top + 100, py));
            Left = px - FeetX; Top = py - FeetY;
        }

        void Tick()
        {
            now = clock.Elapsed.TotalSeconds; double dt = Math.Min(0.05, now - lastTime); lastTime = now;
            Behave(dt);
            Animate(dt);
            Move();
            for (int i = later.Count - 1; i >= 0; i--) if (now >= later[i].Key) { var a = later[i].Value; later.RemoveAt(i); a(); }
            TickPomodoro();
            if (bubbleT > 0) bubbleT -= dt;
            else if (sayQueue.Count > 0) { var q = sayQueue.Dequeue(); Show(q.Item1, q.Item2, q.Item3); }
            Bubble.Opacity = bubbleT > 0 ? 1 : 0;
        }
    }
}
