using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    public sealed class Item
    {
        public string Id, Name, Tab, Slot, Say;
        public Func<Model3DGroup> Build;            // set => wearable (toggles in Slot)
        public Action<MainWindow> Run;              // set => one-shot action
        public Func<MainWindow, bool> IsOn;         // toggle state for action buttons
        public bool KeepMenu;                       // keep the menu open after Run
        public bool Wear { get { return Build != null; } }
    }

    public static class Items
    {
        static Matrix3D X(double x, double y, double z, double rx = 0, double ry = 0, double rz = 0) { return Geo.Xf(x, y, z, rx, ry, rz); }
        static Model3DGroup G(params Model3D[] parts) { var g = new Model3DGroup(); foreach (var p in parts) g.Children.Add(p); return g; }
        static void Frame(Model3DGroup g, int rgb, double w, double h, double t, double x, double y, double z)
        {
            g.Children.Add(Geo.Box(rgb, w, t, t, X(x, y + h / 2, z))); g.Children.Add(Geo.Box(rgb, w, t, t, X(x, y - h / 2, z)));
            g.Children.Add(Geo.Box(rgb, t, h, t, X(x - w / 2, y, z))); g.Children.Add(Geo.Box(rgb, t, h, t, X(x + w / 2, y, z)));
        }

        // ---------- head
        static Model3DGroup CatHeadphones(int pink, int dark, int inner)
        {
            var g = new Model3DGroup();
            const int segs = 10; const double R = 1.5;
            for (int i = 0; i < segs; i++)
            {
                double a = Math.PI * (i + 0.5) / segs;
                g.Children.Add(Geo.Box(pink, 0.26, 2 * Math.PI * R / (2 * segs) + 0.08, 0.26,
                    X(Math.Cos(a) * R, Math.Sin(a) * R, 0, 0, 0, a * 180 / Math.PI)));
            }
            foreach (int s in new[] { -1, 1 })
            {
                g.Children.Add(Geo.Cyl(dark, 0.5, 0.5, 0.4, 8, X(s * 1.5, 0, 0, 0, 0, 90)));
                g.Children.Add(Geo.Cyl(pink, 0.38, 0.38, 0.45, 8, X(s * 1.5, 0, 0, 0, 0, 90)));
                g.Children.Add(Geo.Cone(pink, 0.4, 0.8, 3, X(s * 0.85, 1.35, 0, 0, 0, s * -14)));
                g.Children.Add(Geo.Cone(inner, 0.2, 0.5, 3, X(s * 0.85, 1.3, 0.12, 0, 0, s * -14)));
            }
            var wrap = new Model3DGroup(); wrap.Children.Add(g);
            wrap.Transform = new TranslateTransform3D(0, -0.2, 0);
            return wrap;
        }
        static Model3DGroup TopHat() { return G(Geo.Cyl(0x111111, 1.2, 1.2, 0.1, 10, X(0, 0.85, 0)), Geo.Cyl(0x111111, 0.8, 0.75, 1.1, 10, X(0, 1.45, 0)), Geo.Cyl(0xaa2233, 0.81, 0.81, 0.2, 10, X(0, 1.0, 0))); }
        static Model3DGroup PartyHat()
        {
            return G(Geo.Cone(0x7c4dff, 0.8, 1.9, 8, X(0, 1.8, 0, 0, 0, 0)), Geo.Cyl(0xffd23f, 0.62, 0.52, 0.2, 8, X(0, 1.25, 0)),
                     Geo.Cyl(0xff5ea8, 0.4, 0.38, 0.2, 8, X(0, 1.75, 0)), Geo.Ball(0xffd23f, 0.2, 0.2, 0.2, X(0, 2.8, 0), 0));
        }
        static Model3DGroup Beanie() { return G(Geo.Ball(0x2e8b57, 1.5, 0.85, 1.5, X(0, 0.75, -0.05)), Geo.Cyl(0x1f6b42, 1.45, 1.5, 0.3, 10, X(0, 0.5, -0.05)), Geo.Ball(0xffffff, 0.3, 0.3, 0.3, X(0, 1.65, -0.05), 1)); }
        static Model3DGroup WizardHat()
        {
            return G(Geo.Cyl(0x4b2a8a, 1.6, 1.6, 0.08, 12, X(0, 0.85, 0)), Geo.Cone(0x5b34a8, 0.95, 2.1, 10, X(0, 1.95, 0, 0, 0, 0)),
                     Geo.Cyl(0xffd23f, 0.85, 0.8, 0.15, 10, X(0, 1.1, 0)), Geo.Ball(0xffe066, 0.2, 0.2, 0.2, X(0, 1.6, 0.8), 0));
        }
        static Model3DGroup DuckHat()
        {
            return G(Geo.Ball(0xffd23f, 0.55, 0.4, 0.6, X(0, 1.2, 0)), Geo.Ball(0xffd23f, 0.33, 0.33, 0.33, X(0, 1.6, 0.3)),
                     Geo.Box(0xff8a1f, 0.28, 0.1, 0.25, X(0, 1.55, 0.62)), Geo.Box(0x111111, 0.07, 0.07, 0.05, X(-0.14, 1.68, 0.58)), Geo.Box(0x111111, 0.07, 0.07, 0.05, X(0.14, 1.68, 0.58)));
        }

        // ---------- eyes / face
        static Model3DGroup Sunglasses() { return G(Geo.Box(0x050505, 0.62, 0.38, 0.12, X(-0.45, 0, 0.05)), Geo.Box(0x050505, 0.62, 0.38, 0.12, X(0.45, 0, 0.05)), Geo.Box(0x050505, 0.3, 0.07, 0.1, X(0, 0, 0))); }
        static Model3DGroup Monocle()
        {
            var g = new Model3DGroup(); Frame(g, 0xd4af37, 0.5, 0.5, 0.06, 0.45, 0, 0.08);
            g.Children.Add(Geo.Box(0xd4af37, 0.03, 1.0, 0.03, X(0.72, -0.5, 0.1))); return g;
        }
        static Model3DGroup Readers()
        {
            var g = new Model3DGroup(); Frame(g, 0x3b2a20, 0.58, 0.44, 0.06, -0.45, 0, 0.08); Frame(g, 0x3b2a20, 0.58, 0.44, 0.06, 0.45, 0, 0.08);
            g.Children.Add(Geo.Box(0x3b2a20, 0.3, 0.06, 0.06, X(0, 0.1, 0.08))); return g;
        }
        static Model3DGroup FakeMoustache()
        {
            return G(Geo.Box(0x0a0a0a, 0.9, 0.22, 0.2, X(0, 0.02, 0.03)), Geo.Box(0x0a0a0a, 0.35, 0.14, 0.14, X(-0.55, 0.12, 0.03, 0, 0, 30)), Geo.Box(0x0a0a0a, 0.35, 0.14, 0.14, X(0.55, 0.12, 0.03, 0, 0, -30)));
        }

        // ---------- neck
        static Model3DGroup BowTie() { return G(Geo.Cone(0xcc1f2f, 0.3, 0.5, 4, X(-0.28, -0.12, 0.55, 0, 0, 90)), Geo.Cone(0xcc1f2f, 0.3, 0.5, 4, X(0.28, -0.12, 0.55, 0, 0, -90)), Geo.Box(0x8f1420, 0.16, 0.2, 0.16, X(0, -0.12, 0.56))); }
        static Model3DGroup Scarf() { return G(Geo.Box(0xd9372a, 1.75, 0.32, 1.15, X(0, -0.05, 0)), Geo.Box(0xd9372a, 0.34, 1.1, 0.1, X(0.45, -0.65, 0.6)), Geo.Box(0xffffff, 0.34, 0.12, 0.11, X(0.45, -0.95, 0.6)), Geo.Box(0xffffff, 0.34, 0.12, 0.11, X(0.45, -0.55, 0.6))); }
        static Model3DGroup Lanyard()
        {
            return G(Geo.Box(0x2a5db0, 0.07, 1.0, 0.03, X(-0.17, -0.45, 0.53, 0, 0, -17)), Geo.Box(0x2a5db0, 0.07, 1.0, 0.03, X(0.17, -0.45, 0.53, 0, 0, 17)),
                     Geo.Box(0xffffff, 0.42, 0.52, 0.04, X(0, -1.05, 0.54)), Geo.Box(0x2a5db0, 0.34, 0.14, 0.05, X(0, -0.88, 0.545)));
        }

        // ---------- back
        static Model3DGroup Cape() { return G(Geo.Box(0xc41e3a, 1.7, 2.0, 0.08, X(0, -0.55, -0.08, 8)), Geo.Box(0xffd23f, 0.3, 0.2, 0.12, X(0, 0.35, 0.45))); }
        static Model3DGroup Backpack() { return G(Geo.Box(0x2a5db0, 1.1, 1.2, 0.5, X(0, -0.2, -0.3)), Geo.Box(0x1d417d, 0.8, 0.5, 0.12, X(0, -0.5, -0.6)), Geo.Box(0x1d417d, 0.14, 1.1, 0.06, X(-0.4, 0, 0.0)), Geo.Box(0x1d417d, 0.14, 1.1, 0.06, X(0.4, 0, 0.0))); }

        // ---------- hand (child of right arm)
        static Model3DGroup Mug() { return G(Geo.Cyl(0x2f6fd1, 0.2, 0.2, 0.38, 8, X(0, 0.05, 0.1)), Geo.Box(0xffffff, 0.04, 0.12, 0.3, X(0, 0.05, 0.1)), Geo.Box(0x2f6fd1, 0.06, 0.2, 0.06, X(0.26, 0.05, 0.1)), Geo.Ball(0x6b3e26, 0.17, 0.02, 0.17, X(0, 0.23, 0.1), 0)); }
        static Model3DGroup Pointer() { return G(Geo.Box(0x8b5a2b, 0.07, 2.2, 0.07, X(0, 0.2, 0.8, -75)), Geo.Box(0xd33a3a, 0.09, 0.2, 0.09, X(0, 0.7, 1.95, -75))); }
        static Model3DGroup RedPen() { return G(Geo.Box(0xd33a3a, 0.07, 0.55, 0.07, X(0, 0.0, 0.2, -35)), Geo.Box(0x222222, 0.07, 0.12, 0.07, X(0, -0.2, 0.4, -35))); }
        static Model3DGroup Chalk() { return G(Geo.Box(0xffffff, 0.1, 0.32, 0.1, X(0, 0.0, 0.1, -25))); }
        static Model3DGroup Sign()
        {
            return G(Geo.Box(0x8b5a2b, 0.07, 2.2, 0.07, X(0.1, 0.6, 0.1)), Geo.Box(0xd33a3a, 2.2, 1.1, 0.08, X(0.1, 2.0, 0.1)), Geo.Box(0xffffff, 2.0, 0.9, 0.09, X(0.1, 2.0, 0.11)),
                     Geo.Box(0x222222, 1.4, 0.12, 0.1, X(0.1, 2.15, 0.12)), Geo.Box(0x222222, 1.0, 0.12, 0.1, X(0.1, 1.85, 0.12)));
        }

        static Item W(string id, string name, string slot, string say, Func<Model3DGroup> build) { return new Item { Id = id, Name = name, Tab = "wear", Slot = slot, Say = say, Build = build }; }
        static Item A(string id, string name, string tab, Action<MainWindow> run, bool keep = false, Func<MainWindow, bool> on = null) { return new Item { Id = id, Name = name, Tab = tab, Run = run, KeepMenu = keep, IsOn = on }; }

        public static readonly List<Item> All = new List<Item>
        {
            // wear: head
            W("catphones", "🎧 Pink cat headphones", "head", "Meow? 🎵", () => CatHeadphones(0xff7ab8, 0xd04f8c, 0xffc2dd)),
            W("bluephones", "🎧 Blue cat headphones", "head", "Nya~", () => CatHeadphones(0x5aa9ff, 0x2f6fc2, 0xcfe5ff)),
            W("tophat", "🎩 Top hat", "head", "Dapper.", TopHat),
            W("partyhat", "🥳 Party hat", "head", "Party time!", PartyHat),
            W("beanie", "🧶 Beanie", "head", "Cozy.", Beanie),
            W("wizard", "🧙 Wizard hat", "head", "You shall not pass... without a semicolon.", WizardHat),
            W("duckhat", "🦆 Duck on head", "head", "Quack.", DuckHat),
            // eyes / face
            W("shades", "😎 Sunglasses", "eyes", "Cool.", Sunglasses),
            W("monocle", "🧐 Monocle", "eyes", "Indeed.", Monocle),
            W("readers", "👓 Reading glasses", "eyes", "Let me see that code.", Readers),
            W("fakemoustache", "🥸 Fake moustache", "face", "Who, me?", FakeMoustache),
            // neck
            W("bowtie", "🎀 Bow tie", "neck", "Bow ties are cool.", BowTie),
            W("scarf", "🧣 Scarf", "neck", "Brr.", Scarf),
            W("lanyard", "🪪 Teacher ID lanyard", "neck", "Staff only.", Lanyard),
            // back
            W("cape", "🦸 Cape", "back", "I'm the hero of this repo!", Cape),
            W("backpack", "🎒 Backpack", "back", "Books inside.", Backpack),
            // hand
            W("mug", "☕ Teacher mug", "hand", "World's Best Teacher.", Mug),
            W("pointer", "📏 Pointer stick", "hand", "Eyes on the board.", Pointer),
            W("redpen", "🖊 Red pen", "hand", "Time to grade.", RedPen),
            W("chalk", "🖍 Chalk", "hand", "Dusty fingers.", Chalk),
            W("sign", "🪧 Class sign", "hand", "Homework due Friday!", Sign),

            // mess
            A("poke", "👉 Poke", "mess", p => { p.React("squish"); p.Say("Oof!"); }),
            A("feather", "🪶 Feather", "mess", p => { p.React("giggle"); p.Say("Hehehe!"); }),
            A("ball", "⚾ Throw ball", "mess", p => p.ThrowBall()),
            A("fish", "🐟 Fish slap", "mess", p => p.Fish()),
            A("water", "🔫 Water gun", "mess", p => p.Water()),
            A("confetti", "🎊 Confetti", "mess", p => { p.Confetti(); p.Say("Woo!"); }),
            A("rocket", "🚀 Rocket", "mess", p => p.Rocket()),
            A("spin", "🌀 Spin", "mess", p => p.Spin()),
            A("shrink", "🔽 Shrink ray", "mess", p => { p.Resize(0.55, 5); p.Say("I'm tiny!"); }),
            A("grow", "🔼 Grow ray", "mess", p => { p.Resize(1.6, 5); p.Say("I'm huge!"); }),
            A("pie", "🥧 Pie in face", "mess", p => p.Pie()),
            A("whoopee", "💨 Whoopee cushion", "mess", p => p.Whoopee()),

            // actions
            A("dance", "💃 Dance", "act", p => p.Act("dance", 8)),
            A("sleep", "😴 Sleep", "act", p => p.Act("sleep", 20)),
            A("sit", "🪑 Sit", "act", p => p.Act("sit", 15)),
            A("wave", "👋 Wave", "act", p => { p.Act("wave", 2.5); p.Say("Hi!"); }),
            A("angry", "😠 Angry", "act", p => { p.Act("angry", 3); p.Say("Grr!"); }),
            A("eat", "🍪 Snack", "act", p => p.Eat()),
            A("jump", "🦘 Jump", "act", p => p.Jump()),
            A("follow", "🐾 Follow cursor", "act", p => p.ToggleFollow(), true, p => p.IsFollow),
            A("perch", "🪟 Perch on window", "act", p => p.TogglePerch(), true, p => p.IsPerch),
            A("stand", "🧍 Stand up", "act", p => p.Stand()),

            // teach
            A("board", "🧑‍🏫 Whiteboard", "teach", p => p.ToggleProp("board"), true, p => p.HasProp("board")),
            A("lesson", "✏ Write on board", "teach", p => p.Lesson()),
            A("quiz", "📝 Pop quiz!", "teach", p => p.ShowQuiz(), true),
            A("joke", "😄 Joke / tip", "teach", p => p.Joke()),
            A("bugs", "🐛 Bug hunt", "teach", p => p.BugHunt()),
            A("compile", "⚙ Compile!", "teach", p => p.CompileGag()),
            A("grade", "📚 Grade papers", "teach", p => p.Grade()),
            A("laptop", "💻 Laptop", "teach", p => p.LaptopMode()),
            A("rduck", "🦆 Rubber duck", "teach", p => p.RubberDuck(), true, p => p.HasProp("duck")),
            A("pomo", "⏱ Focus 25 min", "teach", p => p.StartPomodoro()),
            A("pomostop", "⏹ Stop timer", "teach", p => p.StopPomodoro()),
        };

        public static readonly Dictionary<string, string[]> Presets = new Dictionary<string, string[]>
        {
            { "🎓 Teacher", new[] { "readers", "bowtie", "mug", "lanyard" } },
            { "🎉 Party", new[] { "partyhat", "cape", "fakemoustache" } },
            { "😌 Chill", new[] { "catphones", "shades", "scarf" } },
        };
    }
}
