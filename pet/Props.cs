using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    /// <summary>World props and effects models (not worn).</summary>
    public static class Props
    {
        static Matrix3D X(double x, double y, double z, double rx = 0, double ry = 0, double rz = 0) { return Geo.Xf(x, y, z, rx, ry, rz); }

        public static Model3DGroup Make(string id)
        {
            var g = new Model3DGroup();
            switch (id)
            {
                case "board":
                    g.Children.Add(Geo.Box(0x888888, 0.1, 1.4, 0.1, X(-1.2, 0.7, 0)));
                    g.Children.Add(Geo.Box(0x888888, 0.1, 1.4, 0.1, X(1.2, 0.7, 0)));
                    g.Children.Add(Geo.Box(0xdddddd, 3.2, 2.2, 0.15, X(0, 2.5, 0)));
                    g.Children.Add(Geo.Box(0x1f5a3a, 2.9, 1.9, 0.16, X(0, 2.5, 0.03)));
                    g.Children.Add(Geo.Box(0xf2f2f2, 1.7, 0.07, 0.02, X(-0.3, 3.1, 0.12)));
                    g.Children.Add(Geo.Box(0xf2f2f2, 1.2, 0.07, 0.02, X(-0.55, 2.8, 0.12)));
                    g.Children.Add(Geo.Box(0xf2f2f2, 1.9, 0.07, 0.02, X(-0.2, 2.5, 0.12)));
                    g.Children.Add(Geo.Box(0xffe066, 0.9, 0.07, 0.02, X(-0.7, 2.2, 0.12)));
                    g.Transform = new TranslateTransform3D(-5.2, 0, 0.3);
                    break;
                case "laptop":
                    g.Children.Add(Geo.Box(0x9aa0a6, 1.5, 0.08, 1.0, X(0, 0.95, 1.15)));
                    g.Children.Add(Geo.Box(0x2b2f36, 1.3, 0.02, 0.6, X(0, 1.0, 1.2)));
                    g.Children.Add(Geo.Box(0x9aa0a6, 1.5, 1.0, 0.06, X(0, 1.5, 0.8, 15)));
                    g.Children.Add(Geo.Ball(0xffffff, 0.12, 0.12, 0.04, X(0, 1.5, 0.86, 15), 0));
                    break;
                case "papers":
                    g.Children.Add(Geo.Box(0xffffff, 1.1, 0.06, 1.4, X(2.6, 0.05, 1.0, 0, 8)));
                    g.Children.Add(Geo.Box(0xf6f6f6, 1.1, 0.06, 1.4, X(2.62, 0.11, 1.0, 0, -6)));
                    g.Children.Add(Geo.Box(0xfff6d0, 1.1, 0.06, 1.4, X(2.6, 0.17, 1.0, 0, 3)));
                    g.Children.Add(Geo.Box(0xd33a3a, 0.5, 0.02, 0.1, X(2.6, 0.21, 0.8, 0, 3)));
                    break;
                case "duck":
                    g.Children.Add(Geo.Ball(0xffd23f, 0.55, 0.42, 0.6, X(3.4, 0.45, 0.8)));
                    g.Children.Add(Geo.Ball(0xffd23f, 0.34, 0.34, 0.34, X(3.4, 0.98, 1.0)));
                    g.Children.Add(Geo.Box(0xff8a1f, 0.28, 0.1, 0.25, X(3.4, 0.92, 1.35)));
                    g.Children.Add(Geo.Box(0x111111, 0.07, 0.07, 0.05, X(3.25, 1.08, 1.3)));
                    g.Children.Add(Geo.Box(0x111111, 0.07, 0.07, 0.05, X(3.55, 1.08, 1.3)));
                    break;
                case "fish":
                    g.Children.Add(Geo.Ball(0xff9a3c, 0.8, 0.38, 0.22, Matrix3D.Identity));
                    g.Children.Add(Geo.Cone(0xff7a1c, 0.38, 0.6, 3, X(-0.95, 0, 0, 0, 0, 90)));
                    g.Children.Add(Geo.Box(0xffffff, 0.12, 0.12, 0.05, X(0.5, 0.08, 0.2)));
                    break;
                case "cream":
                    g.Children.Add(Geo.Ball(0xfff8f0, 0.95, 0.55, 0.3, X(0, -0.12, 1.3)));
                    g.Children.Add(Geo.Ball(0xd62839, 0.14, 0.14, 0.14, X(0.2, 0.18, 1.5), 0));
                    break;
                case "star":
                    g.Children.Add(Geo.Ball(0xffe066, 0.22, 0.22, 0.22, Matrix3D.Identity, 0));
                    break;
            }
            return g;
        }

        public static Node Bug()
        {
            var n = new Node();
            n.Add(Geo.Ball(0x222222, 0.28, 0.16, 0.4, X(0, 0.15, 0)));
            n.Add(Geo.Ball(0x444444, 0.15, 0.12, 0.15, X(0, 0.17, 0.42), 0));
            n.Add(Geo.Ball(0xd33a3a, 0.1, 0.05, 0.12, X(0, 0.3, -0.05), 0));
            for (int i = 0; i < 3; i++)
                foreach (int s in new[] { -1, 1 })
                    n.Add(Geo.Box(0x111111, 0.4, 0.04, 0.04, X(s * 0.3, 0.1, -0.2 + i * 0.22, 0, s * 25)));
            n.Scale.ScaleX = n.Scale.ScaleY = n.Scale.ScaleZ = 1.7;
            return n;
        }
    }
}
