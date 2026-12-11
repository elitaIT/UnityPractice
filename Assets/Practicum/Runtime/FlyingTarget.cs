using UnityEngine;

public sealed class FlyingTarget : MonoBehaviour
{
    TargetSpawner owner;
    Vector3 movement;
    float endTime;
    bool finished;
    public float Mass { get; private set; }

    public void Setup(TargetSpawner source, Vector3 direction, float mass, float ttl)
    {
        owner = source;
        Mass = mass;
        movement = direction;
        endTime = Time.time + ttl;
    }

    void Update()
    {
        transform.position += movement * Time.deltaTime;
        if (Time.time >= endTime || Mathf.Abs(transform.position.x) > 12f) Destroy(gameObject);
    }

    public void Pop()
    {
        if (finished) return;
        finished = true;
        owner.RegisterHit();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}

