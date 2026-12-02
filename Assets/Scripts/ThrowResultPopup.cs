using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Big text in the middle of the screen showing how many pins the last throw knocked down.
// Built at runtime, so nothing has to be added to the scene.
public class ThrowResultPopup : MonoBehaviour
{
    public float showTime = 1.0f;
    public float fadeTime = 0.3f;

    private CanvasGroup group;
    private RectTransform labelRect;
    private TMP_Text label;
    private Coroutine routine;

    public static ThrowResultPopup Create()
    {
        GameObject go = new GameObject("ThrowResultPopup");
        ThrowResultPopup popup = go.AddComponent<ThrowResultPopup>();
        popup.Build();
        return popup;
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        labelRect = go.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = new Vector2(0f, 140f);
        labelRect.sizeDelta = new Vector2(1200f, 220f);

        label = go.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 130f;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(0, 0, 0, 255);
    }

    public void Show(string message, Color color)
    {
        if (label == null) return;
        label.text = message;
        label.color = color;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        const float popTime = 0.18f;
        group.alpha = 1f;

        for (float t = 0f; t < popTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / popTime);
            float ease = 1f - (1f - k) * (1f - k);
            labelRect.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, ease);
            yield return null;
        }
        labelRect.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(showTime);

        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / fadeTime;
            yield return null;
        }
        group.alpha = 0f;
        routine = null;
    }
}
