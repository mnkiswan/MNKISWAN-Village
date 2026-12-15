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
                grip = LanternBlade(J("RightHand"));
            }
            Debug.Log($"HERO loaded {role} {bones.Length} bones, {clips.clips.Length} clips");
        }

        static Transform LanternBlade(Transform hand)
        {
            var t = Node("Lantern oath", hand, Vector3.zero);
            Shape(t, Cylinder, 0x32243d, 0, -.02f, 0, .074f, .42f, .074f);
            for (int i = 0; i < 5; i++)
                Shape(t, Cylinder, 0xc38849, 0, -.18f + i * .078f, 0, .08f, .019f, .08f, 12);
            Shape(t, Cube, Ink.Gold, 0, -.26f, 0, .13f, .13f, .09f, 45);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape(t, Cube, Ink.Gold, side * .16f, .2f, 0, .34f, .06f, .11f, side * 23);
                Shape(t, Cube, 0xf8b062, side * .285f, .3f, 0, .06f, .17f, .09f, -side * 14);
                Shape(t, Cube, 0x316579, side * .13f, .28f, 0, .066f, .25f, .073f, -side * 32);
                Shape(t, Cube, Ink.Gold, 0, .21f, .065f * side, .19f, .19f, .05f, 45);
                Shape(t, Cube, Ink.Mint, 0, .21f, .099f * side, .11f, .11f, .05f, 45);
            }
            var blade = Node("Riverglass", t, Vector3.zero);
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            foreach (var (y, width) in new[] { (.22f,.1f), (.44f,.137f), (.53f,.105f), (1.22f,.082f), (1.51f,0f) })
            {
                int start = verts.Count;
                for (int side = -1; side <= 1; side++)
                {
                    verts.Add(new Vector3(width * side, y, side == 0 ? .026f : 0));
                    uv.Add(new Vector2(side, y));
                    int i = verts.Count - 1;
                    if (start > 0 && side != -1) tris.AddRange(new[] { i-4,i-3,i, i-4,i,i-1 });
                }
            }
            var mesh = new Mesh { name = "Riverglass" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            blade.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            blade.gameObject.AddComponent<MeshRenderer>().sharedMaterial = new Material(Resources.Load<Shader>("LanternSteel"));
            var trail = Node("Comet", t, Vector3.up * 1.39f).gameObject.AddComponent<TrailRenderer>();
            trail.time = .13f; trail.minVertexDistance = .08f;
            trail.startWidth = .12f; trail.endWidth = 0;
            trail.sharedMaterial = new Material(KingdomArt.Art.paint);
            trail.sharedMaterial.SetColor("_BaseColor", Tint(0x6cf9ef));
            return t;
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
            else if (celebrate > 0)
            {
                celebrate = 0;
                if (grip) grip.gameObject.SetActive(true);
            }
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
                if (victory) Sample("Big_Heart_Gesture", celebrate, .77f * Mathf.Clamp01(celebrate * 3));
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
                    t.localRotation *= Quaternion.Euler(0, -s * 13, s * (27 + 13 * Mathf.Sin(flap) + power * 9));
                    t.localScale = new Vector3(1.48f, 1.06f, 1);
                    J(bone + "Tip").localRotation *= Quaternion.Euler(0, -s * 6, s * (11 * Mathf.Sin(flap - .9f) + 8));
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
