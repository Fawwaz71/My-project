using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Classroom > Setup Interaksi
// Adds the interaction pieces to the open scene. Safe to run again: seats are rebuilt,
// colliders and the clock are only added where missing.
public static class ClassroomSetup
{
    private const string Title = "Setup Interaksi";
    private const float SeatHeight = 0.5f;

    [MenuItem("Tools/Classroom/Setup Interaksi")]
    private static void Setup()
    {
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        if (player == null)
        {
            EditorUtility.DisplayDialog(Title, "Object Player (PlayerMovement) nggak ketemu. Buka SampleScene dulu.", "OK");
            return;
        }

        if (player.GetComponent<PlayerInteractor>() == null)
            Undo.AddComponent<PlayerInteractor>(player.gameObject);

        string colliders = SetupColliders();
        string seats = SetupSeats();
        string clock = SetupClock(player.transform);

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorUtility.DisplayDialog(Title, $"PlayerInteractor: OK\n{colliders}\n{seats}\n{clock}\n\nSimpan scene dengan Ctrl+S.", "OK");
    }

    // The imported model has no colliders, so the player walks through desks and chairs.
    // Give every mesh of the model a MeshCollider (static, non-convex is fine for CharacterController).
    private static string SetupColliders()
    {
        GameObject model = GameObject.Find("baked");
        if (model == null) return "Collider: object baked nggak ketemu.";

        int added = 0;
        foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
            Undo.AddComponent<MeshCollider>(mf.gameObject).sharedMesh = mf.sharedMesh;
            added++;
        }
        return $"Collider: {added} MeshCollider ditambahkan ke model.";
    }

    // Chairs in the model are found by material: student chairs (40), side conference chairs (5)
    // and the lecturer's office chair (the only one with "Cushion"). Re-running rebuilds all seats.
    private static readonly string[] StudentChairMaterials = { "Material.020", "Material.018" };
    private const string LecturerChairMaterial = "Cushion";
    private const string BoardMaterial = "Board";

    private static string SetupSeats()
    {
        GameObject old = GameObject.Find("Seats");
        if (old != null) Undo.DestroyObjectImmediate(old);

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        Renderer board = renderers.FirstOrDefault(r => UsesMaterial(r, BoardMaterial));
        var chairs = renderers
            .Where(r => UsesMaterial(r, LecturerChairMaterial) || StudentChairMaterials.Any(m => UsesMaterial(r, m)))
            .ToList();
        if (chairs.Count == 0) return "Kursi: nggak ada kursi yang ketemu di model.";

        var root = new GameObject("Seats");
        Undo.RegisterCreatedObjectUndo(root, Title);
        foreach (Renderer chair in chairs)
        {
            Bounds b = chair.bounds;
            var seat = new GameObject("Seat " + chair.name);
            seat.transform.SetParent(root.transform);
            seat.transform.position = new Vector3(b.center.x, b.min.y + SeatHeight, b.center.z);

            // Students face the whiteboard; the lecturer faces the class.
            if (board != null)
            {
                Vector3 facing = FlatAxis(board.bounds.center - b.center);
                if (UsesMaterial(chair, LecturerChairMaterial)) facing = -facing;
                seat.transform.rotation = Quaternion.LookRotation(facing);
            }
            seat.AddComponent<SeatInteractable>();

            // Trigger covers the whole chair, so aiming at the backrest or frame also shows "Sit down".
            var box = seat.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = seat.transform.InverseTransformPoint(b.center);
            Vector3 size = seat.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) + Vector3.one * 0.05f;
        }
        return $"Kursi: {chairs.Count} seat dibuat.";
    }

    private static bool UsesMaterial(Renderer r, string name) =>
        r.sharedMaterials.Any(m => m != null && m.name.StartsWith(name));

    // Snaps a direction to the nearest horizontal world axis (room walls are axis-aligned).
    private static Vector3 FlatAxis(Vector3 d) =>
        Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));

    private static string SetupClock(Transform player)
    {
        if (GameObject.Find("Clock Display") != null) return "Jam: sudah ada, dilewati.";

        Renderer face = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.name == "Clock")
            .Select(t => t.GetComponentInChildren<Renderer>())
            .FirstOrDefault(r => r != null);
        if (face == null) return "Jam: object Clock nggak ketemu.";

        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            return "Jam: TextMeshPro belum di-import. Klik Window > TextMeshPro > Import TMP Essential Resources, lalu jalankan menu ini lagi.";

        // The clock hangs on a wall: its thinnest horizontal side is the direction it faces.
        Bounds b = face.bounds;
        Vector3 normal = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
        if (Vector3.Dot(player.position - b.center, normal) < 0f) normal = -normal;
        float depth = Mathf.Abs(Vector3.Dot(b.extents, normal));
        float width = Mathf.Max(b.size.x, b.size.z);

        var go = new GameObject("Clock Display");
        Undo.RegisterCreatedObjectUndo(go, Title);
        var text = go.AddComponent<TextMeshPro>();
        go.transform.SetPositionAndRotation(b.center + normal * (depth + 0.005f), Quaternion.LookRotation(-normal));
        text.rectTransform.sizeDelta = new Vector2(width * 0.8f, b.size.y * 0.8f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 0.01f;
        text.fontSizeMax = 100f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.red;
        text.text = "12:00";

        var display = go.AddComponent<ClockDisplay>();
        var so = new SerializedObject(display);
        so.FindProperty("dayNight").objectReferenceValue = Object.FindFirstObjectByType<DayNightCycle>();
        so.FindProperty("bakedDigits").objectReferenceValue = face;
        so.ApplyModifiedPropertiesWithoutUndo();
        return "Jam: Clock Display dibuat.";
    }
}
