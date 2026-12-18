using System;
using System.Windows.Media.Media3D;

namespace MrSmithPet
{
    /// <summary>
    /// Sample low-poly chibi Mr Smith, built from code. Named parts (Root, Body, Torso, Head, Eyes, HeadSlot,
    /// EyesSlot, ArmL/R, LegL/R) are the rig contract so a Blender model can replace it later.
    /// </summary>
    public sealed class Smith
    {
        const int Skin = 0xe8b79a, Hair = 0x3b2a20, Beard = 0x7a3f22, Suit = 0x16161b, Shirt = 0x8a8d94,
                  TieDark = 0x2b2b30, TieLight = 0xc8c8cc, Teeth = 0xffffff, Eye = 0x2a1c12, Shoe = 0x0a0a0c;

        public readonly Node Root = new Node(), Body = new Node(), Torso = new Node(0, 0.95, 0),
            Head = new Node(0, 3.3, 0), Eyes = new Node(), HeadSlot = new Node(0, 0.3, 0), EyesSlot = new Node(0, 0.12, 1.28),
            ArmL = new Node(-0.95, 1.95, 0), ArmR = new Node(0.95, 1.95, 0),
            LegL = new Node(-0.35, 0.95, 0), LegR = new Node(0.35, 0.95, 0),
            NeckSlot = new Node(0, 2.15, 0), BackSlot = new Node(0, 1.5, -0.5),
            HandSlot = new Node(0, -0.95, 0.12), FaceSlot = new Node(0, -0.28, 1.26);

        static Matrix3D At(double x, double y, double z, double rz = 0) { return Geo.Xf(x, y, z, 0, 0, rz); }

        public Smith()
        {
            Root.Add(Body);

            // legs + shoes
            foreach (var leg in new[] { LegL, LegR })
            {
                leg.Add(Geo.Box(Suit, 0.5, 0.7, 0.5, At(0, -0.35, 0)));
                leg.Add(Geo.Box(Shoe, 0.56, 0.25, 0.8, At(0, -0.78, 0.12)));
                Root.Add(leg);
            }

            // torso: suit jacket, grey shirt, plaid tie, lapels
            Body.Add(Torso);
            Torso.Add(Geo.Box(Suit, 1.5, 1.2, 0.9, At(0, 0.6, 0)));
            Torso.Add(Geo.Box(Shirt, 0.5, 1.0, 0.05, At(0, 0.62, 0.46)));
            Torso.Add(Geo.Box(TieDark, 0.22, 0.8, 0.05, At(0, 0.65, 0.5)));
            for (int i = 0; i < 4; i++) Torso.Add(Geo.Box(TieLight, 0.22, 0.06, 0.06, At(0, 0.65 + 0.3 - i * 0.2, 0.51)));
            Torso.Add(Geo.Box(TieLight, 0.06, 0.8, 0.06, At(0.04, 0.65, 0.51)));
            foreach (int s in new[] { -1, 1 })
                Torso.Add(Geo.Box(Suit, 0.3, 0.9, 0.06, At(s * 0.4, 0.7, 0.47, s * -8.6)));

            // arms (pivot at shoulder)
            foreach (var arm in new[] { ArmL, ArmR })
            {
                arm.Add(Geo.Box(Suit, 0.36, 0.9, 0.4, At(0, -0.4, 0)));
                arm.Add(Geo.Box(Skin, 0.3, 0.25, 0.3, At(0, -0.95, 0)));
                Root.Add(arm);
            }

            // big chibi head
            Root.Add(Head);
            Head.Add(Geo.Ball(Skin, 1.35 * 1.05, 1.35 * 0.92, 1.35 * 0.95, At(0, 0, 0)));
            Head.Add(Geo.Ball(Hair, 1.4 * 1.08, 1.4 * 0.78, 1.4, At(0, 0.3, -0.2)));
            Head.Add(Geo.Ball(Beard, 1.2 * 1.1, 1.2 * 0.78, 1.2 * 0.92, At(0, -0.62, 0.22)));
            Head.Add(Geo.Box(Beard, 0.8, 0.14, 0.2, At(0, -0.28, 1.22)));      // moustache
            Head.Add(Geo.Box(Teeth, 0.5, 0.13, 0.1, At(0, -0.46, 1.22)));       // smile
            Head.Add(Geo.Ball(Skin, 0.17, 0.17, 0.17, At(0, -0.1, 1.28), 0));   // nose
            Head.Add(Eyes);
            foreach (int s in new[] { -1, 1 })
            {
                Eyes.Add(Geo.Box(Eye, 0.2, 0.2, 0.1, At(s * 0.45, 0.12, 1.2)));
                Head.Add(Geo.Box(Hair, 0.42, 0.09, 0.1, At(s * 0.45, 0.38, 1.18, s * 6.9)));  // brows
                Head.Add(Geo.Ball(Skin, 0.2, 0.2, 0.2, At(s * 1.38, -0.05, 0), 0));            // ears
            }
            Eyes.Scale.CenterY = 0.12;
            Head.Add(HeadSlot);
            Head.Add(EyesSlot);
            Head.Add(FaceSlot);
            Body.Add(NeckSlot);
            Body.Add(BackSlot);
            ArmR.Add(HandSlot);
        }
    }
}
