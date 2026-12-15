using UnityEngine;
using static Kingdom.Grove;
using static UnityEngine.PrimitiveType;

namespace Kingdom
{
    // The village patrol and the masked raiders share a simple joint layout.
    internal class Hood
    {
        readonly Transform[] arms = new Transform[2], legs = new Transform[2];
        readonly int type;
        public Hood(Transform root, int role, bool female)
        {
            type = role;
            bool friend = role < 4;
            int[] colors = { 0x167e8d, 0x488534, 0xe55b2c, 0x6353b7, 0x30283e, 0x71296d, 0xb32d37 };
            int hood = colors[role], bone = friend ? 0xbd7349 : 0xffe4b8, shadow = 0x241d36;
            root.localScale = Vector3.one * (role == 6 ? 2.55f : role == 5 ? 1.1f : friend ? .93f : 1);
            if (friend)
            {
                if (female)
                {
                    Shape(root, Sphere, 0x392341, 0, 1.55f, -.34f, 1.14f, 1.23f, .77f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Shape(root, Sphere, 0x392341, side * .51f, 1.95f, -.22f, .46f, .49f, .47f);
                        Shape(root, Cube, 0xff8090, side * .51f, 1.94f, .11f, .22f, .22f, .12f, 45);
                    }
                }
                else Shape(root, Cube, Ink.Mint, 0, 1.99f, .54f, .19f, .19f, .08f, 45);
                Shape(root, Sphere, bone, 0, 1.66f, .06f, 1.04f, .94f, .96f);
                Shape(root, Sphere, hood, 0, 1.94f, -.04f, 1.12f, .62f, 1.06f);
                Shape(root, Cylinder, Ink.Gold, 0, 1.95f, 0, 1.14f, .11f, 1.12f);
                Shape(root, Sphere, Ink.Gold, 0, 2.27f, 0, .22f, .23f, .22f);
                Shape(root, Sphere, 0xffc28a, 0, 1.52f, .49f, .48f, .28f, .17f);
                Shape(root, Sphere, shadow, 0, 1.54f, .569f, .14f, .08f, .08f);
                Shape(root, Capsule, hood, 0, .92f, 0, .71f, .84f, .62f);
                Shape(root, Cube, Ink.Gold, 0, 1, .32f, .18f, .18f, .08f, 45);
                for (int s = -1; s <= 1; s += 2)
                {
                    Shape(root, Sphere, shadow, s * .19f, 1.72f, .5f, .12f, .18f, .09f);
                    Shape(root, Sphere, 0xffffff, s * .19f, 1.77f, .54f, .04f, .04f, .04f);
                    Shape(root, Sphere, bone, s * .52f, 1.69f, 0, .32f, .36f, .21f);
                }
                Shape(root, Cylinder, Ink.Gold, 0, 1.2f, 0, .78f, .12f, .69f);
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape(root, Cube, role == 5 ? 0xe48bff : 0x716990, side * .47f, 2, 0, .15f, .54f, .22f, -side * 32);
                    Shape(root, Cube, shadow, side * .41f, 1.17f, 0, .36f, .2f, .55f, -side * 20);
                }
                Shape(root, Sphere, hood, 0, 1.62f, -.09f, 1.15f, 1.13f, 1.12f);
                Shape(root, Sphere, shadow, 0, 1.62f, .28f, 1.04f, 1, .58f);
                Shape(root, Sphere, bone, 0, 1.64f, .42f, .84f, .78f, .54f);
                Shape(root, Cube, bone, 0, 1.34f, .47f, .52f, .31f, .23f);
                Shape(root, Sphere, shadow, 0, 1.5f, .685f, .09f, .12f, .07f);
                Shape(root, Capsule, hood, 0, .9f, -.08f, .63f, .84f, .48f);
                Shape(root, Cube, bone, 0, .93f, .18f, .09f, .54f, .1f);
                for (int j = 0; j < 3; j++)
                {
                    Shape(root, Capsule, bone, 0, .85f + j * .123f, .19f, .068f, .45f, .1f, 90);
                    Shape(root, Cube, shadow, (j - 1) * .11f, 1.24f, .59f, .035f, .09f, .04f);
                }
                if (role == 6)
                {
                    Shape(root, Cylinder, Ink.Gold, 0, 2.08f, -.08f, 1.15f, .21f, 1.15f);
                    for (int j = 0; j < 8; j++)
                    {
                        float a = j * Mathf.PI / 4;
                        Shape(root, Cube, Ink.Gold, .46f * Mathf.Sin(a), 2.27f, -.08f + .46f * Mathf.Cos(a), .19f, j % 2 == 0 ? .58f : .33f, .18f);
                    }
                    Shape(root, Cube, 0x00a39e, 0, 2.12f, .52f, .24f, .24f, .11f, 45);
                    Shape(root, Sphere, hood, 0, .92f, -.28f, 1.28f, 1.43f, .53f);
                    for (int j = -1; j <= 1; j += 2) Shape(root, Sphere, Ink.Gold, j * .45f, 1.14f, 0, .48f, .32f, .59f);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                if (!friend)
                {
                    Shape(root, Sphere, shadow, s * .19f, 1.66f, .65f, .26f, .3f, .14f);
                    Shape(root, Sphere, 0xd36aff, s * .19f, 1.66f, .72f, .09f, .12f, .06f);
                }
                arms[i] = Node("Hand", root, new Vector3(.34f * s, 1.15f, 0));
                legs[i] = Node("Stride", root, new Vector3(.19f * s, .64f, 0));
                Shape(legs[i], Capsule, friend ? shadow : bone, 0, -.3f, 0, .11f, .52f, .11f);
                Shape(legs[i], Sphere, hood, 0, -.54f, .08f, .26f, .21f, .38f);
                Shape(arms[i], Capsule, friend ? hood : bone, .1f * s, -.27f, 0, .12f, .57f, .12f, s * 19);
                Shape(arms[i], Sphere, shadow, .19f * s, -.52f, 0, .22f, .22f, .23f);
            }
            if (role == 1)
            {
                for (int s = -1; s <= 1; s += 2)
                    Shape(arms[1], Cube, Ink.Gold, .26f, -.36f + .31f * s, .28f, .08f, .74f, .09f, s * 26);
                Shape(arms[1], Cube, Ink.Mint, .11f, -.36f, .28f, .025f, 1.29f, .025f);
            }
            else if (role == 5 || role == 3)
            {
                Shape(arms[1], Cylinder, 0x60372d, .26f, -.23f, .15f, .085f, 1.33f, .085f);
                Shape(arms[1], Sphere, role == 5 ? 0xff5723 : Ink.Mint, .26f, .46f, .15f, .34f, .46f, .34f);
                Shape(arms[1], Cylinder, Ink.Gold, .26f, .28f, .15f, .34f, .08f, .34f);
            }
            else
            {
                if (role == 2)
                {
                    Shape(arms[0], Cube, Ink.Mint, -.18f, -.52f, .42f, .11f, .09f, .8f);
                    Shape(root, Cube, 0x492051, 0, 1.47f, .55f, .66f, .2f, .11f);
                }
                if (role == 0 || role == 6)
                {
                    Shape(arms[0], Sphere, Ink.Gold, -.14f, -.43f, .18f, .93f, .98f, .26f);
                    Shape(arms[0], Sphere, hood, -.14f, -.43f, .25f, .76f, .82f, .25f);
                    Shape(arms[0], Cube, Ink.Gold, -.14f, -.43f, .39f, .33f, .33f, .09f, 45);
                }
                Shape(arms[1], Cube, 0x807b9e, .18f, -.51f, .56f, .13f, .11f, 1.1f);
                Shape(arms[1], Cube, 0xc29058, .18f, -.51f, .19f, .53f, .11f, .1f);
            }
            if (Title.Phone)
            {
                BatchOutfit(root,role,female,0);
                for (int i=0;i<2;i++)
                {
                    BatchOutfit(arms[i],role,female,1+i);
                    BatchOutfit(legs[i],role,female,3+i);
                }
            }
        }
        public void Pose(bool moving, bool attack)
        {
            for (int i = 0; i < 2; i++)
            {
                float step = moving ? Mathf.Sin(Time.time * 13) * (i * 2 - 1) * 39 : 0;
                legs[i].localRotation = Quaternion.Euler(step, 0, 0);
                arms[i].localRotation = Quaternion.Euler(attack ? (type == 6 ? -105 : -67) : -step - 14, 0, 0);
            }
        }
    }
}
