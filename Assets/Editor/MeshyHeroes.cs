using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeshyHeroes
{
    const string Art="Assets/MNKISWAN/Heroes/";
    [MenuItem("MNKISWAN/Rebuild Meshy heroes")]
    public static void Rebuild()
    {
        foreach(string role in new[]{"MNKI","SWAN"}) Build(role);
        AssetDatabase.SaveAssets();
        Verify();
    }
    // Update the weights without replacing materials, animation assets or prefab overrides.
    public static void RepairWeights(string role)
    {
        using var r = new BinaryReader(File.OpenRead("Logs/"+role+".rig"));
        int bones = r.ReadInt32(), extra = r.ReadInt32();
        for (int i = 0; i < bones + extra; i++)
        {
            int length = r.ReadInt32();
            r.ReadBytes(length + 16 + (i < bones ? 16 : 0));
        }
        int count = r.ReadInt32();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art+role+"Mesh.asset");
        if (mesh.vertexCount != count) throw new System.Exception(role+" vertex count mismatch");
        var vertices = mesh.vertices;
        for (int i=0; i<count; i++)
            if ((vertices[i]-new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle())).sqrMagnitude > 1e-9f)
                throw new System.Exception(role+" vertex order mismatch");
        r.ReadBytes(count*20);
        var weights = new BoneWeight[count];
        for (int i=0; i<count; i++)
            weights[i] = new BoneWeight { boneIndex0=r.ReadInt32(), boneIndex1=r.ReadInt32(), boneIndex2=r.ReadInt32(), boneIndex3=r.ReadInt32() };
        for (int i=0; i<count; i++)
        {
            weights[i].weight0=r.ReadSingle(); weights[i].weight1=r.ReadSingle();
            weights[i].weight2=r.ReadSingle(); weights[i].weight3=r.ReadSingle();
        }
        mesh.boneWeights = weights;
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        Debug.Log(role+" repaired " + count);
    }
    public static void Verify(){
        foreach(string role in new[]{"MNKI","SWAN"}){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MNKISWAN/Resources/"+role+".prefab");
            var instance=Object.Instantiate(prefab);
            var skin=instance.GetComponent<SkinnedMeshRenderer>();
            var library=instance.GetComponent<Kingdom.HeroClips>();
            var clip=library.GetClip("Running");
            var foot=skin.bones.First(b=>b.name=="LeftFoot");
            clip.SampleAnimation(instance,.05f);
            var pos=foot.position;
            clip.SampleAnimation(instance,.3f);
            float step=Vector3.Distance(pos,foot.position);
            if(step<.02f || library.clips.Any(c=>!c))throw new System.Exception("Invalid animation "+role);
            var mesh=new Mesh();
            skin.BakeMesh(mesh);
            Debug.Log($"CHECK {role} stride={step} bounds={mesh.bounds} clips={library.clips.Length}");
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(instance);
        }
    }
    public static void Package(){
        Rebuild();
        BattleAssets.Build();
    }
    static T Save<T>(T value,string path) where T:Object
    {
        T old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!old){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,old);EditorUtility.SetDirty(old);
        Object.DestroyImmediate(value);
        return old;
    }
    static void Build(string role){
        var path=Art+role;
        var tex=(TextureImporter)AssetImporter.GetAtPath(path+"Normal.png");
        tex.textureType=TextureImporterType.NormalMap;
        tex.sRGBTexture=false;
        tex.SaveAndReimport();
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=role};
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Color.png"));
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Normal.png"));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_BumpScale",.55f);mat.SetFloat("_Smoothness",.18f);
        mat.SetFloat("_Cull",0);
        mat=Save(mat,path+".mat");
        using var r=new BinaryReader(File.OpenRead("Logs/"+role+".rig"));
        string Name()=>Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
        Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        int count=r.ReadInt32(),extra=r.ReadInt32();
        var root=new GameObject(role);
        try{
            Transform[] bones=new Transform[count+extra];
            string[] paths=new string[bones.Length];
            for(int i=0;i<bones.Length;i++){
                var t=bones[i]=new GameObject(Name()).transform;
                int parent=r.ReadInt32();
                t.SetParent(parent<0?root.transform:bones[parent],false);
                paths[i]=AnimationUtility.CalculateTransformPath(t,root.transform);
                if(i<count){
                    t.localPosition=V();
                    t.localRotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()).normalized;
                }else{
                    t.position=V();t.rotation=Quaternion.identity;
                }
            }
            int n=r.ReadInt32();
            var mesh=new Mesh{name=role};
            mesh.vertices=Enumerable.Range(0,n).Select(i=>V()).ToArray();
            mesh.normals=Enumerable.Range(0,n).Select(i=>V()).ToArray();
            mesh.uv=Enumerable.Range(0,n).Select(i=>new Vector2(r.ReadSingle(),r.ReadSingle())).ToArray();
            var bw=new BoneWeight[n];
            for(int i=0;i<n;i++)bw[i]=new BoneWeight{boneIndex0=r.ReadInt32(),boneIndex1=r.ReadInt32(),boneIndex2=r.ReadInt32(),boneIndex3=r.ReadInt32()};
            for(int i=0;i<n;i++){
                bw[i].weight0=r.ReadSingle();bw[i].weight1=r.ReadSingle();bw[i].weight2=r.ReadSingle();bw[i].weight3=r.ReadSingle();
            }
            mesh.triangles=Enumerable.Range(0,r.ReadInt32()).Select(i=>r.ReadInt32()).ToArray();
            mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix).ToArray();
            mesh.boneWeights=bw;
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            var skin=root.AddComponent<SkinnedMeshRenderer>();
            skin.bones=bones;skin.rootBone=bones[0];skin.quality=SkinQuality.Bone4;
            skin.sharedMesh=Save(mesh,path+"Mesh.asset");skin.sharedMaterial=mat;
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*4);
            var library=root.AddComponent<Kingdom.HeroClips>();
            int clips=r.ReadInt32();library.clips=new AnimationClip[clips];
            for(int k=0;k<clips;k++){
                string title=Name();
                var clip=new AnimationClip{name=title,frameRate=30,legacy=true,wrapMode=WrapMode.Loop};
                int channels=r.ReadInt32();
                for(int c=0;c<channels;c++){
                    int bone=r.ReadInt32(),width=r.ReadInt32(),frames=r.ReadInt32();
                    float[] time=Enumerable.Range(0,frames).Select(i=>r.ReadSingle()).ToArray();
                    var keys=new Keyframe[width][];
                    for(int j=0;j<width;j++)keys[j]=new Keyframe[frames];
                    for(int i=0;i<frames;i++)for(int j=0;j<width;j++)keys[j][i]=new Keyframe(time[i],r.ReadSingle());
                    for(int j=0;j<width;j++)clip.SetCurve(paths[bone],typeof(Transform),(width==4?"localRotation.":"localPosition.")+"xyzw"[j],new AnimationCurve(keys[j]));
                }
                clip.EnsureQuaternionContinuity();
                clip=Save(clip,path+"_"+title+".anim");
                library.clips[k]=clip;
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(role);
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/MNKISWAN/Resources/"+role+".prefab");
            Debug.Log($"HERO {role} vertices={n} bones={bones.Length} clips={clips}");
        }finally{Object.DestroyImmediate(root);}
    }
}
