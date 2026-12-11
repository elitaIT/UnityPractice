using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class PracticumPhysicsSetup
{
    const string Target="Assets/Practicum/FlyingTarget.prefab";

    static void PrefabBody(string path)
    {
        var root=PrefabUtility.LoadPrefabContents(path);
        try {
            var body=root.GetComponent<Rigidbody>();
            if(!body) body=root.AddComponent<Rigidbody>();
            body.mass=1.2f;
            body.useGravity=true;
            body.isKinematic=false;
            body.linearDamping=0;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            PrefabUtility.SaveAsPrefabAsset(root,path);
        } finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void Apply()
    {
        PrefabBody("Assets/Practicum/Projectile.prefab");
        PrefabBody("Assets/Practicum/CannonArt/IronCannonball.prefab");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/01-CannonTargets.unity");
        var target=AssetDatabase.LoadAssetAtPath<GameObject>(Target);
        if(!target) {
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name="Flying target";
            sphere.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Practicum/Amber.mat");
            sphere.AddComponent<Rigidbody>().useGravity=false;
            sphere.AddComponent<FlyingTarget>();
            target=PrefabUtility.SaveAsPrefabAsset(sphere,Target);
            Object.DestroyImmediate(sphere);
        }
        var spawner=new SerializedObject(Object.FindFirstObjectByType<TargetSpawner>());
        spawner.FindProperty("targetPrefab").objectReferenceValue=target.GetComponent<FlyingTarget>();
        spawner.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("PRACTICUM PREFABS READY");
    }
}

