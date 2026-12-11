using UnityEngine;

public sealed class QuadraticDrag : MonoBehaviour
{
    [SerializeField, Min(0.1f)] float mass = 1f;
    [SerializeField, Min(0.03f)] float radius = 0.25f;
    public float Mass => mass;
    public float Radius => radius;
    Vector3 velocity;
    bool flying;

    public void SetPhysicalParams(float newMass, float newRadius)
    {
        mass = Mathf.Max(0.1f, newMass);
        radius = Mathf.Max(0.03f, newRadius);
        transform.localScale = Vector3.one * (2f * radius);
    }

    // Stylized game-world coefficients; shared by preview and moving sphere.
    public static Vector3 Step(Vector3 v, float mass, float radius, float dt)
    {
        var drag = Mathf.Min(0.24f * radius * radius / mass * v.magnitude * dt, 0.8f);
        return v * (1f - drag) + Vector3.down * (9f * dt);
    }

    public static bool Trace(Vector3 from, Vector3 to, float radius, out RaycastHit hit)
    {
        var change = to - from;
        return Physics.SphereCast(from, radius, change.normalized, out hit, change.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
    }

    public void Launch(Vector3 v)
    {
        velocity = v;
        flying = true;
        Destroy(gameObject, 8f);
    }

    void FixedUpdate()
    {
        if (!flying) return;
        float dt = Time.fixedDeltaTime;
        velocity = Step(velocity, mass, radius, dt);
        Vector3 next = transform.position + velocity * dt;
        if (Trace(transform.position, next, radius, out var hit))
        {
            flying = false;
            var target = hit.collider.GetComponent<FlyingTarget>();
            if (target != null) target.Pop();
            Destroy(gameObject);
        }
        else transform.position = next;
    }
}

