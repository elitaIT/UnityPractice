using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class DroneScenesBuilder
{
    private const string MaterialsRoot = "Assets/Drone/Materials";
    private const string Manual = "Assets/Scenes/DroneManual.unity";
    private const string Auto = "Assets/Scenes/DroneAutoLevel.unity";
    private const string Course = "Assets/Scenes/DroneGateCourse.unity";
    private static Material ground, grid, deck, accent, nose, rotor, frame, line;

    [MenuItem("Tools/Practicum/Build drone scenes")]
    public static void Build()
    {
        if (EditorSceneManager.GetSceneManagerSetup().Any(s => s.isLoaded && SceneManager.GetSceneByPath(s.path).isDirty))
            throw new InvalidOperationException("Save any currently edited scene before regenerating drone scenes.");

        MakeMaterials();
        Scene manual = BuildEnvironment(false);
        CreateDrone(false, false);
        Save(manual, Manual);

        Scene auto = EditorSceneManager.OpenScene(Manual);
        var duplicateDrone = GameObject.Find("Drone");
        duplicateDrone.AddComponent<DroneAutoLevel>();
        SetText(duplicateDrone.GetComponent<DroneDemoHud>(), "sceneTitle", "05 / DRONE AUTO-LEVEL");
        Save(auto, Auto);

        Scene courseScene = BuildEnvironment(true);
        var courseDrone = CreateDrone(true, true);
        GateCourse gateCourse = BuildCourse(courseDrone.GetComponent<Rigidbody>());
        SetObject(courseDrone.GetComponent<DroneDemoHud>(), "course", gateCourse);
        Save(courseScene, Course);

        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var path in new[] { Manual, Auto, Course })
            if (!scenes.Any(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("DRONE_BUILD_OK: DroneManual, DroneAutoLevel, DroneGateCourse");
    }

    private static void Save(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException("Could not save " + path);
    }

    private static Material Mat(string name, string hex, float gloss = 0.1f)
    {
        string path = MaterialsRoot + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        m.color = c;
        m.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void MakeMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MaterialsRoot)) AssetDatabase.CreateFolder("Assets/Drone", "Materials");
        ground = Mat("Runway", "3B5260");
        grid = Mat("Runway markings", "54717E");
        deck = Mat("Drone body", "203342", .28f);
        accent = Mat("Teal anodized shell", "31C0BF", .36f);
        nose = Mat("Red nose", "EE5F59", .25f);
        rotor = Mat("Rotor graphite", "121C24", .23f);
        frame = Mat("Gate beams", "A8B4BA", .19f);
        line = Mat("Course stripe", "E4C380");
    }

    private static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 size,
        Material material, bool keepCollider = false)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size,
        Material material, bool collider = false) => Shape(name, PrimitiveType.Cube, parent, position, size, material, collider);

    private static Scene BuildEnvironment(bool course)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var surface = new GameObject("Airfield").transform;
        Cube("Ground", surface, new Vector3(0, -0.5f, 0), new Vector3(200, 1, 200), ground, true);
        for (int i = -10; i <= 10; ++i)
        {
            Cube("Grid X " + i, surface, new Vector3(i * 5, 0.002f, 30), new Vector3(.026f, .004f, 120), grid);
            Cube("Grid Z " + i, surface, new Vector3(0, 0.003f, i * 5 + 30), new Vector3(100, .004f, .026f), grid);
        }
        for (int i = 0; i < (course ? 30 : 8); ++i)
            Cube("Centreline " + i, surface, new Vector3(0, 0.011f, i * 3 - 3), new Vector3(.09f, .008f, 1.15f), line);
        foreach (float x in new[] { -3.4f, 3.4f })
            Cube("Runway edge", surface, new Vector3(x, .009f, course ? 34f : 5f),
                new Vector3(.06f, .008f, course ? 80f : 22f), line);
        Cube("Start line", surface, new Vector3(0, .012f, 0), new Vector3(6.6f, .008f, .12f), accent);

        var sun = new GameObject("Key light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48, -36, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.57f, .66f, .76f);
        return scene;
    }

    private static GameObject CreateDrone(bool stabilize, bool course)
    {
        var drone = new GameObject("Drone");
        var t = drone.transform;
        t.position = new Vector3(0, 2, 0);
        var box = drone.AddComponent<BoxCollider>();
        box.size = new Vector3(.6f, .15f, .6f);
        var body = drone.AddComponent<Rigidbody>();
        body.mass = 1;
        body.angularDamping = 1;
        body.useGravity = true;
        body.isKinematic = false;
        body.constraints = RigidbodyConstraints.None;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Cube("Body", t, Vector3.zero, new Vector3(.45f, .12f, .45f), deck);
        Cube("Shell", t, new Vector3(0, .073f, 0), new Vector3(.31f, .038f, .31f), accent);
        Cube("Nose +Z", t, new Vector3(0, 0, .3f), new Vector3(.1f, .1f, .2f), nose);
        var rotorMounts = new Vector3[] { new(-.3f,.08f,-.3f), new(.3f,.08f,-.3f), new(-.3f,.08f,.3f), new(.3f,.08f,.3f) };
        for (int i = 0; i < rotorMounts.Length; ++i)
        {
            Vector3 p = rotorMounts[i];
            var arm = Cube("Arm " + (i+1), t, new Vector3(p.x*.62f, .012f, p.z*.62f), new Vector3(.065f,.052f,.33f), accent);
            arm.transform.localRotation = Quaternion.LookRotation(new Vector3(p.x, 0, p.z));
            Shape("Rotor " + (i+1), PrimitiveType.Cylinder, t, p, new Vector3(.3f,.01f,.3f), rotor);
            Shape("Hub " + (i+1), PrimitiveType.Cylinder, t, p + Vector3.up*.016f,
                new Vector3(.092f,.014f,.092f), i >= 2 ? nose : accent);
        }

        drone.AddComponent<DroneLift>();
        drone.AddComponent<DroneManualAttitude>();
        if (stabilize) drone.AddComponent<DroneAutoLevel>();
        var hud = drone.AddComponent<DroneDemoHud>();
        SetText(hud, "sceneTitle", course ? "06 / DRONE GATE COURSE" : "04 / MANUAL DRONE");

        var cameraRoot = new GameObject("Observer Camera") { tag = "MainCamera" };
        var camera = cameraRoot.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.57f,.69f,.78f);
        camera.fieldOfView = course ? 56f : 48f;
        camera.farClipPlane = 250f;
        cameraRoot.AddComponent<AudioListener>();
        cameraRoot.transform.position = t.position + (course ? new Vector3(0, 2.8f, -7.5f) : new Vector3(4.5f,3.2f,-6.5f));
        cameraRoot.transform.LookAt(t.position + (course ? new Vector3(0,.3f,5f) : Vector3.zero));
        var follow = new SerializedObject(cameraRoot.AddComponent<DroneObservationCamera>());
        follow.FindProperty("subject").objectReferenceValue = t;
        follow.FindProperty("courseView").boolValue = course;
        follow.ApplyModifiedPropertiesWithoutUndo();
        return drone;
    }

    private static GateCourse BuildCourse(Rigidbody body)
    {
        GateCourse course = new GameObject("Gate Course").AddComponent<GateCourse>();
        var gates = new Gate[5];
        float[] heights = { 2.6f, 3.45f, 2.85f, 3.7f, 3.1f };
        for (int i = 0; i < gates.Length; ++i)
        {
            var root = new GameObject($"Frame {i+1:00}");
            root.transform.SetParent(course.transform, false);
            root.transform.localPosition = new Vector3(0, heights[i], 11f + i * 15f);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(5, 4, .5f);
            var bars = new List<Renderer>(4);
            foreach (float x in new[] { -2.625f, 2.625f })
                bars.Add(Cube(x < 0 ? "Left upright" : "Right upright", root.transform,
                    new Vector3(x, 0, 0), new Vector3(.25f, 4.5f, .25f), frame, true).GetComponent<Renderer>());
            foreach (float y in new[] { -2.125f, 2.125f })
                bars.Add(Cube(y < 0 ? "Lower beam" : "Upper beam", root.transform,
                    new Vector3(0, y, 0), new Vector3(5f, .25f, .25f), frame, true).GetComponent<Renderer>());
            gates[i] = root.AddComponent<Gate>();
            SetArray(gates[i], "frame", bars.ToArray());
        }
        SetObject(course, "vehicle", body);
        SetArray(course, "gates", gates);
        return course;
    }

    private static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var s = new SerializedObject(target);
        s.FindProperty(field).objectReferenceValue = value;
        s.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetText(UnityEngine.Object target, string field, string value)
    {
        var s = new SerializedObject(target);
        s.FindProperty(field).stringValue = value;
        s.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
    {
        var s = new SerializedObject(target);
        var list = s.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; ++i) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        s.ApplyModifiedPropertiesWithoutUndo();
    }
}
