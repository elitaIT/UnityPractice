using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ArcadeVisualBuilder
{
    const string Folder="Assets/Practicum/CannonArt";

    static Material Mat(string name, Color c,float metal,float smooth)
    {
        var m=new Material(Shader.Find("Standard"));
        m.color=c;
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Glossiness",smooth);
        AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");
        return m;
    }

    static GameObject Shape(Transform p, string name, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, Vector3? euler=null)
    {
        var o=GameObject.CreatePrimitive(type);
        o.name=name;
        o.transform.SetParent(p,false);
        o.transform.localPosition=pos;
        o.transform.localScale=size;
        if(euler.HasValue) o.transform.localRotation=Quaternion.Euler(euler.Value);
        o.GetComponent<Renderer>().sharedMaterial=mat;
        Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }

    static Transform Child(Transform parent,string name,Vector3 position)
    {
        var obj=new GameObject(name).transform;
        obj.SetParent(parent,false); obj.localPosition=position;
        return obj;
    }

    static Mesh TurnedMesh(string name,params Vector2[] rings)
    {
        const int n=16;
        var vertices=new Vector3[rings.Length*n];
        for(int j=0;j<rings.Length;++j)
        for(int i=0;i<n;++i)
        {
            float a=2*Mathf.PI*i/n;
            vertices[j*n+i]=new Vector3(Mathf.Cos(a)*rings[j].y,Mathf.Sin(a)*rings[j].y,rings[j].x);
        }
        var indices=new int[(rings.Length-1)*n*6];
        int k=0;
        for(int j=0;j<rings.Length-1;++j)
        for(int i=0;i<n;++i)
        {
            int a=j*n+i, b=j*n+(i+1)%n, c=a+n, d=b+n;
            indices[k++]=a; indices[k++]=b; indices[k++]=c;
            indices[k++]=b; indices[k++]=d; indices[k++]=c;
        }
        var mesh=new Mesh{name=name,vertices=vertices,triangles=indices};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");
        return mesh;
    }

    static void MeshPart(Transform p,string name,Mesh mesh, Material material,Vector3 position)
    {
        var o=Child(p,name,position).gameObject;
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        o.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    static ParticleSystem Effect(Transform p,string name, Material mat,Color first,Color last,int count,float life,float speed,float size,float angle,bool autoStop)
    {
        var system=Child(p,name,Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        var main=system.main;
        main.loop=false; main.playOnAwake=false; main.duration=.13f;
        main.maxParticles=48;
        main.startLifetime=new ParticleSystem.MinMaxCurve(life*.60f,life);
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.45f,speed);
        main.startSize=new ParticleSystem.MinMaxCurve(size*.60f,size);
        main.startColor=new ParticleSystem.MinMaxGradient(first,last);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=system.emission;
        emission.rateOverTime=0;
        emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
        var shape=system.shape;
        shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=angle; shape.radius=.055f;
        var color=system.colorOverLifetime;
        color.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.60f,.38f),new GradientAlphaKey(0,1)});
        color.color=grad;
        var grow=system.sizeOverLifetime;
        grow.enabled=true;
        grow.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,autoStop ? .08f : 2.3f));
        system.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        return system;
    }

    static Material ParticleMaterial()
    {
        var tex=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Soft particle",wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<32;y++)
        for(int x=0;x<32;x++)
        {
            var v=(new Vector2(x,y)-new Vector2(15.5f,15.5f))/15.5f;
            float a=Mathf.Pow(Mathf.Clamp01(1-v.sqrMagnitude),2f);
            tex.SetPixel(x,y,new Color(1,1,1,a));
        }
        tex.Apply();
        AssetDatabase.CreateAsset(tex,Folder+"/SoftParticle.asset");
        var mat=new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture=tex;
        AssetDatabase.CreateAsset(mat,Folder+"/SmokeFlash.mat");
        return mat;
    }

    public static void Apply()
    {
        if (AssetDatabase.IsValidFolder(Folder)) throw new InvalidOperationException("Art folder already present");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/01-CannonTargets.unity");
        var launcher=Object.FindFirstObjectByType<CannonController>();
        if(!launcher) throw new InvalidOperationException("Missing controller");
        var root=launcher.transform;
        var muzzle=root.Find("Muzzle");
        var pitch=root.Find("Pitch");
        if(!muzzle || !pitch) throw new InvalidOperationException("Missing scene anchors");
        AssetDatabase.CreateFolder("Assets/Practicum","CannonArt");
        var iron=Mat("BluedIron",new Color(.19f,.24f,.28f),.68f,.36f);
        var brass=Mat("AntiqueBrass",new Color(.67f,.46f,.19f),.52f,.42f);
        var wood=Mat("WarmOak",new Color(.33f,.15f,.08f),.05f,.24f);
        var dark=Mat("Charcoal",new Color(.07f,.085f,.10f),.45f,.34f);
        var shot=Mat("IronShot",new Color(.23f,.25f,.30f),.47f,.31f);
        var visual=Child(root,"Cannon - stylized oak and iron",Vector3.zero);
        var barrel=Child(pitch,"Iron barrel visual",Vector3.zero);
        root.Find("Base").gameObject.SetActive(false);
        pitch.Find("Arcade launcher").gameObject.SetActive(false);
        Vector2 R(float z,float r)=>new Vector2(z,r);
        var body=TurnedMesh("CannonBarrel",R(-.66f,0),R(-.66f,.11f),R(-.56f,.16f),R(-.48f,.25f),R(-.26f,.34f),R(.25f,.29f),R(1.05f,.22f),R(1.29f,.30f),R(1.43f,.30f),R(1.43f,.185f),R(1.12f,.185f),R(1.10f,0));
        MeshPart(barrel,"Cast barrel",body,iron,Vector3.zero);
        var ring=TurnedMesh("TrimRing",R(-.06f,.261f),R(-.04f,.31f),R(.04f,.31f),R(.06f,.261f));
        MeshPart(barrel,"Muzzle trim",ring,brass,new Vector3(0,0,1.34f));
        MeshPart(barrel,"Breech trim",ring,brass,new Vector3(0,0,-.12f));
        Shape(visual,"Carriage platform",PrimitiveType.Cube,new Vector3(0,.35f,-.2f),new Vector3(.94f,.22f,1.50f),wood);
        var wheelAngle=new Vector3(0,0,90);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*.57f;
            Shape(visual,"Oak carriage cheek",PrimitiveType.Cube,new Vector3(side*.40f,.60f,-.22f),new Vector3(.20f,.30f,1.36f),wood,new Vector3(-12,0,0));
            Shape(visual,"Iron rim",PrimitiveType.Cylinder,new Vector3(x,.41f,.12f), new Vector3(.78f,.074f,.78f),dark,wheelAngle);
            Shape(visual,"Oak wheel",PrimitiveType.Cylinder,new Vector3(x+side*.043f,.41f,.12f), new Vector3(.66f,.048f,.66f),wood,wheelAngle);
            Shape(visual,"Brass hub",PrimitiveType.Cylinder,new Vector3(x+side*.115f,.41f,.12f), new Vector3(.23f,.06f,.23f),brass,wheelAngle);
            for(int i=0;i<6;i++) {
              float angle=60*i, a=angle*Mathf.Deg2Rad;
              Shape(visual,"Wheel spoke",PrimitiveType.Cube,new Vector3(x+side*.097f,.41f+Mathf.Cos(a)*.177f,.12f+Mathf.Sin(a)*.177f),new Vector3(.023f,.27f,.054f),brass,new Vector3(angle,0,0));
            }
        }
        var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name="Iron Cannonball"; sphere.layer=2;
        sphere.GetComponent<Renderer>().sharedMaterial=shot;
        var physics=sphere.AddComponent<QuadraticDrag>();
        physics.SetPhysicalParams(1.2f,.28f);
        var prefab=PrefabUtility.SaveAsPrefabAsset(sphere,Folder+"/IronCannonball.prefab");
        Object.DestroyImmediate(sphere);
        var serialized=new SerializedObject(launcher);
        serialized.FindProperty("projectile").objectReferenceValue=prefab.GetComponent<QuadraticDrag>();
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var pm=ParticleMaterial();
        var flash=Effect(muzzle,"Muzzle flash",pm,new Color(1,.65f,.14f,1),new Color(1,.95f,.50f,1),8,.12f,2.4f,.70f,27,true);
        Effect(flash.transform,"Smoke burst",pm,new Color(.62f,.60f,.56f,.58f),new Color(.34f,.39f,.46f,.40f),14,.88f,1.8f,.55f,28,false);
        Effect(flash.transform,"Cinder sparks",pm,new Color(1,.72f,.22f,1),new Color(1,.35f,.04f,1),17,.37f,4.0f,.09f,24,true);
        var glow=Child(muzzle,"Fire glow",Vector3.zero).gameObject.AddComponent<Light>();
        glow.type=LightType.Point; glow.color=new Color(1,.59f,.18f); glow.range=4; glow.intensity=0;
        launcher.gameObject.AddComponent<ArcadeShotFx>().Wire(muzzle,flash,glow,barrel);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PRACTICUM CANNON ART APPLIED");
    }
}

