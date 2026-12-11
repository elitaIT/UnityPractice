using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PracticumSmoke
{
    const string Key = "Practicum.Running";
    static double started;
    static bool fired;
    static bool checkedSecond;
    static PracticumSmoke() {
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }
    public static void Run() {
        EditorSceneManager.OpenScene("Assets/Scenes/01-CannonTargets.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void OnLog(string text,string stack,LogType kind) {
        if(SessionState.GetBool(Key,false) && !stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") && (kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert))
            SessionState.SetString(Key+".Error",text);
    }
    static void Require(bool value,string explanation) {
        if(!value) throw new Exception(explanation);
    }
    static void Tick() {
        if(!SessionState.GetBool(Key,false)) return;
        if(!EditorApplication.isPlaying) {
            if(checkedSecond) { Debug.Log("PRACTICUM SMOKE PASSED"); EditorApplication.Exit(0); }
            return;
        }
        if(started==0) started=EditorApplication.timeSinceStartup;
        try {
            var elapsed=EditorApplication.timeSinceStartup-started;
            string error=SessionState.GetString(Key+".Error","");
            Require(error.Length==0,error);
            if (elapsed<0.65) return;
            if(!fired) {
                var cannon=UnityEngine.Object.FindFirstObjectByType<CannonController>();
                Require(cannon!=null,"No controller");
                Require(UnityEngine.Object.FindFirstObjectByType<LineRenderer>().positionCount>4,"No trajectory");
                Require(UnityEngine.Object.FindObjectsByType<FlyingTarget>(FindObjectsSortMode.None).Length>=1,"No flying targets");
                cannon.Fire();
                Require(UnityEngine.Object.FindFirstObjectByType<QuadraticDrag>()!=null,"No live sphere");
                fired=true;
            }
            if(elapsed>2.3 && !checkedSecond) {
                UnityEngine.SceneManagement.SceneManager.LoadScene(1);
                checkedSecond=true;
            }
            if(elapsed>3.2) {
                Require(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="02-Ballistics","Lesson two did not load");
                Require(UnityEngine.Object.FindFirstObjectByType<LineRenderer>().positionCount>4,"Lesson two missing trajectory");
                Require(UnityEngine.Object.FindFirstObjectByType<TargetSpawner>()==null,"Unexpected target spawner");
                SessionState.SetBool(Key,false);
                Debug.Log("PRACTICUM SMOKE PASSED: trajectory, sphere spawn, flying targets, lesson 2");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e) {
            SessionState.SetBool(Key,false);
            Debug.LogError("PRACTICUM SMOKE FAILED: "+e.Message);
            EditorApplication.Exit(1);
        }
    }
}


