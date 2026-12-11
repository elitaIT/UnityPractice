using UnityEngine;

public sealed class CannonController : MonoBehaviour
{
    [SerializeField] Transform muzzle;
    [SerializeField] QuadraticDrag projectile;
    [SerializeField] TrajectoryRenderer trajectory;
    [SerializeField] TargetSpawner targets;
    [SerializeField] bool randomize;
    [SerializeField] float nextMass = 1.2f;
    [SerializeField] float nextRadius = 0.28f;
    [SerializeField] float speed = 12f;

    public void Setup(Transform exit, QuadraticDrag sphere, TrajectoryRenderer guide, TargetSpawner spawner)
    {
        muzzle = exit; projectile = sphere; trajectory = guide;
        targets = spawner; randomize = spawner != null;
    }

    void Start() { SelectNext(); }

    void SelectNext()
    {
        if (!randomize) return;
        nextMass = Random.Range(0.6f, 2f);
        nextRadius = Random.Range(0.18f, 0.48f);
    }

    void Update()
    {
        float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        float z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        float yaw = (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0);
        transform.Rotate(0f, yaw * 72f * Time.deltaTime, 0f);
        var p = transform.position + Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f) * (4f * Time.deltaTime);
        transform.position = new Vector3(Mathf.Clamp(p.x, -9f, 9f), p.y, Mathf.Clamp(p.z, -7f, 3f));
        if (Input.GetKeyDown(KeyCode.Space)) Fire();
    }

    public void Fire()
    {
        var sphere = Instantiate(projectile, muzzle.position, muzzle.rotation);
        sphere.SetPhysicalParams(nextMass, nextRadius);
        sphere.Launch(muzzle.forward * speed);
        SelectNext();
    }

    void LateUpdate() => trajectory.Draw(muzzle.position, muzzle.forward * speed, nextMass, nextRadius);

    void OnGUI()
    {
        var area = new Rect(18, 18, 310, randomize ? 104 : 132);
        GUI.Box(area, GUIContent.none);
        GUILayout.BeginArea(new Rect(30, 23, 286, area.height - 6));
        GUILayout.Label(randomize ? "01  /  ПУШКА И МИШЕНИ" : "02  /  БАЛЛИСТИКА");
        GUILayout.Label("WASD: перемещение   Q/E: поворот   Space: пуск");
        GUILayout.Label($"Следующий шар: масса {nextMass:F2}   радиус {nextRadius:F2}");
        if (randomize) GUILayout.Label($"Попадания: {targets.Score}");
        else
        {
            nextMass = GUILayout.HorizontalSlider(nextMass, 0.6f, 2f);
            nextRadius = GUILayout.HorizontalSlider(nextRadius, 0.18f, 0.48f);
        }
        GUILayout.EndArea();
    }
}

