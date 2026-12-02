using UnityEngine;
using UnityEngine.UI;

// Vertical throw power bar on the right side of the screen. Built at runtime.
public class PowerBar : MonoBehaviour
{
    public float barHeight = 360f;
    public float barWidth = 36f;

    private Canvas canvas;
    private RectTransform fill;
    private Image fillImage;

    public static PowerBar Create()
    {
        GameObject go = new GameObject("PowerBar");
        PowerBar bar = go.AddComponent<PowerBar>();
        bar.Build();
        bar.SetValue(0f);
        bar.SetVisible(false);
        return bar;
    }

    public void SetVisible(bool visible)
    {
        if (canvas != null && canvas.enabled != visible) canvas.enabled = visible;
    }

    // 0..1
    public void SetValue(float value)
    {
        if (fill == null) return;
        value = Mathf.Clamp01(value);
        fill.sizeDelta = new Vector2(-8f, Mathf.Max(0f, (barHeight - 8f) * value));
        fillImage.color = value < 0.5f
            ? Color.Lerp(Color.green, Color.yellow, value * 2f)
            : Color.Lerp(Color.yellow, Color.red, (value - 0.5f) * 2f);
    }

    private void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image img;
        RectTransform bg = MakeRect("Background", transform, new Color(0f, 0f, 0f, 0.6f), new Vector2(barWidth, barHeight), out img);
        bg.anchorMin = new Vector2(1f, 0.5f);
        bg.anchorMax = new Vector2(1f, 0.5f);
        bg.pivot = new Vector2(0.5f, 0.5f);
        bg.anchoredPosition = new Vector2(-80f, 0f);

        fill = MakeRect("Fill", bg, Color.green, new Vector2(-8f, 0f), out fillImage);
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(1f, 0f);
        fill.pivot = new Vector2(0.5f, 0f);
        fill.anchoredPosition = new Vector2(0f, 4f);

        // Tick marks at 25%, 50%, 75%.
        for (int i = 1; i <= 3; i++)
        {
            RectTransform tick = MakeRect("Tick" + i, bg, new Color(1f, 1f, 1f, 0.5f), new Vector2(barWidth, 2f), out img);
            tick.anchoredPosition = new Vector2(0f, barHeight * i / 4f - barHeight * 0.5f);
        }
    }

    private static RectTransform MakeRect(string name, Transform parent, Color color, Vector2 size, out Image img)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        return rt;
    }
}
