using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Menu: Tools > Classroom > Setup Projector & Monitor
// Builds the projector (spot light + slide cookies, lens/indicator glow, beam cone) and the lecturer
// monitor (off/on screen) in the open scene, under one root object "Projector & Monitor".
// Safe to run again: the root is rebuilt (Undo-able), generated assets are updated in place.
// The imported model itself is not modified: interaction triggers sit on the new objects.
public static class ProjectorMonitorSetup
{
    private const string Title = "Setup Projector & Monitor";
    private const string RootName = "Projector & Monitor";

    private const string SlidesFolder = "Assets/Textures/Slides";
    private const string CookiesFolder = "Assets/Textures/Slides/Cookies";
    private const string WallpaperPath = "Assets/Textures/Monitor/DesktopWallpaper.png";
    private const string GeneratedFolder = "Assets/Materials/ProjectorMonitor";
    private const string BeamShader = "Classroom/Projector Beam";
    private const string LitShader = "Universal Render Pipeline/Lit";

    private const string ProjectorObject = "Projector_Body";
    private const string ProjectionScreenMaterial = "Screen";   // roll-down screen in front of the board
    private const string BoardMaterial = "Board";
    private const string KeyboardMaterial = "Keyboard_Keys";
    private const string LecturerChairMaterial = "Cushion";
    // The lecturer PC is one mesh with one atlas material (PC_Diffuse). Its display panel is the
    // dark rectangle of that atlas; this is its UV rect (Unity UVs, v flipped by glTFast).
    private const string MonitorTexture = "PC_Diffuse";
    private static readonly Rect MonitorScreenUV = Rect.MinMaxRect(0.64f, 0f, 0.95f, 0.53f);

    // Cookie layout: the spot cone is the circle inscribed in the square cookie, so the slide is
    // drawn inside a circle of this radius (fraction of the cookie size) and the rest stays black.
    private const int CookieSize = 1024;
    private const float CookieImageRadius = 0.46f;
    private const float ScreenFill = 0.92f;          // projected image size vs. the target surface

    [MenuItem("Tools/Classroom/Setup Projector & Monitor")]
    private static void SetupFromMenu()
    {
        string report = Run();
        if (Application.isBatchMode) Debug.Log($"[{Title}]\n{report}");
        else EditorUtility.DisplayDialog(Title, report + "\n\nSimpan scene dengan Ctrl+S.", "OK");
    }

    public static string Run()
    {
        Undo.SetCurrentGroupName(Title);
        int undoGroup = Undo.GetCurrentGroup();

        GameObject old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, Title);

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var lines = new List<string>
        {
            SetupProjector(root.transform, renderers, out ProjectorController projector),
            SetupMonitor(root.transform, renderers),
            SetupSlideClicker(root.transform, renderers, projector),
        };

        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(root.scene);
        return string.Join("\n", lines);
    }

    // ---------------------------------------------------------------- projector

    private static string SetupProjector(Transform root, Renderer[] renderers, out ProjectorController controller)
    {
        controller = null;
        Renderer body = renderers.FirstOrDefault(r => r.name == ProjectorObject)
                        ?? renderers.FirstOrDefault(r => r.transform.parent != null && r.transform.parent.name == ProjectorObject);
        if (body == null) return $"Projector: object {ProjectorObject} nggak ketemu.";

        if (!FindProjectionTarget(renderers, body.bounds.center, out Vector3 target, out Vector3 wallNormal,
                out Vector2 surface, out string targetName))
            return "Projector: whiteboard / layar proyektor nggak ketemu.";

        // Slides -> cookies.
        List<SlideCookie> slides = BuildSlideCookies();
        float aspect = slides.Count > 0 ? slides[0].Aspect : 4f / 3f;
        CookieRect(aspect, out float imageW, out float imageH);

        // Lens = the tip of the body that points at the board.
        FindLens(body, target, out Vector3 lens, out float lensRadius);
        Vector3 forward = (target - lens).normalized;
        Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
        float distance = Vector3.Distance(lens, target);

        // Projected image: as big as fits on the target surface, in the slide's aspect.
        float width = Mathf.Min(surface.x * ScreenFill, surface.y * ScreenFill * aspect);
        float tanHalf = width / (2f * distance * imageW);
        float spotAngle = 2f * Mathf.Atan(tanHalf) * Mathf.Rad2Deg;
        // Fully lit out to the image corners (radius CookieImageRadius of 0.5), soft only in the black border.
        float innerAngle = 2f * Mathf.Atan(tanHalf * 0.95f) * Mathf.Rad2Deg;

        var go = new GameObject("Projector");
        go.transform.SetParent(root, false);
        go.transform.position = body.bounds.center;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = body.bounds.size + Vector3.one * 0.1f;

        // Spot light with the slide as cookie.
        var lightGo = new GameObject("Projector Light");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.SetPositionAndRotation(lens + forward * 0.01f, rotation);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = spotAngle;
        light.innerSpotAngle = innerAngle;
        light.range = distance * 1.6f;
        light.intensity = 15f;
        light.color = new Color(1f, 0.98f, 0.95f);
        light.shadows = LightShadows.None;
        light.cookie = slides.Count > 0 ? slides[0].Cookie : null;

        // Beam cone from the lens to the image corners on the wall.
        var beamGo = new GameObject("Projector Beam");
        beamGo.transform.SetParent(go.transform, false);
        beamGo.transform.SetPositionAndRotation(lightGo.transform.position, rotation);
        Mesh beamMesh = BuildBeamMesh(beamGo.transform, lensRadius, aspect, imageW * tanHalf, imageH * tanHalf, target, wallNormal);
        beamGo.AddComponent<MeshFilter>().sharedMesh = beamMesh;
        var beam = beamGo.AddComponent<MeshRenderer>();
        beam.sharedMaterial = GetBeamMaterial();
        MakeEffectRenderer(beam);

        // Lens glow: a flat glowing disc on the lens.
        GameObject lensGlow = CreateGlowSphere("Lens Glow", go.transform,
            GetLitMaterial("ProjectorLensGlow", Color.black, null, new Color(0.85f, 0.92f, 1f) * 4f, null, 0.9f));
        lensGlow.transform.SetPositionAndRotation(lens + forward * 0.004f, rotation);
        lensGlow.transform.localScale = new Vector3(lensRadius * 2f, lensRadius * 2f, 0.006f);

        // Indicator LED on the underside (the projector hangs upside down), behind the lens.
        Bounds b = body.bounds;
        Vector3 back = Vector3.ProjectOnPlane(b.center - lens, Vector3.up);
        Vector3 ledPos = lens + back * 0.5f;
        ledPos.y = b.min.y - 0.003f;
        GameObject led = CreateGlowSphere("Indicator LED", go.transform,
            GetLitMaterial("ProjectorIndicator", Color.black, null, new Color(0.2f, 1f, 0.35f) * 3f, null, 0.8f));
        led.transform.position = ledPos;
        led.transform.localScale = Vector3.one * 0.012f;

        controller = go.AddComponent<ProjectorController>();
        var so = new SerializedObject(controller);
        so.FindProperty("projectorLight").objectReferenceValue = light;
        so.FindProperty("beam").objectReferenceValue = beam;
        SetArray(so.FindProperty("glowParts"), new Object[] { lensGlow, led });
        SetArray(so.FindProperty("slideCookies"), slides.Select(s => (Object)s.Cookie).ToArray());
        SerializedProperty tints = so.FindProperty("slideTints");
        tints.arraySize = slides.Count;
        for (int i = 0; i < slides.Count; i++) tints.GetArrayElementAtIndex(i).colorValue = slides[i].BeamTint;
        so.ApplyModifiedPropertiesWithoutUndo();
        controller.SetOn(false);

        string slideInfo = slides.Count > 0 ? $"{slides.Count} slide" : $"TIDAK ada slide di {SlidesFolder}";
        return $"Projector: OK, diarahkan ke {targetName}, {slideInfo}.";
    }

    // The board, or the roll-down projection screen in front of it when the model has one.
    // Returns the centre of its front face, the wall normal (pointing into the room) and its size.
    private static bool FindProjectionTarget(Renderer[] renderers, Vector3 from, out Vector3 center,
        out Vector3 normal, out Vector2 size, out string name)
    {
        Renderer surface = renderers.Where(r => UsesMaterial(r, ProjectionScreenMaterial))
                               .OrderByDescending(r => FaceArea(r.bounds)).FirstOrDefault()
                           ?? renderers.Where(r => UsesMaterial(r, BoardMaterial))
                               .OrderByDescending(r => FaceArea(r.bounds)).FirstOrDefault();
        center = normal = Vector3.zero;
        size = Vector2.zero;
        name = null;
        if (surface == null) return false;

        Bounds b = surface.bounds;
        bool facesX = b.size.x < b.size.z;
        normal = facesX ? Vector3.right : Vector3.forward;
        if (Vector3.Dot(from - b.center, normal) < 0f) normal = -normal;
        center = b.center + normal * Mathf.Abs(Vector3.Dot(b.extents, normal));
        size = new Vector2(facesX ? b.size.z : b.size.x, b.size.y);
        name = UsesMaterial(surface, ProjectionScreenMaterial) ? "layar proyektor" : "whiteboard";
        return true;
    }

    private static float FaceArea(Bounds b) => Mathf.Max(b.size.x, b.size.z) * b.size.y;

    // The lens sticks out of the front of the body: take the mesh vertices furthest towards the target.
    private static void FindLens(Renderer body, Vector3 target, out Vector3 lens, out float radius)
    {
        Bounds b = body.bounds;
        Vector3 dir = Vector3.ProjectOnPlane(target - b.center, Vector3.up).normalized;
        lens = b.center + dir * Mathf.Abs(Vector3.Dot(b.extents, dir));
        radius = 0.025f;

        Mesh mesh = body.GetComponent<MeshFilter>() != null ? body.GetComponent<MeshFilter>().sharedMesh : null;
        if (mesh == null || !mesh.isReadable) return;

        Matrix4x4 toWorld = body.transform.localToWorldMatrix;
        Vector3[] world = mesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
        float front = world.Max(v => Vector3.Dot(v, dir));
        Vector3[] tip = world.Where(v => Vector3.Dot(v, dir) > front - 0.004f).ToArray();
        if (tip.Length < 3) return;

        Vector3 c = tip.Aggregate(Vector3.zero, (s, v) => s + v) / tip.Length;
        lens = c;
        radius = Mathf.Clamp(tip.Max(v => Vector3.ProjectOnPlane(v - c, dir).magnitude), 0.01f, 0.06f);
    }

    // Open frustum (4 sides, no caps) in the beam's local space. uv.y: 0 at the lens, 1 at the wall.
    private static Mesh BuildBeamMesh(Transform beam, float lensRadius, float aspect, float tanX, float tanY,
        Vector3 wallPoint, Vector3 wallNormal)
    {
        var sx = new[] { -1f, 1f, 1f, -1f };
        var sy = new[] { -1f, -1f, 1f, 1f };
        float nearX = lensRadius * Mathf.Min(1f, aspect), nearY = nearX / aspect;
        var near = new Vector3[4];
        var far = new Vector3[4];
        var wall = new Plane(wallNormal, wallPoint);
        for (int i = 0; i < 4; i++)
        {
            near[i] = new Vector3(sx[i] * nearX, sy[i] * nearY, 0f);
            Vector3 dir = beam.TransformDirection(new Vector3(sx[i] * tanX, sy[i] * tanY, 1f)).normalized;
            var ray = new Ray(beam.position, dir);
            far[i] = beam.InverseTransformPoint(wall.Raycast(ray, out float hit) ? ray.GetPoint(hit) : ray.GetPoint(5f));
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4, start = vertices.Count;
            Vector3 n = Vector3.Cross(near[j] - near[i], far[i] - near[i]).normalized;
            Vector3 side = (near[i] + near[j] + far[i] + far[j]) * 0.25f;
            if (Vector3.Dot(n, new Vector3(side.x, side.y, 0f)) < 0f) n = -n;

            vertices.AddRange(new[] { near[i], near[j], far[j], far[i] });
            normals.AddRange(new[] { n, n, n, n });
            uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        string path = $"{GeneratedFolder}/ProjectorBeam.asset";
        EnsureFolder(GeneratedFolder);
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "ProjectorBeam" };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // ---------------------------------------------------------------- slides

    private struct SlideCookie
    {
        public Texture2D Cookie;
        public float Aspect;
        public Color BeamTint;
    }

    // Size of the slide inside the cookie, as fractions of the cookie: the slide's diagonal fits the cone circle.
    private static void CookieRect(float aspect, out float w, out float h)
    {
        h = 2f * CookieImageRadius / Mathf.Sqrt(1f + aspect * aspect);
        w = h * aspect;
    }

    // Every PNG/JPG directly in the Slides folder (sorted by name) becomes a square cookie in Slides/Cookies:
    // black border, slide centred. Cookies are regenerated on every run, so new slides just need a re-run.
    private static List<SlideCookie> BuildSlideCookies()
    {
        var result = new List<SlideCookie>();
        if (!AssetDatabase.IsValidFolder(SlidesFolder)) return result;

        string[] files = Directory.GetFiles(SlidesFolder)
            .Where(f => f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, System.StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (files.Length == 0) return result;
        EnsureFolder(CookiesFolder);

        foreach (string file in files)
        {
            var source = new Texture2D(2, 2);
            if (!source.LoadImage(File.ReadAllBytes(file)))
            {
                Object.DestroyImmediate(source);
                continue;
            }

            float aspect = (float)source.width / source.height;
            CookieRect(aspect, out float w, out float h);
            int iw = Mathf.RoundToInt(w * CookieSize), ih = Mathf.RoundToInt(h * CookieSize);
            int x0 = (CookieSize - iw) / 2, y0 = (CookieSize - ih) / 2;

            var pixels = new Color[CookieSize * CookieSize];
            Color sum = Color.black;
            for (int y = 0; y < ih; y++)
            {
                for (int x = 0; x < iw; x++)
                {
                    Color c = source.GetPixelBilinear((x + 0.5f) / iw, (y + 0.5f) / ih);
                    c.a = 1f;
                    pixels[(y0 + y) * CookieSize + x0 + x] = c;
                    sum += c;
                }
            }
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a == 0f) pixels[i] = Color.black;

            var cookie = new Texture2D(CookieSize, CookieSize, TextureFormat.RGB24, false);
            cookie.SetPixels(pixels);
            string path = $"{CookiesFolder}/{Path.GetFileNameWithoutExtension(file)}_Cookie.png";
            File.WriteAllBytes(path, cookie.EncodeToPNG());
            Object.DestroyImmediate(cookie);
            Object.DestroyImmediate(source);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = CookieSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            // Beam colour: the slide's average colour, mostly washed towards white.
            Color average = sum / Mathf.Max(1, iw * ih);
            Color tint = Color.Lerp(average, Color.white, 0.6f);
            tint /= Mathf.Max(tint.r, tint.g, tint.b, 1e-3f);
            tint.a = 1f;

            result.Add(new SlideCookie { Cookie = AssetDatabase.LoadAssetAtPath<Texture2D>(path), Aspect = aspect, BeamTint = tint });
        }
        return result;
    }

    // ---------------------------------------------------------------- monitor

    private static string SetupMonitor(Transform root, Renderer[] renderers)
    {
        Renderer monitor = renderers.FirstOrDefault(r => UsesTexture(r, MonitorTexture));
        if (monitor == null) return $"Monitor: renderer dengan tekstur {MonitorTexture} nggak ketemu.";

        if (!FindMonitorScreen(monitor, out Vector3 center, out Vector3 normal, out Vector3 up, out Vector2 size))
        {
            // Fallback: the side of the monitor facing the lecturer's chair.
            Bounds mb = monitor.bounds;
            Renderer chair = renderers.FirstOrDefault(r => UsesMaterial(r, LecturerChairMaterial));
            Vector3 towards = chair != null ? chair.bounds.center - mb.center : Vector3.back;
            normal = Mathf.Abs(towards.x) > Mathf.Abs(towards.z) ? new Vector3(Mathf.Sign(towards.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(towards.z));
            up = Vector3.up;
            center = mb.center + normal * Mathf.Abs(Vector3.Dot(mb.extents, normal));
            size = new Vector2(Mathf.Abs(Vector3.Dot(mb.size, Vector3.Cross(up, normal))) * 0.9f, mb.size.y * 0.6f);
        }

        var go = new GameObject("Lecturer Monitor");
        go.transform.SetParent(root, false);
        go.transform.position = monitor.bounds.center;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = monitor.bounds.size + Vector3.one * 0.04f;

        // Display quad just in front of the panel (Unity's quad is visible from its -Z side).
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "Monitor Screen";
        quad.transform.SetParent(go.transform, false);
        quad.transform.SetPositionAndRotation(center + normal * 0.0015f, Quaternion.LookRotation(-normal, up));
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        var screen = quad.GetComponent<MeshRenderer>();
        screen.shadowCastingMode = ShadowCastingMode.Off;

        var wallpaper = AssetDatabase.LoadAssetAtPath<Texture2D>(WallpaperPath);
        Material off = GetLitMaterial("MonitorOff", new Color(0.01f, 0.01f, 0.012f), null, Color.black, null, 0.85f);
        Material on = GetLitMaterial("MonitorOn", Color.white, wallpaper, Color.white * 0.6f, wallpaper, 0.6f);

        // Dim light so the screen lights up the desk and keyboard.
        var glowGo = new GameObject("Screen Glow");
        glowGo.transform.SetParent(go.transform, false);
        glowGo.transform.position = center + normal * 0.25f;
        var glow = glowGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 1.2f;
        glow.intensity = 0.3f;
        glow.color = new Color(0.55f, 0.75f, 1f);
        glow.shadows = LightShadows.None;

        var controller = go.AddComponent<MonitorController>();
        var so = new SerializedObject(controller);
        so.FindProperty("screen").objectReferenceValue = screen;
        so.FindProperty("materialIndex").intValue = 0;
        so.FindProperty("offMaterial").objectReferenceValue = off;
        so.FindProperty("onMaterial").objectReferenceValue = on;
        so.FindProperty("screenGlow").objectReferenceValue = glow;
        so.ApplyModifiedPropertiesWithoutUndo();
        controller.SetOn(false);

        string wp = wallpaper != null ? "" : $" (wallpaper {WallpaperPath} nggak ada)";
        return $"Monitor: OK pada {monitor.name}{wp}.";
    }

    // Finds the display panel of the PC mesh by its UV rect in the atlas; returns it in world space.
    private static bool FindMonitorScreen(Renderer monitor, out Vector3 center, out Vector3 normal, out Vector3 up, out Vector2 size)
    {
        center = normal = up = Vector3.zero;
        size = Vector2.zero;
        Mesh mesh = monitor.GetComponent<MeshFilter>() != null ? monitor.GetComponent<MeshFilter>().sharedMesh : null;
        if (mesh == null || !mesh.isReadable) return false;

        Vector3[] v = mesh.vertices;
        Vector3[] n = mesh.normals;
        Vector2[] uv = mesh.uv;
        int[] tris = mesh.triangles;
        if (uv.Length != v.Length || n.Length != v.Length) return false;

        // Candidates: triangles mapped entirely inside the display's UV rect. That also catches a few
        // tiny bevel triangles, so keep only those in the plane of the largest candidate (the panel).
        var candidates = new List<int>();
        int largest = -1;
        float largestArea = 0f;
        for (int t = 0; t < tris.Length; t += 3)
        {
            if (!MonitorScreenUV.Contains(uv[tris[t]]) || !MonitorScreenUV.Contains(uv[tris[t + 1]])
                || !MonitorScreenUV.Contains(uv[tris[t + 2]])) continue;
            candidates.Add(t);
            float area = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]).magnitude;
            if (area > largestArea) { largestArea = area; largest = t; }
        }
        if (largest < 0) return false;

        Vector3 planeNormal = Vector3.Cross(v[tris[largest + 1]] - v[tris[largest]], v[tris[largest + 2]] - v[tris[largest]]).normalized;
        if (Vector3.Dot(planeNormal, n[tris[largest]] + n[tris[largest + 1]] + n[tris[largest + 2]]) < 0f) planeNormal = -planeNormal;
        float planeDistance = Vector3.Dot(planeNormal, v[tris[largest]]);
        float tolerance = 0.002f * mesh.bounds.size.magnitude;

        var min = Vector3.positiveInfinity;
        var max = Vector3.negativeInfinity;
        foreach (int t in candidates)
        {
            Vector3 face = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
            if (face.sqrMagnitude < 1e-12f || Mathf.Abs(Vector3.Dot(face.normalized, planeNormal)) < 0.98f) continue;
            if (Enumerable.Range(0, 3).Any(k => Mathf.Abs(Vector3.Dot(planeNormal, v[tris[t + k]]) - planeDistance) > tolerance)) continue;
            for (int k = 0; k < 3; k++)
            {
                min = Vector3.Min(min, v[tris[t + k]]);
                max = Vector3.Max(max, v[tris[t + k]]);
            }
        }

        // Local space: the panel is flat along its normal axis; the other two axes span it.
        Transform t0 = monitor.transform;
        Vector3 localSize = max - min;
        int flat = localSize.x < localSize.y ? (localSize.x < localSize.z ? 0 : 2) : (localSize.y < localSize.z ? 1 : 2);
        int[] span = Enumerable.Range(0, 3).Where(i => i != flat).ToArray();
        Vector3 axisA = t0.TransformVector(Axis(span[0]) * localSize[span[0]]);
        Vector3 axisB = t0.TransformVector(Axis(span[1]) * localSize[span[1]]);
        if (Mathf.Abs(axisA.normalized.y) > Mathf.Abs(axisB.normalized.y)) (axisA, axisB) = (axisB, axisA);

        center = t0.TransformPoint((min + max) * 0.5f);
        normal = t0.TransformDirection(planeNormal).normalized;
        up = axisB.y >= 0f ? axisB.normalized : -axisB.normalized;
        size = new Vector2(axisA.magnitude, axisB.magnitude);
        return true;
    }

    // ---------------------------------------------------------------- slide clicker

    private static string SetupSlideClicker(Transform root, Renderer[] renderers, ProjectorController projector)
    {
        if (projector == null) return "Slide clicker: dilewati (projector belum ada).";
        Renderer keyboard = renderers.FirstOrDefault(r => UsesMaterial(r, KeyboardMaterial));
        if (keyboard == null) return "Slide clicker: keyboard dosen nggak ketemu (pakai panah kiri/kanan).";

        var go = new GameObject("Slide Clicker (Keyboard)");
        go.transform.SetParent(root, false);
        go.transform.position = keyboard.bounds.center;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = keyboard.bounds.size + new Vector3(0.02f, 0.04f, 0.02f);

        var clicker = go.AddComponent<SlideClicker>();
        var so = new SerializedObject(clicker);
        so.FindProperty("projector").objectReferenceValue = projector;
        so.ApplyModifiedPropertiesWithoutUndo();
        return "Slide clicker: OK di keyboard dosen.";
    }

    // ---------------------------------------------------------------- helpers

    private static bool UsesMaterial(Renderer r, string name) =>
        r.sharedMaterials.Any(m => m != null && m.name.StartsWith(name));

    private static bool UsesTexture(Renderer r, string name) =>
        r.sharedMaterials.Any(m => m != null && m.GetTexturePropertyNames()
            .Select(p => m.GetTexture(p)).Any(t => t != null && t.name.StartsWith(name)));

    private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

    private static void SetArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void MakeEffectRenderer(Renderer r)
    {
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static GameObject CreateGlowSphere(string name, Transform parent, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        MakeEffectRenderer(r);
        return go;
    }

    private static Material GetBeamMaterial()
    {
        Shader shader = Shader.Find(BeamShader);
        if (shader == null) throw new System.InvalidOperationException($"Shader {BeamShader} not found.");
        return GetOrCreateMaterial("ProjectorBeam", shader);
    }

    private static Material GetLitMaterial(string name, Color baseColor, Texture baseMap, Color emission, Texture emissionMap, float smoothness)
    {
        Material m = GetOrCreateMaterial(name, Shader.Find(LitShader));
        m.SetColor("_BaseColor", baseColor);
        m.SetTexture("_BaseMap", baseMap);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smoothness);
        m.SetColor("_EmissionColor", emission);
        m.SetTexture("_EmissionMap", emissionMap);
        bool emissive = emission.maxColorComponent > 0f;
        if (emissive) m.EnableKeyword("_EMISSION");
        else m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material GetOrCreateMaterial(string name, Shader shader)
    {
        EnsureFolder(GeneratedFolder);
        string path = $"{GeneratedFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader)
        {
            m.shader = shader;
        }
        return m;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
