using UnityEngine;

// Roll-down projector screen. The fabric is scaled from its top edge, and the bottom bar and
// pull handle move up with it. Raised and lowered by ScreenSwitch (E on the wall switch).
public class ProjectorScreen : MonoBehaviour
{
    [SerializeField] private Transform fabric;
    [SerializeField] private Transform[] bottomParts;
    [SerializeField, Min(0.1f)] private float rollSeconds = 4f;

    private Transform pivot;
    private Vector3[] bottomStart;
    private float travel;
    private float amount = 1f;   // 1 = fully down (as modeled), 0 = rolled up
    private float target = 1f;

    public bool IsLowered => target > 0.5f;

    private void Awake()
    {
        // Scale around a world-aligned pivot on the fabric's top edge, so it rolls up into the housing.
        Bounds b = fabric.GetComponent<Renderer>().bounds;
        travel = b.size.y;
        pivot = new GameObject("Screen Roll Pivot").transform;
        pivot.position = new Vector3(b.center.x, b.max.y, b.center.z);
        fabric.SetParent(pivot, true);

        bottomStart = new Vector3[bottomParts.Length];
        for (int i = 0; i < bottomParts.Length; i++)
            bottomStart[i] = bottomParts[i].position;
    }

    private void Update()
    {
        if (Mathf.Approximately(amount, target)) return;

        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / rollSeconds);
        pivot.localScale = new Vector3(1f, Mathf.Max(amount, 0.01f), 1f);

        Vector3 rise = Vector3.up * ((1f - amount) * travel);
        for (int i = 0; i < bottomParts.Length; i++)
            bottomParts[i].position = bottomStart[i] + rise;
    }

    // Pressing again while it moves reverses the direction.
    public void Toggle() => target = IsLowered ? 0f : 1f;
}
