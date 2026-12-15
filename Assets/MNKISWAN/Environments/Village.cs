using UnityEngine;
using static UnityEngine.PrimitiveType;
using static Kingdom.Grove;

namespace Kingdom
{
    internal static class Village
    {
        const int Wood = 0x633730, Cream = 0xffddae;
        static void House(Transform root, int s, int z, int roof)
        {
            var t = Node("Village home", root, new Vector3(s * ((z >= 84 ? 21 : z >= 22 ? 19 : 15) + Mathf.Abs(z % 3)), 0, z));
            t.localRotation = Quaternion.Euler(0, -s * 90 + Mathf.Sin(z) * 5, 0);
            Shape(t, Cube, Cream, 0, 3, 0, 8, 6, 6);
            Shape(t, Cube, 0x958886, 0, .45f, 0, 8.2f, .9f, 6.2f);
            for (int i = -2; i <= 2; i++)
                Shape(t, Cube, Wood, i * 1.96f, 3, 3.04f, .19f, 6, .25f);
            for (int i = 0; i < 3; i++)
                Shape(t, Cube, Wood, 0, i * 2.72f + .67f, 3.04f, 8.3f, .24f, .24f);
            Shape(t, Cube, Wood, 0, 1.36f, 3.2f, 1.72f, 2.72f, .34f);
            Shape(t, Sphere, Ink.Gold, .53f, 1.35f, 3.45f, .2f, .2f, .19f);
            for (int j = -1; j <= 1; j += 2)
            {
                Shape(t, Cube, roof, j * 2.16f, 7, 0, 5.7f, .48f, 7.5f, -j * 32);
                Shape(t, Cube, Wood, j * 2.16f, 7, 3.75f, 5.7f, .29f, .3f, -j * 32);
                Shape(t, Cube, roof, 0, 6.12f, 0, 4.24f, 4.24f, 5.96f, 45);
                for (int k = 0; k < 2; k++)
                {
                    float y = 1.95f + k * 2.8f;
                    Shape(t, Cube, Wood, 2.9f * j, y, 3.18f, 1.53f, 1.65f, .2f);
                    for (int m = -1; m <= 1; m += 2) Shape(t, Cube, 0xffc75c, 2.9f * j + m * .32f, y, 3.3f, .5f, 1.32f, .08f);
                    Shape(t, Cube, Wood, 2.9f * j, y - .82f, 3.29f, 1.85f, .18f, .44f);
                }
                Shape(t, Sphere, 0xe44425, j * 1.36f, 2.4f, 3.56f, .57f, .8f, .56f);
                Shape(t, Cylinder, Ink.Gold, j * 1.36f, 2, 3.56f, .25f, .16f, .25f);
            }
            Shape(t, Cube, 0x837275, -2, 7, -1, .94f, 3.8f, 1);
            Shape(t, Cube, Wood, -2, 8.92f, -1, 1.12f, .4f, 1.2f);
        }
        public static void Lotus(Transform root, float size)
        {
            var t = Node("Lotus", root, Vector3.zero);
            t.localScale = Vector3.one * size;
            for (int j = 0; j < 8; j++)
            {
                var leaf = Node("Petal", t, Vector3.zero);
                leaf.localRotation = Quaternion.Euler(0, j * 45, 0);
                Shape(leaf, Sphere, j % 2 == 0 ? 0xff899b : 0xffc3c4, 0, .045f, .55f, .45f, .115f, 1.04f);
            }
            Shape(t, Cylinder, Ink.Gold, 0, .11f, 0, .55f, .11f, .55f);
        }
        static void Tree(Transform root, float x, float z, bool pink)
        {
            var t = Node(pink ? "Flowering cherry" : "Orchard", root, new Vector3(x, 0, z));
            Shape(t, Cylinder, Wood, 0, 2.15f, 0, .75f, 4.3f, .75f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 2.35f;
                int c = pink ? (k % 2 == 0 ? 0xf584a1 : 0xffb4c6) : (k % 2 == 0 ? 0x569f48 : 0x99c844);
                Shape(t, Sphere, c, Mathf.Cos(a) * 1.72f, 4 + k * .48f, Mathf.Sin(a) * 1.72f, 4.5f, 3.9f, 4.6f);
            }
            for (int i = -1; i <= 1; i += 2) Shape(t, Cylinder, Wood, i * .85f, 3, 0, .44f, 3, .44f, -i * 39);
        }
        static void Lantern(Transform t, float x, float y, float z)
        {
            Shape(t, Sphere, 0xf0432b, x, y, z, .79f, 1.02f, .79f);
            for (int i = -1; i <= 1; i += 2) Shape(t, Cylinder, Ink.Gold, x, y + i * .46f, z, .47f, .11f, .47f);
            Shape(t, Cylinder, 0xf7901f, x, y - .72f, z, .09f, .54f, .09f);
        }
        static void Stall(Transform root, int s, int z, int color)
        {
            var t = Node("Fruit stall", root, new Vector3(11.8f * s, 0, z));
            t.localRotation = Quaternion.Euler(0, -90 * s, 0);
            Shape(t, Cube, Wood, 0, .66f, 0, 5, 1.3f, 2.4f);
            Shape(t, Cube, 0xcd8643, 0, 1.33f, 0, 5.4f, .16f, 2.67f);
            for (int i = -1; i <= 1; i += 2)
            {
                Shape(t, Cylinder, Wood, 2.47f * i, 1.95f, 0, .18f, 3.9f, .18f);
                Lantern(t, 2.4f * i, 2.88f, 1.45f);
            }
            for (int j = -4; j <= 4; j++)
            {
                int tone = j % 2 == 0 ? color : 0xffe5ae;
                Shape(t, Cube, tone, j * .66f, 3.8f, 0, .66f, .19f, 3.74f).localRotation = Quaternion.Euler(11, 0, 0);
                Shape(t, Sphere, tone, j * .66f, 3.37f, 1.8f, .67f, .76f, .22f);
                for (int k = 0; k < 3; k++) Shape(t, Sphere, j < -1 ? 0xff9933 : j < 2 ? 0xb2cc3b : 0xee4254, j * .52f, 1.65f + (k == 1 ? .23f : 0), k * .55f - .43f, .55f, .51f, .56f);
            }
        }
        static void Bridge(Transform root)
        {
            var river = Node("Lotus river", root, new Vector3(0, 0, 64));
            Shape(river, Cube, 0x21adc2, 0, -.69f, 0, 160, .3f, 21);
            for (int i = -10; i <= 10; i++) Shape(river, Cube, i % 2 == 0 ? 0xd88a4a : 0xe59c58, 0, -.15f, i, 14.8f, .3f, .966f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int j = 0; j < 2; j++) Shape(river, Cube, 0xaf3423, s * 6.95f, .52f + j * .6f, 0, .23f, .19f, 21);
                for (int i = -3; i <= 3; i++)
                {
                    float h = i % 3 == 0 ? 2.9f : 1.5f;
                    Shape(river, Cube, 0xb02f26, s * 6.95f, h / 2, i * 3.36f, .46f, h, .46f);
                    Shape(river, Sphere, Ink.Gold, s * 6.95f, h, i * 3.36f, .55f, .52f, .55f);
                    if (h > 2) Lantern(river, s * 6.95f, h + .8f, i * 3.36f);
                }
                for (int i = 0; i < 39; i++)
                {
                    float x = s * Random.Range(8f, 27f), z = Random.Range(-9f, 9f);
                    Shape(river, Sphere, 0x91ece4, x, -.53f, z, Random.Range(.8f, 3.8f), .045f, .18f);
                    if (i % 3 != 0) continue;
                    Shape(river, Cylinder, 0x459665, x, -.48f, z, 1.6f, .11f, 1.6f);
                    if (i % 2 == 0) Lotus(Node("Water lily", river, new Vector3(x, -.41f, z)), .65f);
                }
                Pavilion(river, new Vector3(s * 23, -1.3f, 0), 1.55f, 2);
            }
        }
        public static Transform Build(Transform parent)
        {
            var root = Node("Village", parent, new Vector3(34, 0, 0));
            var state = Random.state; Random.InitState(771);
            Shape(root, Cube, 0x91bc50, 0, -.58f, 4, 166, 1, 100);
            Shape(root, Cube, 0x91bc50, 0, -.58f, 116, 166, 1, 84);
            Shape(root, Cube, 0xe2b078, 0, -.079f, 14, 8, .15f, 80);
            Shape(root, Cube, 0xe2b078, 0, -.079f, 96, 8, .15f, 44);
            Shape(root, Cube, 0xe2b078, 0, -.069f, 2, 31, .15f, 6);
            Shape(root, Cube, 0xe7b57c, 0, -.067f, 35, 20, .15f, 28);
            Shape(root, Cylinder, 0xf0c892, 0, -.06f, 99, 28, .16f, 28);
            var square = Node("Festival circle", root, new Vector3(0, .015f, 99));
            Ring(square, 11, 0xc96442, .46f); Ring(square, 10.4f, 0xffe8a9, .31f);
            Ring(square, 6.6f, 0xe39c60, .25f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Shape(square, Cube, 0xd9744d, 8.6f * Mathf.Sin(a), .03f, 8.6f * Mathf.Cos(a), .78f, .034f, .78f).localRotation = Quaternion.Euler(0, 45 + i * 30, 0);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (int z in new[] { -20, -9, 2, 13, 25, 36, 47, 81, 92, 103, 114 })
                {
                    House(root, s, z, z % 3 == 0 ? 0x305272 : 0xba4230);
                    if (z < 22 || z >= 81) Tree(root, s * (z < 22 ? 11 : 15), z + 5, z >= 81);
                }
                for (int j = 0; j < 4; j++) Stall(root, s, 24 + 7 * j, (j + s + 1) % 3 == 0 ? 0x008c8c : j % 2 == 0 ? 0xda4741 : 0xe88a21);
                Tree(root, s * 12, 50, false); Tree(root, s * 12, 78, true);
                for (int j = 0; j < 130; j++)
                {
                    float z = Random.Range(-20f, 115f);
                    if (z > 53 && z < 75) continue;
                    if (z < 21 || z > 75 && z < 85) Shape(root, Sphere, 0xd5a56e, s * Random.Range(.1f, 4.1f), -.05f, z, Random.Range(.42f, 1.4f), .14f, Random.Range(.36f, .82f));
                    float x = s * Random.Range(z > 84 ? 12.6f : z > 21 && z < 48 ? 9 : 4.8f, z > 84 ? 16 : 10.5f);
                    Shape(root, Sphere, 0x68a442, x, .04f, z, .88f, .36f, .54f);
                    Shape(root, Sphere, j % 2 == 0 ? 0xffdf56 : 0xfff3fa, x, .23f, z, .22f, .19f, .21f);
                }
                for (int i = 0; i < 10; i++) Shape(root, Sphere, 0x629c82, s * 36, -5, i * 16 - 20, 28, Random.Range(24, 40), 26);
                for (int i = 0; i < 6; i++)
                {
                    float z = 83 + i * 6;
                    Shape(root, Cylinder, Wood, 13 * s, 2, z, .19f, 4, .19f);
                    Lantern(root, 13 * s, 4.34f, z);
                }
            }
            Bridge(root);
            Shape(root, Cube, 0x71a475, 0, -.58f, 202, 166, 1, 88);
            Shape(root, Cube, 0xe2b078, 0, -.079f, 155, 8, .15f, 74);
            Shape(root, Cylinder, 0x83cbb2, -6, -.065f, 132, 14, .16f, 14);
            Shape(root, Cylinder, 0xd3956b, 6, -.065f, 166, 14, .16f, 14);
            Shape(root, Cylinder, 0x667791, 0, -.06f, 201, 29, .16f, 29);
            var crown = Node("Crown Court", root, new Vector3(0, .03f, 201));
            Ring(crown, 12, Ink.Gold, .38f);
            Ring(crown, 8, Ink.Ivory, .15f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = 122; z <= 146; z += 6) Tree(root, side * 15, z, z % 4 == 0);
                for (int z = 150; z <= 186; z += 6)
                {
                    Shape(root, Sphere, z % 4 == 0 ? 0xaf664b : 0xd78953, side * 22, -3, z, 18, Random.Range(18, 36), 13);
                    Lantern(root, side * 12, 2, z);
                    Shape(root, Cylinder, Wood, side * 12, .8f, z, .21f, 1.6f, .21f);
                }
                Pavilion(root, new Vector3(side * 19, 0, 199), 1.6f, 3);
            }
            Pavilion(root, new Vector3(0, 0, 229), 2.95f, 4);
            Pavilion(root, new Vector3(0, 0, -27), 1.9f, 2);
            for (int i = -2; i <= 2; i++) Shape(root, Sphere, 0x598477, i * 19, -5, 250, 36, 40, 33);
            Random.state = state;
            return root;
        }
    }
}
