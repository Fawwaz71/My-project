using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Screen-space HUD: a crosshair dot and a "[E] Action" prompt panel.
// Built from code, so the scene needs no UI objects. CanvasScaler keeps the size
// the same at any resolution or Game view scale.
public class InteractionHud
{
    private static readonly Color Idle = new Color(1f, 1f, 1f, 0.8f);
    private static readonly Color Active = new Color(1f, 0.85f, 0.2f, 1f);

    private readonly GameObject root;
    private readonly Image crosshair;
    private readonly GameObject prompt;
    private readonly TextMeshProUGUI label;

    public InteractionHud()
    {
        root = new GameObject("Interaction HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        crosshair = CreateImage("Crosshair", root.transform, Idle);
        crosshair.rectTransform.sizeDelta = new Vector2(6f, 6f);

        Image panel = CreateImage("Prompt", root.transform, new Color(0f, 0f, 0f, 0.65f));
        prompt = panel.gameObject;
        panel.rectTransform.anchoredPosition = new Vector2(0f, -110f);
        var row = prompt.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(12, 24, 10, 10);
        row.spacing = 16f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        var fit = prompt.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image key = CreateImage("Key", prompt.transform, Color.white);
        var keySize = key.gameObject.AddComponent<LayoutElement>();
        keySize.preferredWidth = 44f;
        keySize.preferredHeight = 44f;
        TextMeshProUGUI keyText = CreateText("E", key.transform, Color.black);
        keyText.rectTransform.anchorMin = Vector2.zero;
        keyText.rectTransform.anchorMax = Vector2.one;
        keyText.rectTransform.sizeDelta = Vector2.zero;

        label = CreateText("", prompt.transform, Color.white);
        prompt.SetActive(false);
    }

    // action == null hides the prompt; the crosshair turns yellow while something can be used.
    public void Show(string action)
    {
        bool visible = action != null;
        crosshair.color = visible ? Active : Idle;
        crosshair.rectTransform.sizeDelta = visible ? new Vector2(10f, 10f) : new Vector2(6f, 6f);
        if (prompt.activeSelf != visible) prompt.SetActive(visible);
        if (visible && label.text != action) label.text = action;
    }

    public void SetVisible(bool visible)
    {
        if (root.activeSelf != visible) root.SetActive(visible);
    }

    public void Destroy() => Object.Destroy(root);

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(string text, Transform parent, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 28f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }
}
