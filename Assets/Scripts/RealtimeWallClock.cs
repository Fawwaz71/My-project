using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class RealtimeWallClock : MonoBehaviour
{
    private const int TextureWidth = 704;
    private const int TextureHeight = 256;
    private const float FaceWidthFactor = 0.94f;
    private const float FaceHeightFactor = 0.84f;
    private const float SurfaceOffset = 0.01f;

    private static readonly int[] SegmentMasks =
    {
        0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110,
        0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111
    };

    private static readonly Dictionary<char, byte[]> BitmapGlyphs = new Dictionary<char, byte[]>
    {
        { 'A', new byte[] { 14, 17, 17, 31, 17, 17, 17 } },
        { 'C', new byte[] { 14, 17, 16, 16, 16, 17, 14 } },
        { 'D', new byte[] { 30, 17, 17, 17, 17, 17, 30 } },
        { 'E', new byte[] { 31, 16, 16, 30, 16, 16, 31 } },
        { 'F', new byte[] { 31, 16, 16, 30, 16, 16, 16 } },
        { 'H', new byte[] { 17, 17, 17, 31, 17, 17, 17 } },
        { 'I', new byte[] { 14, 4, 4, 4, 4, 4, 14 } },
        { 'M', new byte[] { 17, 27, 21, 21, 17, 17, 17 } },
        { 'N', new byte[] { 17, 25, 21, 19, 17, 17, 17 } },
        { 'O', new byte[] { 14, 17, 17, 17, 17, 17, 14 } },
        { 'P', new byte[] { 30, 17, 17, 30, 16, 16, 16 } },
        { 'R', new byte[] { 30, 17, 17, 30, 20, 18, 17 } },
        { 'S', new byte[] { 15, 16, 16, 14, 1, 1, 30 } },
        { 'T', new byte[] { 31, 4, 4, 4, 4, 4, 4 } },
        { 'U', new byte[] { 17, 17, 17, 17, 17, 17, 14 } },
        { 'W', new byte[] { 17, 17, 17, 21, 21, 21, 10 } },
        { 'Y', new byte[] { 17, 17, 10, 4, 4, 4, 4 } }
    };

    [SerializeField] private Material displayMaterialTemplate;

    private readonly Color32 backgroundColor = new Color32(3, 3, 5, 255);
    private readonly Color32 digitColor = new Color32(255, 18, 12, 255);
    private readonly Color32 labelColor = new Color32(145, 153, 167, 255);

    private Color32[] pixelBuffer;
    private Texture2D displayTexture;
    private Material displayMaterial;
    private Mesh displayMesh;
    private GameObject displaySurface;
    private long lastRenderedSecond = -1;

    private void Awake()
    {
        Transform clock = FindClock();
        if (clock == null)
        {
            Debug.LogError("RealtimeWallClock could not find the Clock model in this scene.", this);
            enabled = false;
            return;
        }

        MeshFilter clockMesh = clock.GetComponentInChildren<MeshFilter>(true);
        if (clockMesh == null || clockMesh.sharedMesh == null)
        {
            Debug.LogError("RealtimeWallClock requires a mesh on the Clock model.", this);
            enabled = false;
            return;
        }

        if (!CreateDisplaySurface(clock, clockMesh))
        {
            enabled = false;
            return;
        }

        RenderClock(DateTime.Now);
    }

    private void Update()
    {
        DateTime now = DateTime.Now;
        long currentSecond = now.Ticks / TimeSpan.TicksPerSecond;
        if (currentSecond != lastRenderedSecond)
        {
            RenderClock(now);
        }
    }

    private Transform FindClock()
    {
        GameObject[] roots = gameObject.scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            Transform[] candidates = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in candidates)
            {
                if (candidate.name == "Clock")
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private bool CreateDisplaySurface(Transform clock, MeshFilter clockMesh)
    {
        if (displayMaterialTemplate != null)
        {
            displayMaterial = new Material(displayMaterialTemplate);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                          ?? Shader.Find("Unlit/Texture")
                          ?? Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("RealtimeWallClock could not find a compatible Unlit shader.", this);
                return false;
            }

            displayMaterial = new Material(shader);
        }

        displayTexture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
        {
            name = "Runtime Wall Clock Display",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        pixelBuffer = new Color32[TextureWidth * TextureHeight];

        displayMaterial.name = "Runtime Wall Clock Material";
        displayMaterial.renderQueue = (int)RenderQueue.Geometry;

        if (displayMaterial.HasProperty("_BaseMap"))
        {
            displayMaterial.SetTexture("_BaseMap", displayTexture);
        }
        else if (displayMaterial.HasProperty("_MainTex"))
        {
            displayMaterial.SetTexture("_MainTex", displayTexture);
        }
        else
        {
            Debug.LogError("The display material has no supported texture property.", this);
            return false;
        }

        if (displayMaterial.HasProperty("_BaseColor"))
        {
            displayMaterial.SetColor("_BaseColor", Color.white);
        }
        else if (displayMaterial.HasProperty("_Color"))
        {
            displayMaterial.SetColor("_Color", Color.white);
        }

        Bounds meshBounds = clockMesh.sharedMesh.bounds;
        Vector3 facePoint = meshBounds.center;
        facePoint.z = meshBounds.max.z + SurfaceOffset;
        Vector3 worldPosition = clockMesh.transform.TransformPoint(facePoint);

        displaySurface = new GameObject("Real Time Display");
        Transform displayTransform = displaySurface.transform;
        displayTransform.SetParent(clock, false);
        displayTransform.localPosition = clock.InverseTransformPoint(worldPosition);
        displayTransform.localRotation = Quaternion.Inverse(clock.rotation) * clockMesh.transform.rotation;

        displayMesh = CreateDisplayMesh(
            meshBounds.size.x * Mathf.Abs(clockMesh.transform.localScale.x) * FaceWidthFactor,
            meshBounds.size.y * Mathf.Abs(clockMesh.transform.localScale.y) * FaceHeightFactor);
        displaySurface.AddComponent<MeshFilter>().sharedMesh = displayMesh;

        MeshRenderer displayRenderer = displaySurface.AddComponent<MeshRenderer>();
        displayRenderer.sharedMaterial = displayMaterial;
        displayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        displayRenderer.receiveShadows = false;
        displayRenderer.lightProbeUsage = LightProbeUsage.Off;
        displayRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return true;
    }

    private static Mesh CreateDisplayMesh(float width, float height)
    {
        Mesh mesh = new Mesh
        {
            name = "Runtime Wall Clock Quad",
            vertices = new[]
            {
                new Vector3(-width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, height * 0.5f, 0f),
                new Vector3(-width * 0.5f, height * 0.5f, 0f)
            },
            uv = new[]
            {
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void RenderClock(DateTime now)
    {
        for (int i = 0; i < pixelBuffer.Length; i++)
        {
            pixelBuffer[i] = backgroundColor;
        }

        const int timeDigitWidth = 70;
        const int timeDigitHeight = 116;
        const int timeThickness = 10;
        const int timeGap = 11;
        const int colonWidth = 14;
        const int timeY = 116;
        int timeLineWidth = 6 * timeDigitWidth + 2 * colonWidth + 7 * timeGap;
        int x = (TextureWidth - timeLineWidth) / 2;

        DrawDigit(now.Hour / 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);
        x += timeDigitWidth + timeGap;
        DrawDigit(now.Hour % 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);
        x += timeDigitWidth + timeGap;
        DrawColon(x, timeY, timeDigitHeight, colonWidth);
        x += colonWidth + timeGap;
        DrawDigit(now.Minute / 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);
        x += timeDigitWidth + timeGap;
        DrawDigit(now.Minute % 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);
        x += timeDigitWidth + timeGap;
        DrawColon(x, timeY, timeDigitHeight, colonWidth);
        x += colonWidth + timeGap;
        DrawDigit(now.Second / 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);
        x += timeDigitWidth + timeGap;
        DrawDigit(now.Second % 10, x, timeY, timeDigitWidth, timeDigitHeight, timeThickness);

        const int dateY = 66;
        DrawNumber(now.Day, 2, 104, dateY);
        DrawNumber(now.Month, 2, 185, dateY);
        DrawNumber(now.Year, 4, 299, dateY);
        DrawNumber(67, 2, 567, dateY);

        DrawCenteredText("DATE", 104, 24, 2, 3, labelColor);
        DrawCenteredText("MONTH", 185, 24, 2, 3, labelColor);
        DrawCenteredText("YEAR", 299, 24, 2, 3, labelColor);
        DrawCenteredText("TEMP", 567, 24, 2, 3, labelColor);
        DrawCenteredText(GetWeekdayLabel(now.DayOfWeek), 447, 47, 2, 2, digitColor);

        displayTexture.SetPixels32(pixelBuffer);
        displayTexture.Apply(false, false);
        lastRenderedSecond = now.Ticks / TimeSpan.TicksPerSecond;
    }

    private void DrawNumber(int value, int digitCount, int centerX, int y)
    {
        const int digitWidth = 22;
        const int digitHeight = 36;
        const int thickness = 4;
        const int gap = 5;
        int totalWidth = digitCount * digitWidth + (digitCount - 1) * gap;
        int x = centerX - totalWidth / 2;
        int divisor = 1;

        for (int i = 1; i < digitCount; i++)
        {
            divisor *= 10;
        }

        for (int i = 0; i < digitCount; i++)
        {
            DrawDigit((value / divisor) % 10, x, y, digitWidth, digitHeight, thickness);
            x += digitWidth + gap;
            divisor /= 10;
        }
    }

    private void DrawCenteredText(string text, int centerX, int y, int scaleX, int scaleY, Color32 color)
    {
        const int glyphWidth = 5;
        const int glyphSpacing = 1;
        int characterWidth = glyphWidth * scaleX;
        int spacing = glyphSpacing * scaleX;
        int totalWidth = text.Length * characterWidth + (text.Length - 1) * spacing;
        int x = centerX - totalWidth / 2;

        foreach (char character in text)
        {
            if (BitmapGlyphs.TryGetValue(character, out byte[] rows))
            {
                for (int row = 0; row < rows.Length; row++)
                {
                    for (int column = 0; column < glyphWidth; column++)
                    {
                        if ((rows[row] & (1 << (glyphWidth - column - 1))) != 0)
                        {
                            FillRect(
                                x + column * scaleX,
                                y + (rows.Length - row - 1) * scaleY,
                                scaleX,
                                scaleY,
                                color);
                        }
                    }
                }
            }

            x += characterWidth + spacing;
        }
    }

    private static string GetWeekdayLabel(DayOfWeek day)
    {
        switch (day)
        {
            case DayOfWeek.Monday: return "MON";
            case DayOfWeek.Tuesday: return "TUE";
            case DayOfWeek.Wednesday: return "WED";
            case DayOfWeek.Thursday: return "THU";
            case DayOfWeek.Friday: return "FRI";
            case DayOfWeek.Saturday: return "SAT";
            default: return "SUN";
        }
    }

    private void DrawDigit(int digit, int x, int y, int width, int height, int thickness)
    {
        int mask = SegmentMasks[digit];
        int middleY = y + (height - thickness) / 2;
        int halfHeight = height / 2;

        if ((mask & 1) != 0) FillRect(x + thickness, y + height - thickness, width - thickness * 2, thickness);
        if ((mask & 2) != 0) FillRect(x + width - thickness, y + halfHeight, thickness, halfHeight - thickness / 2);
        if ((mask & 4) != 0) FillRect(x + width - thickness, y + thickness / 2, thickness, halfHeight - thickness / 2);
        if ((mask & 8) != 0) FillRect(x + thickness, y, width - thickness * 2, thickness);
        if ((mask & 16) != 0) FillRect(x, y + thickness / 2, thickness, halfHeight - thickness / 2);
        if ((mask & 32) != 0) FillRect(x, y + halfHeight, thickness, halfHeight - thickness / 2);
        if ((mask & 64) != 0) FillRect(x + thickness, middleY, width - thickness * 2, thickness);
    }

    private void DrawColon(int x, int y, int height, int width)
    {
        int dotSize = width - 2;
        int dotX = x + (width - dotSize) / 2;
        FillRect(dotX, y + height / 3, dotSize, dotSize);
        FillRect(dotX, y + height * 2 / 3, dotSize, dotSize);
    }

    private void FillRect(int x, int y, int width, int height)
    {
        FillRect(x, y, width, height, digitColor);
    }

    private void FillRect(int x, int y, int width, int height, Color32 color)
    {
        int minX = Mathf.Max(0, x);
        int maxX = Mathf.Min(TextureWidth, x + width);
        int minY = Mathf.Max(0, y);
        int maxY = Mathf.Min(TextureHeight, y + height);
        for (int row = minY; row < maxY; row++)
        {
            int rowStart = row * TextureWidth;
            for (int column = minX; column < maxX; column++)
            {
                pixelBuffer[rowStart + column] = color;
            }
        }
    }

    private void OnDestroy()
    {
        if (displaySurface != null) Destroy(displaySurface);
        if (displayMesh != null) Destroy(displayMesh);
        if (displayMaterial != null) Destroy(displayMaterial);
        if (displayTexture != null) Destroy(displayTexture);
    }
}