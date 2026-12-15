using System.Collections.Generic;
using UnityEngine;
using static Kingdom.Grove;
using static UnityEngine.PrimitiveType;

namespace Kingdom
{
    // The network owns the outer transform. The animated skeleton lives entirely below it.
    internal sealed class HeroRig
    {
        readonly Transform model, grip;
        readonly Transform[] bones;
        readonly Quaternion[] bind;
        readonly Vector3 hips;
        readonly Dictionary<string, Transform> joints = new();
        readonly HeroClips clips;
        readonly bool air;
        readonly List<(Transform bone, Vector3 local)> sole = new();
        // Keep a small set of contacts under the heel and toe instead of baking the entire mesh every frame.
        void CacheSole(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            var binds = mesh.bindposes;
            var lowest = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = vertices[i];
                if (p.y > .064f) continue;
                var cell = Vector3Int.FloorToInt(new Vector3(p.x, 0, p.z) * 20);
                if (!lowest.TryGetValue(cell, out var old) || vertices[old].y > p.y) lowest[cell] = i;
            }
            foreach (int i in lowest.Values)
            {
                var bone = weights[i].boneIndex0;
                sole.Add((bones[bone], binds[bone].MultiplyPoint3x4(vertices[i])));
            }
        }
        void GroundFeet()
        {
            float lowest = 0;
            foreach (var contact in sole)
                lowest = Mathf.Min(lowest, contact.bone.TransformPoint(contact.local).y - model.parent.position.y);
            model.localPosition += Vector3.up * Mathf.Min(.22f, -lowest);
        }
        public void Holster() { if (grip) grip.gameObject.SetActive(false); }
        float stride, moving, elapsed, celebrate, beat;
        int previous, kind;
        Transform J(string key) => joints[key];

        public HeroRig(Transform body, bool flying)
        {
            air = flying;
            string role = air ? "SWAN" : "MNKI";
            model = Object.Instantiate(Resources.Load<GameObject>(role), body, false).transform;
            model.localScale = Vector3.one * (air ? 1.58f : 1.55f);
            clips = model.GetComponent<HeroClips>();
            var skin = model.GetComponent<SkinnedMeshRenderer>();
            bones = skin.bones;
            bind = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                joints.Add(bones[i].name, bones[i]);
                bind[i] = bones[i].localRotation;
            }
            hips = J("Hips").localPosition;
            if (!air)
            {
                CacheSole(skin.sharedMesh);
                grip = Node("Violet edge", J("RightHand"), Vector3.zero);
                Shape(grip, Cylinder, 0x271638, 0, 0, 0, .058f, .32f, .058f);
                Shape(grip, Cylinder, Ink.Gold, 0, -.165f, 0, .081f, .046f, .081f);
                Shape(grip, Cube, Ink.Gold, 0, .15f, 0, .35f, .05f, .079f);
                Shape(grip, Cube, 0x502091, 0, .71f, 0, .162f, 1.1f, .055f);
                Shape(grip, Cube, 0xecacff, 0, .72f, 0, .052f, 1.12f, .071f);
                Shape(grip, Cube, 0xa050ff, 0, 1.26f, 0, .116f, .116f, .052f, 45);
                for (int i = -1; i <= 1; i += 2)
                {
                    Shape(grip, Cube, 0xb56aff, i * .104f, .239f, 0, .053f, .29f, .07f, -i * 35);
                    Shape(grip, Cube, 0xce83ff, i * .08f, .719f, 0, .014f, 1.08f, .054f);
                }
            }
            Debug.Log($"HERO loaded {role} {bones.Length} bones, {clips.clips.Length} clips");
        }

        void Direct(string bone, string child, Vector3 direction, float weight)
        {
            var t = J(bone);
            var desired = Quaternion.FromToRotation(J(child).position - t.position, model.TransformDirection(direction));
            t.rotation = Quaternion.Slerp(Quaternion.identity, desired, weight) * t.rotation;
        }
        void Sample(string clipName, float t, float weight)
        {
            if (weight <= 0) return;
            var clip = clips.GetClip(clipName);
            clip.SampleAnimation(model.gameObject, t % clip.length);
            if (weight >= 1) return;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = Quaternion.Slerp(bind[i], bones[i].localRotation, weight);
            J("Hips").localPosition = Vector3.Lerp(hips, J("Hips").localPosition, weight);
        }
        public void Pose(float motion, int action, bool victory)
        {
            float dt = Time.deltaTime;
            moving = Mathf.MoveTowards(moving, motion, dt * 8);
            beat += dt; elapsed += dt;
            if (previous != action) { previous = action; elapsed = 0; kind = action % 10; }
            if (victory) { celebrate += dt; kind = 0; moving = 0; }
            float length = kind == 5 ? .72f : kind == 2 ? (air ? .85f : .31f) : .45f;
            float phase = Mathf.Clamp01(elapsed / length);
            float power = kind == 0 ? 0 : Mathf.Sin(phase * Mathf.PI);
            float wave = Mathf.Sin(beat * 2.7f);
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = bind[i];
            J("Hips").localPosition = hips;
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            if (air)
            {
                float flap = beat * 4.2f;
                if (victory) Sample("Big_Heart_Gesture", celebrate, Mathf.Clamp01(celebrate * 3));
                else
                {
                    model.localRotation = Quaternion.Euler(18 * moving - 5 * power, 0, 3 * Mathf.Sin(beat * 2));
                    for (int i = 0; i < 2; i++)
                    {
                        int s = i == 0 ? -1 : 1;
                        string side = i == 0 ? "Left" : "Right";
                        float reach = (kind == 1 && i == 0) ? power * .3f : power;
                        Direct(side + "UpperArm", side + "LowerArm", new Vector3(s * (.64f + moving * .45f), -.72f + reach, -moving * .48f + reach * .72f), 1);
                        Direct(side + "LowerArm", side + "Hand", new Vector3(s * .55f, -.52f + reach * 1.4f, .3f + reach), 1);
                        Direct(side + "UpperLeg", side + "LowerLeg", new Vector3(s * .12f, -1, .13f + s * (.15f + wave * .1f)), 1);
                        Direct(side + "LowerLeg", side + "Foot", new Vector3(s * .12f, -1, -.53f - s * .23f - moving * .35f), 1);
                    }
                    J("Neck").localRotation *= Quaternion.Euler(-13 * moving + wave * 2, 0, 0);
                }
                model.localPosition = Vector3.up * (.13f * Mathf.Sin(flap - .75f) + power * .18f);
                for (int i = 0; i < 2; i++)
                {
                    int s = i == 0 ? -1 : 1;
                    string bone = i == 0 ? "LeftWing" : "RightWing";
                    var t = J(bone);
                    t.localRotation *= Quaternion.Euler(0, s * 16, s * (34 + 19 * Mathf.Sin(flap) + power * 16));
                    t.localScale = new Vector3(1.65f, 1.11f, 1);
                    J(bone + "Tip").localRotation *= Quaternion.Euler(0, s * 6, s * (14 * Mathf.Sin(flap - .9f) + 10));
                }
                return;
            }
            stride += dt * (.82f + moving * .3f);
            if (victory)
            {
                Sample("Arm_Circle_Shuffle", celebrate, Mathf.Clamp01(celebrate * 2));
                grip.gameObject.SetActive(false);
            }
            else
            {
                Sample("Running", stride, moving);
                J("Spine").localRotation *= Quaternion.Euler(wave * 1.3f * (1 - moving), 0, 0);
                bool swing = kind == 1 || kind == 4;
                float cut = swing ? power : 0;
                float leap = kind == 6 ? power : 0;
                float duck = kind == 2 ? power : 0;
                float turn = kind == 4 ? Mathf.SmoothStep(0, 360, phase) : 0;
                model.localRotation = Quaternion.Euler(0, turn, 0);
                J("Chest").localRotation *= Quaternion.Euler(wave * 1.8f + duck * 28 + leap * 14, -16 * (1 - moving) + cut * (125 * phase - 55), 0);
                J("Head").localRotation *= Quaternion.Euler(0, 9 * (1 - moving), wave * 2);
                float sweep = Mathf.SmoothStep(1, -1, phase);
                Direct("RightUpperArm", "RightLowerArm", new Vector3(.51f + cut * sweep, -.86f + cut + leap * 1.55f, .4f + cut), .8f + cut);
                Direct("RightLowerArm", "RightHand", new Vector3(.3f + cut * sweep, .05f + leap, .84f), .91f);
                Direct("LeftUpperArm", "LeftLowerArm", new Vector3(-.48f, -.9f, .13f + wave * .12f), 1 - moving);
                Direct("LeftLowerArm", "LeftHand", new Vector3(-.25f, -.82f, .53f), 1 - moving);
                var wrist = J("RightHand");
                grip.position = wrist.position + (wrist.position - J("RightLowerArm").position) * .44f;
                var axis = Vector3.Lerp(new Vector3(.86f, .31f, 1 - moving * 1.65f), new Vector3(sweep * 2, .2f, 1), cut);
                grip.rotation = Quaternion.LookRotation(model.TransformDirection(Vector3.Cross(Vector3.right, axis)), model.TransformDirection(axis));
            }
            GroundFeet();
            J("Tail").localRotation *= Quaternion.Euler(8 * wave, -13 + 15 * Mathf.Sin(beat * 4), 0);
            J("TailTip").localRotation *= Quaternion.Euler(0, 17 * Mathf.Sin(beat * 4 - .8f), 10 * wave);
        }
    }
}
