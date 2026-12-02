using UnityEngine;
using UnityEngine.UI;

// Swinging arrow (hook controller). The value at the moment of the throw decides the curve.
// Built at runtime, so nothing has to be added to the scene.
public class HookMeter : MonoBehaviour
{
    public float speed = 2.2f;
    public float barWidth = 600f;

    // -1 (curve left) .. 0 (straight) .. +1 (curve right)
    public float Value { get; private set; }

    private Canvas canvas;
    private RectTransform marker;
    private Image markerImage;

    public static HookMeter Create(float speed)
    {
        GameObject go = new GameObject("HookMeter");
        HookMeter meter = go.AddComponent<HookMeter>();
        meter.speed = speed;
        meter.Build();
        meter.SetVisible(false);
        return meter;
    }

    public void SetVisible(bool visible)
    {
        if (canvas != null && canvas.enabled != visible) canvas.enabled = visible;
    }

    void Update()
    {
        Value = Mathf.Sin(Time.unscaledTime * speed);
        if (marker != null)
        {
            marker.anchoredPosition = new Vector2(Value * barWidth * 0.5f, 0f);
            markerImage.color = Color.Lerp(Color.green, Color.red, Mathf.Abs(Value));
        }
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
        RectTransform bar = MakeRect("Bar", transform, new Color(0f, 0f, 0f, 0.6f), new Vector2(barWidth, 28f), out img);
        bar.anchorMin = new Vector2(0.5f, 0f);
        bar.anchorMax = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0f, 90f);

        MakeRect("SweetSpot", bar, new Color(0.2f, 0.8f, 0.3f, 0.5f), new Vector2(barWidth * 0.12f, 28f), out img);
        MakeRect("Center", bar, Color.white, new Vector2(4f, 44f), out img);
        marker = MakeRect("Marker", bar, Color.green, new Vector2(14f, 50f), out markerImage);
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
