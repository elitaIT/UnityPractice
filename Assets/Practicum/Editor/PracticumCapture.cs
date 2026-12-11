using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PracticumCapture
{
    const string Key = "Practicum.Capture";
    const int Fps = 24, Width = 1280, Height = 720, Cut = 288, End = 528;
    static MediaEncoder encoder;
    static RenderTexture render;
    static Texture2D tex;
    static TextMesh headline, details;
    static int frame, lastUnityFrame = -1;
    static FieldInfo mass = typeof(CannonController).GetField("nextMass",BindingFlags.Instance|BindingFlags.NonPublic);
    static FieldInfo radius = typeof(CannonController).GetField("nextRadius",BindingFlags.Instance|BindingFlags.NonPublic);

    static PracticumCapture() => EditorApplication.update += Tick;
    public static void Record()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/01-CannonTargets.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    static TextMesh Caption(Camera cam,string name,Vector3 pos, float size, Color color)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(cam.transform,false);
        obj.transform.localPosition=pos;
        var t=obj.AddComponent<TextMesh>();
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;
        t.characterSize=size;
        t.fontSize=72;
        t.anchor=TextAnchor.UpperLeft;
        t.color=color;
        return t;
    }

    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || Time.frameCount==lastUnityFrame) return;
        try {
            if (encoder==null) {
                Time.captureFramerate=Fps;
                var output=Path.GetFullPath("Deliverables");
                Directory.CreateDirectory(output);
                var path=Path.Combine(output,"Unity_Practice_Demo.mp4");
                if(File.Exists(path)) throw new IOException("Demo output already exists");
                var attr=new VideoTrackAttributes { frameRate=new MediaRational(Fps),width=Width,height=Height,includeAlpha=false };
                encoder=new MediaEncoder(path,attr);
                render=new RenderTexture(Width,Height,24);
                tex=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
            }
            var cam=Camera.main;
            var cannon=UnityEngine.Object.FindFirstObjectByType<CannonController>();
            if(cam==null || cannon==null) return;
            bool first=SceneManager.GetActiveScene().name=="01-CannonTargets";
            if(frame==Cut && first) {
                SceneManager.LoadScene(1);
                lastUnityFrame=Time.frameCount;
                return;
            }
            if(headline==null) {
                headline=Caption(cam,"Demo title",new Vector3(-2.00f,1.15f,3),.016f,new Color(.48f,1,.81f));
                details=Caption(cam,"Demo controls",new Vector3(-2.00f,1.00f,3),.0115f,Color.white);
            }
            float t=frame/(float)Fps;
            if(first) {
                var p=cannon.transform.position;
                if(frame<208) p.x=Mathf.Sin(t*1.22f)*2.9f;
                cannon.transform.position=p;
                cannon.transform.rotation=Quaternion.Euler(0,Mathf.Sin(t*.9f)*24f,0);
                if(frame==56||frame==92||frame==127||frame==161||frame==195||frame==222||frame==248) cannon.Fire();
            } else {
                int step=frame-Cut;
                if(step==25||step==89||step==146) cannon.Fire();
                if(step==47) { mass.SetValue(cannon,0.64f); radius.SetValue(cannon,.46f); }
                if(step==110) { mass.SetValue(cannon,1.85f); radius.SetValue(cannon,.22f); }
            }
            headline.text=first ? "01 / CANNON & MOVING TARGETS" : "02 / TRAJECTORY AND DRAG";
            var targets=UnityEngine.Object.FindFirstObjectByType<TargetSpawner>();
            details.text=$"NEXT SPHERE   MASS {(float)mass.GetValue(cannon):F2}   RADIUS {(float)radius.GetValue(cannon):F2}"+
                (targets ? $"   HITS {targets.Score}" : "   ADJUSTABLE PARAMETERS");
            cam.targetTexture=render;
            cam.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=render;
            tex.ReadPixels(new Rect(0,0,Width,Height),0,0);
            tex.Apply(false);
            RenderTexture.active=previous;
            cam.targetTexture=null;
            if(!encoder.AddFrame(tex)) throw new Exception("Video frame rejected");
            if (frame==104 || frame==394) File.WriteAllBytes(Path.Combine("Deliverables","Reviewed-"+frame+".png"),tex.EncodeToPNG());
            lastUnityFrame=Time.frameCount;
            if(++frame==End) Finish(0,"PRACTICUM DEMO COMPLETE");
        } catch(Exception e) { Finish(1,"PRACTICUM DEMO FAILED: "+e); }
    }

    static void Finish(int code,string message)
    {
        SessionState.SetBool(Key,false);
        encoder?.Dispose();
        Time.captureFramerate=0;
        if (render) render.Release();
        if(code==0) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(code);
    }
}


