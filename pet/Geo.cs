using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    /// <summary>A pivoting node: scale -> rotX -> rotY -> rotZ -> translate. Children are positioned relative to the pivot.</summary>
    public sealed class Node
    {
        public readonly Model3DGroup Group = new Model3DGroup();
        public readonly ScaleTransform3D Scale = new ScaleTransform3D(1, 1, 1);
        public readonly AxisAngleRotation3D RX = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
        public readonly AxisAngleRotation3D RY = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
        public readonly AxisAngleRotation3D RZ = new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0);
        public readonly TranslateTransform3D Pos;

        public Node(double x = 0, double y = 0, double z = 0)
        {
            Pos = new TranslateTransform3D(x, y, z);
            var tg = new Transform3DGroup();
            tg.Children.Add(Scale);
            tg.Children.Add(new RotateTransform3D(RX));
            tg.Children.Add(new RotateTransform3D(RY));
            tg.Children.Add(new RotateTransform3D(RZ));
            tg.Children.Add(Pos);
            Group.Transform = tg;
        }
        public void Add(Model3D m) { Group.Children.Add(m); }
        public void Add(Node n) { Group.Children.Add(n.Group); }
    }

    /// <summary>Flat-shaded low-poly primitives. Winding is auto-corrected so faces always point away from the shape centre.</summary>
    public static class Geo
    {
        public static Color Hex(int rgb) { return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }

        public static Matrix3D Xf(double x, double y, double z, double rx = 0, double ry = 0, double rz = 0)
        {
            var m = Matrix3D.Identity;
            if (rx != 0) m.Rotate(new Quaternion(new Vector3D(1, 0, 0), rx));
            if (ry != 0) m.Rotate(new Quaternion(new Vector3D(0, 1, 0), ry));
            if (rz != 0) m.Rotate(new Quaternion(new Vector3D(0, 0, 1), rz));
            m.Translate(new Vector3D(x, y, z));
            return m;
        }

        sealed class B
        {
            public readonly MeshGeometry3D Mesh = new MeshGeometry3D();
            public Matrix3D M = Matrix3D.Identity;
            public Point3D C; // shape centre (local)

            public void Tri(Point3D a, Point3D b, Point3D c)
            {
                a = M.Transform(a); b = M.Transform(b); c = M.Transform(c);
                var ctr = M.Transform(C);
                var n = Vector3D.CrossProduct(b - a, c - a);
                if (n.LengthSquared < 1e-12) return;
                var mid = new Point3D((a.X + b.X + c.X) / 3, (a.Y + b.Y + c.Y) / 3, (a.Z + b.Z + c.Z) / 3);
                if (Vector3D.DotProduct(n, mid - ctr) < 0) { var t = b; b = c; c = t; n = -n; }
                n.Normalize();
                int i = Mesh.Positions.Count;
                Mesh.Positions.Add(a); Mesh.Positions.Add(b); Mesh.Positions.Add(c);
                Mesh.Normals.Add(n); Mesh.Normals.Add(n); Mesh.Normals.Add(n);
                Mesh.TriangleIndices.Add(i); Mesh.TriangleIndices.Add(i + 1); Mesh.TriangleIndices.Add(i + 2);
            }
            public void Quad(Point3D a, Point3D b, Point3D c, Point3D d) { Tri(a, b, c); Tri(a, c, d); }
        }

        static GeometryModel3D Finish(B b, Color color)
        {
            var mat = new DiffuseMaterial(new SolidColorBrush(color));
            return new GeometryModel3D(b.Mesh, mat) { BackMaterial = mat };
        }

        public static GeometryModel3D Box(int rgb, double sx, double sy, double sz, Matrix3D m)
        {
            var b = new B { M = m, C = new Point3D() };
            double x = sx / 2, y = sy / 2, z = sz / 2;
            var p = new Point3D[8];
            for (int i = 0; i < 8; i++) p[i] = new Point3D((i & 1) == 0 ? -x : x, (i & 2) == 0 ? -y : y, (i & 4) == 0 ? -z : z);
            b.Quad(p[0], p[1], p[3], p[2]); b.Quad(p[4], p[5], p[7], p[6]);
            b.Quad(p[0], p[1], p[5], p[4]); b.Quad(p[2], p[3], p[7], p[6]);
            b.Quad(p[0], p[2], p[6], p[4]); b.Quad(p[1], p[3], p[7], p[5]);
            return Finish(b, Hex(rgb));
        }

        static readonly Point3D[] IcoV;
        static readonly int[][] IcoF;
        static Geo()
        {
            double t = (1 + Math.Sqrt(5)) / 2;
            double[][] v = {
                new[]{-1,t,0}, new[]{1,t,0}, new[]{-1,-t,0}, new[]{1,-t,0},
                new[]{0,-1,t}, new[]{0,1,t}, new[]{0,-1,-t}, new[]{0,1,-t},
                new[]{t,0,-1}, new[]{t,0,1}, new[]{-t,0,-1}, new[]{-t,0,1} };
            IcoV = new Point3D[12];
            for (int i = 0; i < 12; i++) { var q = new Vector3D(v[i][0], v[i][1], v[i][2]); q.Normalize(); IcoV[i] = new Point3D(q.X, q.Y, q.Z); }
            IcoF = new[] {
                new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11},
                new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8},
                new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9},
                new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1} };
        }
        static Point3D Mid(Point3D a, Point3D b)
        {
            var v = new Vector3D(a.X + b.X, a.Y + b.Y, a.Z + b.Z); v.Normalize(); return new Point3D(v.X, v.Y, v.Z);
        }

        /// <summary>Low-poly ellipsoid (icosahedron, 1 subdivision = 80 faces).</summary>
        public static GeometryModel3D Ball(int rgb, double rx, double ry, double rz, Matrix3D m, int subdiv = 1)
        {
            var b = new B { M = m, C = new Point3D() };
            Func<Point3D, Point3D> s = p => new Point3D(p.X * rx, p.Y * ry, p.Z * rz);
            foreach (var f in IcoF)
            {
                var a = IcoV[f[0]]; var bb = IcoV[f[1]]; var c = IcoV[f[2]];
                if (subdiv == 0) { b.Tri(s(a), s(bb), s(c)); continue; }
                var ab = Mid(a, bb); var bc = Mid(bb, c); var ca = Mid(c, a);
                b.Tri(s(a), s(ab), s(ca)); b.Tri(s(ab), s(bb), s(bc)); b.Tri(s(ca), s(bc), s(c)); b.Tri(s(ab), s(bc), s(ca));
            }
            return Finish(b, Hex(rgb));
        }

        /// <summary>Cylinder / truncated cone along local Y, centred on the origin.</summary>
        public static GeometryModel3D Cyl(int rgb, double rBottom, double rTop, double h, int seg, Matrix3D m)
        {
            var b = new B { M = m, C = new Point3D() };
            double y0 = -h / 2, y1 = h / 2;
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                var b0 = new Point3D(Math.Cos(a0) * rBottom, y0, Math.Sin(a0) * rBottom);
                var b1 = new Point3D(Math.Cos(a1) * rBottom, y0, Math.Sin(a1) * rBottom);
                var t0 = new Point3D(Math.Cos(a0) * rTop, y1, Math.Sin(a0) * rTop);
                var t1 = new Point3D(Math.Cos(a1) * rTop, y1, Math.Sin(a1) * rTop);
                b.Quad(b0, b1, t1, t0);
                b.Tri(new Point3D(0, y0, 0), b0, b1);
                b.Tri(new Point3D(0, y1, 0), t0, t1);
            }
            return Finish(b, Hex(rgb));
        }

        /// <summary>Cone along local Y, centred on the origin (apex up).</summary>
        public static GeometryModel3D Cone(int rgb, double r, double h, int seg, Matrix3D m)
        {
            var b = new B { M = m, C = new Point3D() };
            double y0 = -h / 2;
            var apex = new Point3D(0, h / 2, 0);
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                var p0 = new Point3D(Math.Cos(a0) * r, y0, Math.Sin(a0) * r);
                var p1 = new Point3D(Math.Cos(a1) * r, y0, Math.Sin(a1) * r);
                b.Tri(apex, p0, p1);
                b.Tri(new Point3D(0, y0, 0), p0, p1);
            }
            return Finish(b, Hex(rgb));
        }

        /// <summary>Flat disc lying on the XZ plane (used for the drop shadow). Faces up.</summary>
        public static GeometryModel3D Disc(Color color, double r, int seg)
        {
            var b = new B { C = new Point3D(0, -1, 0) };
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                b.Tri(new Point3D(0, 0, 0), new Point3D(Math.Cos(a0) * r, 0, Math.Sin(a0) * r), new Point3D(Math.Cos(a1) * r, 0, Math.Sin(a1) * r));
            }
            var mat = new DiffuseMaterial(new SolidColorBrush(color));
            return new GeometryModel3D(b.Mesh, mat);
        }
    }
}
