using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public sealed class TrajectoryRenderer : MonoBehaviour
{
    readonly Vector3[] positions = new Vector3[240];
    public void Draw(Vector3 p, Vector3 v, float mass, float radius)
    {
        var line = GetComponent<LineRenderer>();
        int count = 1;
        positions[0] = p;
        Physics.SyncTransforms();
        for (int i = 1; i < positions.Length; ++i)
        {
            v = QuadraticDrag.Step(v, mass, radius, Time.fixedDeltaTime);
            Vector3 next = p + v * Time.fixedDeltaTime;
            bool impact = QuadraticDrag.Trace(p, next, radius, out var hit);
            positions[count++] = impact ? p + v.normalized * hit.distance : next;
            p = next;
            if (impact) break;
        }
        line.positionCount = count;
        for (int i = 0; i < count; ++i) line.SetPosition(i, positions[i]);
    }
}

