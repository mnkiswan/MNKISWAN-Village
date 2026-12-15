using UnityEngine;
using static Kingdom.Grove;
using static UnityEngine.PrimitiveType;

namespace Kingdom
{
    public sealed class Spell : MonoBehaviour
    {
        bool sun, big;
        float age;
        Transform ring;
        Light glow;
        public static void Cast(Vector3 origin, Vector3 target, bool air, bool strong)
        {
            var fx = Node(air ? "Solar flare" : "Moon arc", null, air ? target : Defense.Flat(origin));
            var spell = fx.gameObject.AddComponent<Spell>();
            spell.sun = air; spell.big = strong;
            var dir = Defense.Flat(target - origin);
            if (dir.sqrMagnitude > .001f) fx.rotation = Quaternion.LookRotation(dir);
            spell.ring = Node("Crest", fx, Vector3.up * (air ? .16f : 1));
            var t = spell.ring;
            spell.glow = Node("Light", fx, Vector3.up * 2).gameObject.AddComponent<Light>();
            spell.glow.color = Tint(air ? 0xffb02b : 0xb534ff);
            spell.glow.range = strong ? 11 : 7;
            if (air)
            {
                Beam(fx, origin + Vector3.up, target + Vector3.up, .1f);
                if (!strong) return;
                Ring(t, 6, 0xffb222, .14f);
                Ring(t, 5.3f, 0xfff5ba, .07f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var ray = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Beam(fx, target + ray * 3.6f + Vector3.up * 11, target + ray * 3, .14f);
                    Shape(t, Cube, 0xffc232, 5.6f * ray.x, .05f, 5.6f * ray.z, .48f, .09f, .48f).localRotation = Quaternion.Euler(0, 45, 0);
                }
                Beam(fx, target + Vector3.up * 14, target, .52f);
            }
            else
            {
                int n = strong ? 42 : 24;
                for (int i = 0; i < n; i++)
                {
                    float u = (float)i / n;
                    float angle = (u - .5f) * (strong ? 350 : 210);

                    var edge = Node("Blade", t, Vector3.zero);
                    edge.localRotation = Quaternion.Euler(0, angle, 0);
                    float thick = Mathf.Sin(u * Mathf.PI);
                    float r = strong ? 5 : 4;
                    Shape(edge, Cube, 0x9225ff, 0, .6f * u, r - .38f * thick, .83f, .1f + .15f * thick, .92f * thick + .05f);
                    Shape(edge, Cube, 0xe6b5ff, 0, .6f * u + .06f, r + .06f, .86f, .09f, .16f);
                }
            }
        }
        public static void Gale(Vector3 origin)
        {
            var fx=Node("Wing gale",null,Defense.Flat(origin));
            var spell=fx.gameObject.AddComponent<Spell>();
            spell.big=true;
            spell.ring=Node("Feathers",fx,Vector3.up*.28f);
            spell.glow=fx.gameObject.AddComponent<Light>();
            spell.glow.color=Tint(0x62eaff);
            spell.glow.range=9;
            Ring(spell.ring,8,0x54dfff,.16f);
            Ring(spell.ring,7.4f,Ink.Ivory,.08f);
            for (int i=0;i<16;i++)
            {
                var wing=Node("Plume",spell.ring,Vector3.zero);
                wing.localRotation=Quaternion.Euler(0,i*22.5f,0);
                Shape(wing,Sphere,i%2==0?Ink.Ivory:Ink.Mint,0,.4f+i%3*.35f,7,.26f,1.85f,.33f,54);
            }
        }

        static void Beam(Transform parent, Vector3 a, Vector3 b, float width)
        {
            var delta = b - a;
            if (delta.sqrMagnitude < .005f) return;
            var t = Node("Sunlight", parent, Vector3.zero);
            t.position = (a + b) * .5f;
            t.rotation = Quaternion.FromToRotation(Vector3.up, delta);
            Shape(t, Cylinder, 0xffad13, 0, 0, 0, width, delta.magnitude, width);
            Shape(t, Cylinder, 0xffffbb, 0, 0, 0, width * .68f, delta.magnitude + .1f, width * 1.16f);
        }
        void Update()
        {
            age += Time.deltaTime / (big ? .48f : .26f);
            if (age >= 1) { Destroy(gameObject); return; }
            glow.intensity = (big ? 23 : 12) * (1 - age);
            float size = Mathf.Lerp(.45f, 1.03f, Mathf.Sin(age * Mathf.PI * .5f));
            ring.localScale = new Vector3(size, 1 - age, size);
            ring.localRotation = Quaternion.Euler(sun ? 0 : 11, age * (sun ? 36 : 165) - (sun ? 0 : 70), 0);
            if (sun && age > .62f) transform.localScale = new Vector3(1, (1 - age) / .38f, 1);
        }
    }
}
