using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PracticumBuilder
{
    static Material Surface(string name, Color color)
    {
        var path = "Assets/Practicum/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Standard"));
            m.color = color;
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static GameObject Form(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material color)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = color;
        return obj;
    }

    static void Scene(bool arcade, QuadraticDrag sphere, string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var floor = Surface("Floor", new Color(.11f,.18f,.22f));
        var mint = Surface("Mint", new Color(.12f,.86f,.74f));
        var navy = Surface("Navy", new Color(.10f,.29f,.42f));
        var orange = Surface("Amber", new Color(.98f,.45f,.15f));
        var stripe = Surface("Grid", new Color(.15f,.24f,.29f));
        Form(PrimitiveType.Plane, "Playfield", Vector3.zero, new Vector3(3,1,3), floor);
        for(int i=-12;i<=12;i+=2)
        {
            var mark = Form(PrimitiveType.Cube, "Grid line", new Vector3(i,.005f,1),new Vector3(.035f,.01f,24),stripe);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark = Form(PrimitiveType.Cube, "Grid line", new Vector3(0,.005f,i+1),new Vector3(24,.01f,.035f),stripe);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
        }
        var root = new GameObject("CannonRoot");
        root.transform.position = new Vector3(0,0,-5);
        var basePart = Form(PrimitiveType.Cylinder,"Base",root.transform.position + new Vector3(0,.42f,0),new Vector3(1.25f,.42f,1.25f),navy);
        basePart.transform.SetParent(root.transform);
        Object.DestroyImmediate(basePart.GetComponent<Collider>());
        var pivot = new GameObject("Pitch");
        pivot.transform.SetParent(root.transform,false);
        pivot.transform.localPosition = new Vector3(0,1.00f,0);
        pivot.transform.localRotation = Quaternion.Euler(-23,0,0);
        var tube = Form(PrimitiveType.Cylinder,"Arcade launcher",Vector3.zero,new Vector3(.58f,.73f,.58f),mint);
        tube.transform.SetParent(pivot.transform,false);
        tube.transform.localPosition = new Vector3(0,0,.62f);
        tube.transform.localRotation = Quaternion.Euler(90,0,0);
        Object.DestroyImmediate(tube.GetComponent<Collider>());
        var muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(root.transform,false);
        muzzle.transform.localPosition = pivot.transform.localPosition + pivot.transform.localRotation * new Vector3(0,0,1.62f);
        muzzle.transform.localRotation = pivot.transform.localRotation;
        var guide = new GameObject("Trajectory Guide").AddComponent<LineRenderer>();
        guide.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        guide.startColor = new Color(.27f,1f,.73f,1f);
        guide.endColor = new Color(.27f,1f,.73f,.30f);
        guide.startWidth = .085f;
        guide.endWidth = .045f;
        guide.shadowCastingMode = ShadowCastingMode.Off;
        guide.receiveShadows = false;
        guide.positionCount = 0;
        // Persist a reusable material so the line survives a project reload.
        var guideAsset = "Assets/Practicum/Guide.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(guideAsset);
        if (!existing) AssetDatabase.CreateAsset(guide.sharedMaterial, guideAsset);
        else guide.sharedMaterial = existing;
        var trajectory = guide.gameObject.AddComponent<TrajectoryRenderer>();
        TargetSpawner spawner = null;
        if (arcade)
        {
            spawner = new GameObject("TargetSpawner").AddComponent<TargetSpawner>();
            spawner.SetMaterial(orange);
        }
        root.AddComponent<CannonController>().Setup(muzzle.transform,sphere,trajectory,spawner);
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.backgroundColor = new Color(.06f,.09f,.13f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(8,13,-23);
        camera.transform.LookAt(new Vector3(0,1,1));
        camera.fieldOfView = 45;
        camera.gameObject.AddComponent<AudioListener>();
        var sun = new GameObject("Key light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.45f;
        sun.transform.rotation = Quaternion.Euler(46,-31,0);
        RenderSettings.ambientLight = new Color(.55f,.62f,.71f);
        EditorSceneManager.SaveScene(scene,path);
    }

    [MenuItem("Practicum/Build physics scenes")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Practicum")) AssetDatabase.CreateFolder("Assets","Practicum");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets","Scenes");
        var sphere = Form(PrimitiveType.Sphere,"Projectile",Vector3.zero,Vector3.one,Surface("Mint",new Color(.12f,.86f,.74f)));
        sphere.layer = 2;
        sphere.AddComponent<QuadraticDrag>();
        var asset = PrefabUtility.SaveAsPrefabAsset(sphere,"Assets/Practicum/Projectile.prefab");
        Object.DestroyImmediate(sphere);
        const string a = "Assets/Scenes/01-CannonTargets.unity";
        const string b = "Assets/Scenes/02-Ballistics.unity";
        Scene(false,asset.GetComponent<QuadraticDrag>(),b);
        Scene(true,asset.GetComponent<QuadraticDrag>(),a);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(a,true), new EditorBuildSettingsScene(b,true) };
        AssetDatabase.SaveAssets();
        Debug.Log("PRACTICUM: generated both physics scenes");
    }
}

