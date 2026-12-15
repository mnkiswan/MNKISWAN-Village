using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.PrimitiveType;

namespace Kingdom
{
    internal static class Grove
    {
        static readonly Dictionary<PrimitiveType, Mesh> Meshes = new();
        static readonly Dictionary<int, Material> Paint = new();
        public static Color Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Transform Node(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = pos; return t;
        }
        // Shared smooth low-poly sphere for foliage and painted detail on phones.
        static Mesh MobileSphere()
        {
            const int slices=12, bands=8;
            var normals = new Vector3[(bands+1)*slices];
            var vertices = new Vector3[normals.Length];
            var faces = new List<int>(6*slices*(bands-1));
            for (int j=0;j<=bands;j++)
            for (int i=0;i<slices;i++)
            {
                float phi = Mathf.PI*j/bands, theta = 2*Mathf.PI*i/slices;
                int a=j*slices+i, b=j*slices+(i+1)%slices;
                normals[a]=new Vector3(Mathf.Sin(phi)*Mathf.Sin(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Cos(theta));
                vertices[a]=normals[a]*.5f;
                if (j==bands) continue;
                if (j>0) { faces.Add(a); faces.Add(a+slices); faces.Add(b); }
                if (j<bands-1) { faces.Add(b); faces.Add(a+slices); faces.Add(b+slices); }
            }
            return new Mesh {name="Mobile sphere", vertices=vertices, normals=normals, triangles=faces.ToArray()};
        }

        public static Transform Shape(Transform parent, PrimitiveType type, int color, float x, float y, float z, float w, float h, float d, float roll = 0)
        {
            if (!Meshes.TryGetValue(type, out var mesh) || !mesh)
            {
                if (type==Sphere && Title.Phone) mesh=Meshes[type]=MobileSphere();
                else
                {
                    var sample = GameObject.CreatePrimitive(type);
                    mesh = Meshes[type] = sample.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(sample);
                }
            }
            var go = new GameObject("Detail", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            t.localScale = new Vector3(w, type == Cylinder || type == Capsule ? h / 2 : h, d);
            t.localRotation = Quaternion.Euler(0, 0, roll);
            if (!Paint.TryGetValue(color, out var mat) || !mat)
            {
                mat = new Material(KingdomArt.Art.paint);
                mat.SetColor("_BaseColor", Tint(color));
                Paint[color] = mat;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return t;
        }

        // Use one palette texture with the existing lit material. Each rigid part
        // gets a constant UV, so lighting, fog and colour stay consistent.
        static readonly Dictionary<Material,Vector2> swatches = new();
        static readonly Dictionary<(int,bool,int),Mesh> outfits = new();
        static Texture2D palette;
        static Material fabric;
        static bool dirty;

        static Vector2 Swatch(Material paint)
        {
            if (!palette)
            {
                palette = new Texture2D(256,1,TextureFormat.RGBA32,false)
                    { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
                fabric = new Material(KingdomArt.Art.paint);
                fabric.SetColor("_BaseColor", Color.white);
                fabric.SetTexture("_BaseMap",palette);
                swatches.Clear();
            }
            if (swatches.TryGetValue(paint,out var uv)) return uv;
            int index=swatches.Count;
            palette.SetPixel(index,0,paint.GetColor("_BaseColor"));
            dirty=true;
            return swatches[paint]=new Vector2((index+.5f)/palette.width,.5f);
        }

        static Mesh Pack(Transform pivot,List<MeshFilter> parts,Mesh cached=null)
        {
            if (!cached)
            {
                var pieces=new CombineInstance[parts.Count];
                var uv=new List<Vector2>();
                var local=pivot.worldToLocalMatrix;
                for (int i=0;i<parts.Count;i++)
                {
                    var source=parts[i];
                    var mesh=source.sharedMesh;
                    pieces[i]=new CombineInstance { mesh=mesh, transform=local*source.transform.localToWorldMatrix };
                    var color=Swatch(source.GetComponent<MeshRenderer>().sharedMaterial);
                    for (int j=0;j<mesh.vertexCount;j++) uv.Add(color);
                }
                cached=new Mesh {name="Painted details"};
                if (uv.Count>65535) cached.indexFormat=IndexFormat.UInt32;
                cached.CombineMeshes(pieces);
                cached.SetUVs(0,uv);
                cached.UploadMeshData(true);
            }
            var batch=Node("Painted details",pivot,Vector3.zero);
            batch.gameObject.AddComponent<MeshFilter>().sharedMesh=cached;
            var renderer=batch.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=fabric;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            foreach (var part in parts)
            {
                part.gameObject.SetActive(false);
                Object.Destroy(part.gameObject);
            }
            return cached;
        }

        static void FlushPalette()
        {
            if (dirty) palette.Apply(false,false);
            dirty=false;
        }

        public static void BatchVillage(Transform root,List<Mesh> owned)
        {
            // Keep the ground separate from tall objects that fade out when
            // the camera passes behind them. Cull patches independently.
            var tiles=new Dictionary<(int,int,bool),List<MeshFilter>>();
            foreach (var part in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!part.sharedMesh.isReadable || part.transform.childCount!=0) continue;
                var bounds=part.GetComponent<MeshRenderer>().bounds;
                if (bounds.size.sqrMagnitude>400) continue;
                var p=bounds.center;
                var tile=(Mathf.FloorToInt(p.x/8),Mathf.FloorToInt(p.z/10),bounds.max.y>1.7f);
                if (!tiles.TryGetValue(tile,out var group)) tiles[tile]=group=new List<MeshFilter>();
                group.Add(part);
            }
            foreach (var parts in tiles.Values)
                if (parts.Count>=2) owned.Add(Pack(root,parts));
            FlushPalette();
        }

        public static void BatchOutfit(Transform pivot,int role,bool female,int joint)
        {
            var parts=new List<MeshFilter>();
            foreach (Transform child in pivot)
                if (child.childCount==0 && child.TryGetComponent<MeshFilter>(out var filter) &&
                    filter.sharedMesh.isReadable) parts.Add(filter);
            if (parts.Count<2) return;
            var key=(role,female,joint);
            outfits.TryGetValue(key,out var cached);
            outfits[key]=Pack(pivot,parts,cached);
            FlushPalette();
        }

        static readonly Dictionary<(float, float), Mesh> Rings = new();
        public static void Ring(Transform parent, float r, int color, float width = .09f)
        {
            var shape = Shape(parent, Cube, color, 0, .04f, 0, 1, 1, 1);
            if (!Rings.TryGetValue((r, width), out var mesh) || !mesh)
            {
                // Reuse one annulus for each size across impact warnings and spell casts.
                const int segments = 48;
                var vertices = new Vector3[segments * 2];
                var triangles = new int[segments * 6];
                for (int i = 0; i < segments; i++)
                {
                    float a = i * 2 * Mathf.PI / segments;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    int v = i * 2, next = (v + 2) % vertices.Length, t = i * 6;
                    vertices[v] = dir * (r - width / 2);
                    vertices[v + 1] = dir * (r + width / 2);
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = next;
                    triangles[t + 3] = next; triangles[t + 4] = v + 1; triangles[t + 5] = next + 1;
                }
                mesh = new Mesh { name = "Ring", vertices = vertices, triangles = triangles };
                mesh.RecalculateNormals();
                Rings[(r, width)] = mesh;
            }
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public static void Pavilion(Transform root, Vector3 at, float size, int tiers)
        {
            var t = Node("Pavilion", root, at); t.localScale = Vector3.one * size;
            const int gold = 0xffbb40, beam = 0x953d2f;
            Shape(t, Cylinder, 0xd99d6b, 0, .24f, 0, 6, .48f, 6);
            Shape(t, Cylinder, 0xffd786, 0, 1.8f, 0, 4, 3, 4);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                var post = Node("Veranda", t, new Vector3(Mathf.Sin(a) * 2.36f, 0, Mathf.Cos(a) * 2.36f));
                post.localRotation = Quaternion.Euler(0, i * 45, 0);
                Shape(post, Cylinder, beam, 0, 1.9f, 0, .32f, 3, .32f);
                Shape(post, Cylinder, gold, 0, 2.9f, 0, .43f, .3f, .43f);
                Shape(post, Cube, 0x483041, .83f, 1.5f, -.71f, 1, 2, .22f, -1).localRotation = Quaternion.Euler(0, 22.5f, 0);
            }
            for (int i = 0; i < tiers; i++)
            {
                float y = 3.4f + i * 1.95f, w = 7 - i * .92f;
                Shape(t, Cylinder, gold, 0, y, 0, w, .2f, w);
                for (int j = 0; j < 5; j++)
                {
                    float s = w * (1 - j * .16f);
                    Shape(t, Cylinder, j % 2 == 0 ? 0x15787b : 0x125065, 0, y + .24f + j * .32f, 0, s, .43f, s);
                }
                Shape(t, Cylinder, beam, 0, y + 1.8f, 0, w * .45f, .5f, w * .45f);
            }
            Shape(t, Sphere, gold, 0, 3.6f + tiers * 1.95f, 0, .94f, 1.6f, .94f);
            Shape(t, Cylinder, gold, 0, 4.4f + tiers * 1.95f, 0, .12f, 2, .12f);
        }

        public static Camera Build(bool dungeon = false)
        {
            var root = Node("Monkey Kingdom • riverside court", null, Vector3.zero);
            var sun = Node("Afternoon", root, Vector3.zero).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(48, -34, 0);
            sun.color = Tint(0xffedd1); sun.intensity = 1.04f; sun.shadows = Application.platform == RuntimePlatform.WebGLPlayer ? LightShadows.None : LightShadows.Soft; sun.shadowStrength = .62f;
            RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Tint(0xf0e3cc); RenderSettings.ambientEquatorColor = Tint(0xabb9cb);
            RenderSettings.ambientGroundColor = Tint(0xc09784);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 18;
            RenderSettings.fogEndDistance = 68; RenderSettings.fogColor = Tint(0xffdfa6);
            var camera = Node("Kingdom camera", root, Vector3.zero).gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Tint(0xffe2a7);
            camera.nearClipPlane = .08f; camera.farClipPlane = 130; camera.fieldOfView = 55; camera.cullingMask = ~0;
            camera.gameObject.AddComponent<AudioListener>();
            if (dungeon) return camera;
            var old = Random.state; Random.InitState(1812);
            Shape(root, Cylinder, 0x3cbfc2, 0, -1.3f, 0, 110, 1, 110);
            Shape(root, Cube, 0x829f49, 0, -1.08f, 1, 26, 2, 29);
            Shape(root, Cube, 0x987554, 0, -2, 1, 25, 3.5f, 30);
            for (int x = -5; x <= 5; x++) for (int z = -5; z <= 6; z++)
            {
                if (Mathf.Abs(x) > 1 && Mathf.Abs(z) > 1 && x * x + z * z > 17) continue;
                Shape(root, Cube, Random.value > .5 ? 0xe1ba85 : 0xd8ac76, x * 2.18f, -.105f, z * 2.18f, 2.155f, .2f, 2.155f).Rotate(0, Random.Range(-1f, 1f), 0);
            }
            Shape(root, Cylinder, 0xb6784c, 0, 0, 0, 7, .04f, 7);
            Shape(root, Cylinder, 0xe7b471, 0, .023f, 0, 6.55f, .03f, 6.55f);
            Ring(root, 3.42f, 0xffdc65, .16f);
            for (int i = 0; i < 8; i++)
            {
                var petal = Node("Lotus", root, Vector3.zero);
                petal.Rotate(0, i * 45, 0); Shape(petal, Sphere, 0xffdc85, 0, .045f, 1.35f, .81f, .028f, 2.65f);
            }
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.4f;
                Shape(root, Sphere, 0x588e77, Mathf.Cos(a) * 39, -3, Mathf.Sin(a) * 39, 18, Random.Range(19, 44), 18);
            }
            Pavilion(root, new Vector3(0, -1, 27), 1.75f, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                Pavilion(root, new Vector3(11 * side, 0, 18), 1.1f, 2);
                Pavilion(root, new Vector3(18 * side, -1, 1), 1.4f, 2);
                Pavilion(root, new Vector3(10 * side, -1, -18), 1.2f, 2);
                for (int i = 0; i < 6; i++)
                {
                    Shape(root, Sphere, 0x527c65, side * (14 + i * 1.8f), 1, 24, 7, Random.Range(10, 21), 8);
                    Shape(root, Cylinder, i % 2 == 0 ? 0x7ee6e8 : 0x4fc9db, side * (15 + i * .6f), 3.2f, 19.8f, .87f, 9, 1);
                    Shape(root, Sphere, 0xe2ffff, side * (15 + i * .65f), -.5f, 19, 2, 1.8f, 2);
                }
                for (int i = 0; i < 18; i++)
                {
                    float z = 14 + i * .63f;
                    Shape(root, Cube, 0xba6240, side * 2.45f, .48f, z, .16f, 1.2f, .18f);
                    if (side == 1) Shape(root, Cube, 0xce8350, 0, 0, z, 5, .16f, .61f);
                }
                Shape(root, Cube, 0xffaa40, side * 2.45f, 1.12f, 19, .24f, .23f, 11.5f);
                for (int i = 0; i < 4; i++)
                {
                    float z = -10 + i * 7;
                    Shape(root, Cylinder, 0x7d3826, side * 12, 1.6f, z, .21f, 3.5f, .21f);
                    Shape(root, Sphere, 0xff7439, side * 12, 3.5f, z, .77f, 1, .77f);
                    Shape(root, Cylinder, 0xffc645, side * 12, 4, z, .6f, .15f, .6f);
                }
            }
            for (int i = 0; i < 45; i++)
            {
                float a = i * 2.4f, r = Random.Range(19, 31);
                if (Mathf.Abs(Mathf.Sin(a) * r) < 7 || r < 21 && Mathf.Cos(a) < 0) continue;
                var t = Node("Canopy", root, new Vector3(Mathf.Sin(a) * r, -1, Mathf.Cos(a) * r));
                float h = Random.Range(5, 12);
                Shape(t, Cylinder, 0x794833, 0, h / 2, 0, 1.1f, h, 1.1f, Random.Range(-12, 12));
                for (int j = 0; j < 5; j++)
                    Shape(t, Sphere, j < 2 ? 0x187666 : j < 4 ? 0x50a047 : 0xa3c53d, Random.Range(-2f, 2), h + j * .6f, Random.Range(-2f, 2), 5, 3, 5);
            }
            for (int i = 0; i < 130; i++)
            {
                float x = Random.Range(4f, 12.9f) * (i % 2 == 0 ? 1 : -1), z = Random.Range(-12f, 14);
                if (Mathf.Abs(z) < 3.4f || x * x + z * z < 81) continue;
                float h = Random.Range(.32f, 1);
                for (int j = -1; j <= 1; j++)
                    Shape(root, Sphere, j == 0 ? 0xb8d53f : 0x39944c, x + j * .2f, h * .22f, z, .28f, h, .32f, -j * 38);
                Shape(root, Sphere, i % 3 == 0 ? 0xff6654 : 0xffcf38, x, h * .65f, z, .27f, .22f, .27f);
            }
            // Arch at the bridge entrance. Leave the central sightline open.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 3.6f;
                Shape(root, Cylinder, 0x9a3622, x, 3.3f, 14, .52f, 6.6f, .52f);
                Shape(root, Cylinder, 0xffbd44, x, .6f, 14, .78f, 1.2f, .78f);
                Shape(root, Cylinder, 0xf7b54b, x, 5.5f, 14, .74f, .45f, .74f);
                Shape(root, Cube, 0x045862, x, 6.82f, 14, 3, .52f, 1.8f, side * 14);
                Shape(root, Cube, 0xffb22e, x, 6.52f, 14, 3, .12f, 1.9f, side * 14);
                Shape(root, Cube, 0xcb3824, x * 1.26f, 4.31f, 14, 1.16f, 3, .12f);
                Shape(root, Cube, 0xffbf36, x * 1.26f, 4.25f, 13.9f, .61f, .61f, .08f, 45);
                for (int i = 1; i <= 4; i++)
                {
                    float y = 4.55f + i * i * .052f;
                    Shape(root, Cylinder, 0x7b3931, i * .8f * side, y, 14, .039f, 1, .039f, 90 + side * i * 7);
                    Shape(root, Sphere, 0xff7a29, i * .8f * side, y - .35f, 14, .42f, .57f, .42f);
                    Shape(root, Cylinder, 0xffcc42, i * .8f * side, y - .68f, 14, .16f, .19f, .16f);
                }
            }
            Shape(root, Cube, 0x923722, 0, 5.98f, 14, 10, .46f, .58f);
            Shape(root, Cube, 0x125964, 0, 6.59f, 14, 5, .50f, 1.8f);
            Shape(root, Cube, 0xffbb36, 0, 6.3f, 14, 5, .15f, 1.9f);
            Shape(root, Cylinder, 0xffbd44, 0, 5.83f, 13.52f, 1.53f, .32f, 1.53f).localRotation = Quaternion.Euler(90, 0, 0);
            Shape(root, Cube, 0x953d2f, 0, 5.84f, 13.3f, .73f, .73f, .13f, 45);
            Random.state = old;
            return camera;
        }
    }
}
