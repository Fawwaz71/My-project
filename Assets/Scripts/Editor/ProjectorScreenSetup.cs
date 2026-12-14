using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Classroom > Setup Projector Screen
// Builds the "Projector Screen" object: the roll-down controller plus a trigger on the wall switch.
// Safe to run again: the old object is replaced. The imported model is not changed.
public static class ProjectorScreenSetup
{
    private const string Title = "Setup Projector Screen";
    private const string ScreenMaterial = "Screen";   // every part of the roll-down screen
    private const string SwitchTexture = "Button";    // the wall switch (box + conduit) uses Button_Diffuse
    private const float SwitchBoxHeight = 0.2f;       // the box is the lowest 20 cm of the switch mesh
    private const float TriggerPadding = 0.08f;       // makes the small box easier to aim at

    [MenuItem("Tools/Classroom/Setup Projector Screen")]
    private static void Setup()
    {
        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var parts = renderers.Where(r => UsesMaterial(r, ScreenMaterial)).ToList();
        Renderer fabric = parts.OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
        if (fabric == null)
        {
            EditorUtility.DisplayDialog(Title, "Layar proyektor (material \"Screen\") nggak ketemu.", "OK");
            return;
        }

        // Bottom bar and pull handle: the screen parts that hang at or below the fabric's lower edge.
        float bottomEdge = fabric.bounds.min.y + 0.05f;
        Transform[] bottomParts = parts
            .Where(r => r != fabric && r.bounds.max.y < bottomEdge)
            .Select(r => r.transform)
            .ToArray();

        Renderer wallSwitch = renderers
            .Where(r => UsesTexture(r, SwitchTexture))
            .OrderBy(r => Vector3.Distance(r.bounds.center, fabric.bounds.center))
            .FirstOrDefault();
        if (wallSwitch == null)
        {
            EditorUtility.DisplayDialog(Title, "Saklar layar (tekstur \"Button\") nggak ketemu.", "OK");
            return;
        }

        GameObject old = GameObject.Find("Projector Screen");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject("Projector Screen");
        Undo.RegisterCreatedObjectUndo(root, Title);
        var screen = root.AddComponent<ProjectorScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("fabric").objectReferenceValue = fabric.transform;
        SerializedProperty list = so.FindProperty("bottomParts");
        list.arraySize = bottomParts.Length;
        for (int i = 0; i < bottomParts.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = bottomParts[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        Bounds box = SwitchBoxBounds(wallSwitch);
        var switchGo = new GameObject("Screen Switch");
        switchGo.transform.SetParent(root.transform);
        switchGo.transform.position = box.center;
        var trigger = switchGo.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = box.size + Vector3.one * TriggerPadding;
        var button = switchGo.AddComponent<ScreenSwitch>();
        var bso = new SerializedObject(button);
        bso.FindProperty("screen").objectReferenceValue = screen;
        bso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorUtility.DisplayDialog(Title,
            $"Layar: {fabric.name}, {bottomParts.Length} bagian bawah ikut naik-turun.\nSaklar: {wallSwitch.name}.\n\nSimpan scene dengan Ctrl+S.", "OK");
    }

    // The switch mesh includes the conduit running up the wall; keep only the box at the bottom.
    private static Bounds SwitchBoxBounds(Renderer r)
    {
        var filter = r.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return r.bounds;

        float limit = r.bounds.min.y + SwitchBoxHeight;
        bool found = false;
        var box = new Bounds();
        foreach (Vector3 v in filter.sharedMesh.vertices)
        {
            Vector3 p = r.transform.TransformPoint(v);
            if (p.y > limit) continue;
            if (found) box.Encapsulate(p);
            else { box = new Bounds(p, Vector3.zero); found = true; }
        }
        return found ? box : r.bounds;
    }

    private static bool UsesMaterial(Renderer r, string name) =>
        r.sharedMaterials.Any(m => m != null && m.name.StartsWith(name));

    private static bool UsesTexture(Renderer r, string name) =>
        r.sharedMaterials.Any(m => m != null && m.GetTexturePropertyNames()
            .Select(p => m.GetTexture(p)).Any(t => t != null && t.name.StartsWith(name)));
}
