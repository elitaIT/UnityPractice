using System.Collections.Generic;
using UnityEngine;

public sealed class TargetSpawner : MonoBehaviour
{
    [SerializeField] Material targetMaterial;
    [SerializeField, Min(1)] int maximumTargets = 5;
    [SerializeField, Min(0.1f)] float spawnInterval = 0.9f;
    readonly List<FlyingTarget> active = new List<FlyingTarget>();
    float nextSpawn;
    public int Score { get; private set; }
    public void SetMaterial(Material value) => targetMaterial = value;
    public void RegisterHit() => Score++;

    void Update()
    {
        active.RemoveAll(t => t == null || !t.gameObject.activeSelf);
        if (Time.time < nextSpawn || active.Count >= maximumTargets) return;
        nextSpawn = Time.time + spawnInterval;
        float side = Random.value < 0.5f ? -1f : 1f;
        float mass = Random.Range(0.5f, 2f);
        float radius = Random.Range(0.35f, 0.68f);
        var target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        target.name = "Flying target";
        target.transform.position = new Vector3(side * 10.5f, Random.Range(1.3f, 4.2f), Random.Range(1f, 9f));
        target.transform.localScale = Vector3.one * (2f * radius);
        target.GetComponent<Renderer>().sharedMaterial = targetMaterial;
        var body = target.AddComponent<Rigidbody>();
        body.mass = mass;
        body.useGravity = false;
        body.isKinematic = true;
        var behavior = target.AddComponent<FlyingTarget>();
        behavior.Setup(this, Vector3.right * (-side * Random.Range(1.7f, 3.6f)), mass, 14f);
        active.Add(behavior);
    }
}

