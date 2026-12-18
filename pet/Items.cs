using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    public interface IPet
    {
        void React(string name, double seconds = 0.7);
        void Say(string text, double seconds = 1.8);
        void ThrowBall();
    }

    public sealed class Item
    {
        public string Id, Name, Slot, Exclusive, Say;
        public bool Wear;
        public Func<Model3DGroup> Build;
        public Action<IPet> Run;
    }

    public static class Items
    {
        static Model3DGroup G(params Model3D[] parts)
        {
            var g = new Model3DGroup();
            foreach (var p in parts) g.Children.Add(p);
            return g;
        }

        static Model3DGroup CatHeadphones()
        {
            const int Pink = 0xff7ab8, Dark = 0xd04f8c, Inner = 0xffc2dd;
            var g = new Model3DGroup();
            const int segs = 10; const double R = 1.5;
            for (int i = 0; i < segs; i++)     // headband arc over the head
            {
                double a = Math.PI * (i + 0.5) / segs;
                g.Children.Add(Geo.Box(Pink, 0.26, 2 * Math.PI * R / (2 * segs) + 0.08, 0.26,
                    Geo.Xf(Math.Cos(a) * R, Math.Sin(a) * R, 0, 0, 0, a * 180 / Math.PI)));
            }
            foreach (int s in new[] { -1, 1 })
            {
                g.Children.Add(Geo.Cyl(Dark, 0.5, 0.5, 0.4, 8, Geo.Xf(s * 1.5, 0, 0, 0, 0, 90)));
                g.Children.Add(Geo.Cyl(Pink, 0.38, 0.38, 0.45, 8, Geo.Xf(s * 1.5, 0, 0, 0, 0, 90)));
                g.Children.Add(Geo.Cone(Pink, 0.4, 0.8, 3, Geo.Xf(s * 0.85, 1.35, 0, 0, 0, s * -14)));   // cat ears
                g.Children.Add(Geo.Cone(Inner, 0.2, 0.5, 3, Geo.Xf(s * 0.85, 1.3, 0.12, 0, 0, s * -14)));
            }
            var wrap = new Model3DGroup(); wrap.Children.Add(g);
            wrap.Transform = new TranslateTransform3D(0, -0.2, 0);
            return wrap;
        }

        static Model3DGroup TopHat()
        {
            return G(
                Geo.Cyl(0x111111, 1.2, 1.2, 0.1, 10, Geo.Xf(0, 0.85, 0)),
                Geo.Cyl(0x111111, 0.8, 0.75, 1.1, 10, Geo.Xf(0, 1.45, 0)),
                Geo.Cyl(0xaa2233, 0.81, 0.81, 0.2, 10, Geo.Xf(0, 1.0, 0)));
        }

        static Model3DGroup Sunglasses()
        {
            return G(
                Geo.Box(0x050505, 0.62, 0.38, 0.12, Geo.Xf(-0.45, 0, 0.05)),
                Geo.Box(0x050505, 0.62, 0.38, 0.12, Geo.Xf(0.45, 0, 0.05)),
                Geo.Box(0x050505, 0.3, 0.07, 0.1, Geo.Xf(0, 0, 0)));
        }

        public static readonly List<Item> All = new List<Item>
        {
            new Item { Id = "catphones", Name = "🎧 Pink cat headphones", Wear = true, Slot = "head", Exclusive = "head", Build = CatHeadphones, Say = "Meow? 🎵" },
            new Item { Id = "tophat",    Name = "🎩 Top hat",              Wear = true, Slot = "head", Exclusive = "head", Build = TopHat, Say = "Dapper." },
            new Item { Id = "shades",    Name = "😎 Sunglasses",           Wear = true, Slot = "eyes", Exclusive = "eyes", Build = Sunglasses, Say = "Cool." },
            new Item { Id = "poke",      Name = "👉 Poke",        Run = p => { p.React("squish"); p.Say("Oof!"); } },
            new Item { Id = "feather",   Name = "🪶 Feather",     Run = p => { p.React("giggle"); p.Say("Hehehe!"); } },
            new Item { Id = "ball",      Name = "⚾ Throw ball",  Run = p => p.ThrowBall() },
        };
    }
}
