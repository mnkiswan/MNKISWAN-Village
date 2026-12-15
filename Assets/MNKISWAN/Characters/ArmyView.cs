using UnityEngine;
using static Kingdom.Grove;

namespace Kingdom
{
    // All gameplay decisions are replicated. This presenter owns only a local rig and VFX.
    internal sealed class ArmyView
    {
        readonly int type;
        readonly Hood hood;
        readonly Transform mark, warning;
        float stateUntil;
        int hp, sequence;
        public Transform Root { get; }
        public float Height => type == 6 ? 6.5f : type == 5 ? 2.9f : 2.2f;

        public ArmyView(Fighter unit, bool female)
        {
            type = unit.Type;
            hp = unit.HP;
            Root = Node(type < 4 ? "Village patrol" : type == 6 ? "Crown guard" : "Raider", null, unit.Point);
            hood = new Hood(Root, type, female);
            if (type >= 4) Root.rotation = Quaternion.Euler(0, 180, 0);
            mark = Node("SWAN mark", Root, Vector3.up * Height);
            for (int s = -1; s <= 1; s += 2)
                Shape(mark, PrimitiveType.Cube, Ink.Gold, .18f * s, 0, 0, .54f, .16f, .16f, s * 38);
            warning = Node("Impact area", null, Vector3.zero);
            if (type >= 4) Ring(warning, type == 6 ? 5 : 2.4f, 0xff4425, .22f);
            warning.gameObject.SetActive(false);
            if (unit.HP <= 0) { Root.gameObject.SetActive(false); return; }
            if (type >= 4) Fx(13, unit.Point, 1.35f);
        }

        public void Release()
        {
            if (warning) Object.Destroy(warning.gameObject);
            if (Root) Object.Destroy(Root.gameObject);
        }

        public static void Fx(int index, Vector3 point, float life = 1.1f, float size = 1)
        {
            var t = Node("Spark", null, point);
            int color = index == 6 || index == 5 ? 0xff7734 : index == 11 || index == 1 ? Ink.Mint : index == 13 || index == 3 ? 0xb46ced : Ink.Gold;
            int count = index == 4 ? 18 : 7;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2 * Mathf.PI / count;
                Shape(t, PrimitiveType.Cube, i % 3 == 0 ? Ink.Ivory : color, Mathf.Sin(a) * .7f, .28f + i % 3 * .22f, Mathf.Cos(a) * .7f, .1f, .26f, .1f, 40 + i * 16);
            }
            t.gameObject.AddComponent<Sparks>().Init(Mathf.Min(.72f, life), size);
        }
        public void Render(Fighter u, float now, Camera eye, AudioSource audio)
        {
            if (hp <= 0) return;
            bool winding = u.Impact > now;
            warning.gameObject.SetActive(winding && hp > 0);
            warning.position = u.Aim + Vector3.up * .15f;
            bool boss = type == 6;
            var delta = u.Point - Root.position;
            Root.position = Vector3.Lerp(Root.position, u.Point, 1 - Mathf.Exp(-16 * Time.deltaTime));
            Vector3 facing = winding || u.Sequence != sequence || now < stateUntil ? u.Aim - Root.position : delta;
            if (Defense.Flat(facing).sqrMagnitude > .002f)
                Root.rotation = Quaternion.Slerp(Root.rotation, Quaternion.LookRotation(Defense.Flat(facing)), Time.deltaTime * 16);
            mark.gameObject.SetActive(u.Mark > 0);
            mark.rotation = eye.transform.rotation; hood?.Pose(delta.sqrMagnitude > .004f, now < stateUntil);
            if (u.HP < hp && u.HP > 0) Fx(type >= 4 ? 7 : 9, u.Point + Vector3.up, .55f, .65f);
            if (u.HP <= 0)
            {
                hp = 0;
                warning.gameObject.SetActive(false); mark.gameObject.SetActive(false);

                Fx(boss ? 4 : 3, u.Point, 2, boss ? 1 : .66f);
                if (type >= 4) audio.PlayOneShot(KingdomArt.Art.dash, .28f);
                Object.Destroy(warning.gameObject);
                Object.Destroy(Root.gameObject, .15f);
                return;
            }
            hp = u.HP;
            if (u.Sequence != sequence)
            {
                sequence = u.Sequence;
                stateUntil = now + (boss ? 1.35f : .55f);
                if (type == 1 || type == 3 || type >= 5)
                {
                    var bolt = Node("Arc", null, Root.position + Vector3.up * 1.4f);
                    Shape(bolt, PrimitiveType.Sphere, type >= 4 ? 0xff6525 : Ink.Mint, 0, 0, 0, .38f, .38f, .38f);
                    bolt.gameObject.AddComponent<Arc>().Launch(u.Aim, Mathf.Max(.24f, u.Impact - now), type == 5 ? 6 : boss ? 5 : type == 1 ? 7 : 1);
                }
                else Fx(type == 4 ? 9 : 8, u.Aim + Vector3.up * .7f, .6f, .55f);
                if (boss || type == 5) audio.PlayOneShot(KingdomArt.Art.strike, .44f);
            }
        }
    }
    internal sealed class Sparks : MonoBehaviour
    {
        float age, life, size;
        public void Init(float duration, float radius) { life = duration; size = radius; transform.localScale = Vector3.zero; }
        void Update()
        {
            age += Time.deltaTime / life;
            if (age >= 1) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * (size * 1.5f * Mathf.Sin(age * Mathf.PI));
            transform.position += Vector3.up * Time.deltaTime * 2;
            transform.Rotate(0, Time.deltaTime * 135, 0);
        }
    }
    internal sealed class Arc : MonoBehaviour
    {
        Vector3 a, b;
        float t, duration;
        int effect;
        public void Launch(Vector3 end, float seconds, int id)
        {
            a = transform.position; b = end; duration = seconds; effect = id;
        }
        void Update()
        {
            t += Time.deltaTime / duration;
            transform.position = Vector3.Lerp(a, b, t) + Vector3.up * (4 * t * (1 - t) * Mathf.Min(4, duration * 6));
            if (t < 1) return;
            ArmyView.Fx(effect, b, 1.4f, effect == 5 ? 1 : .75f);
            Destroy(gameObject);
        }
    }
}
