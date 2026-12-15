using UnityEngine;
using static Kingdom.Grove;
using static UnityEngine.PrimitiveType;

namespace Kingdom
{
    internal sealed class Figure
    {
        public readonly Transform Root;
        readonly HeroRig rig;
        public int action;

        public Figure(string name, Vector3 pos, int role)
        {
            Root = Node(name, null, pos);
            if (role == 0 || role == 1)
            {
                rig = new HeroRig(Root, role == 1);
                return;
            }
            const int skin = 0xbb6a43, hair = 0x3f201e, top = 0xffa542;
            Root.localScale = Vector3.one * .66f;
            Shape(Root, Capsule, top, 0, 1, 0, .78f, 1, .56f);
            Shape(Root, Sphere, skin, 0, 1.79f, .06f, 1.05f, 1, .94f);
            Shape(Root, Sphere, hair, 0, 1.94f, -.06f, 1.16f, 1.1f, 1.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape(Root, Sphere, hair, s * .19f, 1.81f, .491f, .135f, .21f, .078f, s * 12);
                Shape(Root, Sphere, 0xffffff, s * .19f, 1.86f, .528f, .046f, .056f, .025f);
                Shape(Root, Sphere, skin, s * .53f, 1.78f, 0, .29f, .37f, .21f);
                Shape(Root, Capsule, top, s * .43f, 1, 0, .27f, .62f, .27f, s * 18);
                Shape(Root, Sphere, skin, s * .53f, .74f, .04f, .26f, .28f, .28f);
                Shape(Root, Capsule, 0x292136, s * .19f, .46f, 0, .29f, .65f, .31f);
                Shape(Root, Sphere, top, s * .19f, .15f, .09f, .36f, .29f, .52f);
            }
            if (Title.Phone) BatchOutfit(Root,-1,false,0);
        }
        public void Holster() => rig?.Holster();
        public void Pose(float run, bool victory = false) => rig?.Pose(run, action, victory);
    }
}
