using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class BallisticsArtSetup
{
    static Transform Get(Transform root,string name)
    {
        var t=root.Find(name);
        if(!t) throw new InvalidOperationException("Missing model node: "+name);
        return t;
    }

    static Transform Copy(Transform item,Transform parent)
    {
        var result=Object.Instantiate(item.gameObject,parent,false);
        result.name=item.name;
        if(result.scene!=parent.gameObject.scene)
            throw new InvalidOperationException("Unexpected scene ownership");
        return result.transform;
    }

    public static void Apply()
    {
        var dest=EditorSceneManager.OpenScene("Assets/Scenes/02-Ballistics.unity");
        var source=EditorSceneManager.OpenScene("Assets/Scenes/01-CannonTargets.unity",OpenSceneMode.Additive);
        var orig=source.GetRootGameObjects().Single(g=>g.name=="CannonRoot").transform;
        var target=dest.GetRootGameObjects().Single(g=>g.name=="CannonRoot").transform;
        if(target.GetComponent<ArcadeShotFx>()) throw new InvalidOperationException("Ballistics art already applied");
        var destPitch=Get(target,"Pitch");
        var destMuzzle=Get(target,"Muzzle");
        var srcMuzzle=Get(orig,"Muzzle");
        Copy(Get(orig,"Cannon - stylized oak and iron"),target);
        var barrel=Copy(Get(orig,"Pitch/Iron barrel visual"),destPitch);
        var particles=Copy(Get(srcMuzzle,"Muzzle flash"),destMuzzle).GetComponent<ParticleSystem>();
        var light=Copy(Get(srcMuzzle,"Fire glow"),destMuzzle).GetComponent<Light>();
        Get(target,"Base").gameObject.SetActive(false);
        Get(destPitch,"Arcade launcher").gameObject.SetActive(false);
        target.gameObject.AddComponent<ArcadeShotFx>().Wire(destMuzzle,particles,light,barrel);
        var controller=new SerializedObject(target.GetComponent<CannonController>());
        var artwork=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Practicum/CannonArt/IronCannonball.prefab");
        if(!artwork || !artwork.GetComponent<Rigidbody>()) throw new InvalidOperationException("Missing physical cannonball prefab");
        controller.FindProperty("projectile").objectReferenceValue=artwork.GetComponent<QuadraticDrag>();
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(dest);
        EditorSceneManager.CloseScene(source,true);
        Debug.Log("BALLISTICS SHARED ART READY");
    }
}

