using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// A world-space speech bubble built in code, so it needs no prefab, sprite, or font asset.
// Use SpeechBubble.Create(...) and then Show / ShowPrompt / Hide.
public class SpeechBubble : MonoBehaviour
{
    private const float PixelsToUnits = 0.01f;
    private const float BubbleWidth = 420f;

    private Transform anchor;
    private Vector3 offset;
    private RectTransform panel;
    private Image panelImage;
    private Image tail;
    private Text label;
    private ContentSizeFitter fitter;
    private LayoutElement labelLayout;
    private Coroutine typing;
    private string fullText = "";
    private float charsPerSecond = 45f;

    public bool IsTyping => typing != null;
    public bool IsVisible => gameObject.activeSelf;

    public static SpeechBubble Create(Transform anchor, Vector3 offset)
    {
        var root = new GameObject("SpeechBubble (" + anchor.name + ")", typeof(RectTransform));
        var bubble = root.AddComponent<SpeechBubble>();
        bubble.Build(anchor, offset);
        root.SetActive(false);
        return bubble;
    }

    private void Build(Transform followTarget, Vector3 worldOffset)
    {
        anchor = followTarget;
        offset = worldOffset;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 500;
        var rootRect = (RectTransform)transform;
        rootRect.sizeDelta = new Vector2(BubbleWidth, 100f);
        rootRect.localScale = Vector3.one * PixelsToUnits;

        // Panel (white box that grows upward from the anchor)
        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image),
                                     typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panelGo.transform.SetParent(transform, false);
        panel = (RectTransform)panelGo.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 14f);

        panelImage = panelGo.GetComponent<Image>();
        panelImage.color = new Color(1f, 1f, 1f, 0.96f);

        var layout = panelGo.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 12, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        fitter = panelGo.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Text
        var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        textGo.transform.SetParent(panel, false);
        label = textGo.GetComponent<Text>();
        label.font = LoadFont();
        label.fontSize = 30;
        label.color = new Color(0.08f, 0.08f, 0.1f);
        label.alignment = TextAnchor.MiddleCenter;
        label.supportRichText = true;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        labelLayout = textGo.GetComponent<LayoutElement>();

        // Little tail pointing down at the speaker
        var tailGo = new GameObject("Tail", typeof(RectTransform), typeof(Image));
        tailGo.transform.SetParent(transform, false);
        var tailRect = (RectTransform)tailGo.transform;
        tailRect.anchorMin = tailRect.anchorMax = new Vector2(0.5f, 0f);
        tailRect.sizeDelta = new Vector2(20f, 20f);
        tailRect.anchoredPosition = new Vector2(0f, 16f);
        tailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tail = tailGo.GetComponent<Image>();
        tail.color = panelImage.color;
    }

    private static Font LoadFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        return f;
    }

    // Full speech bubble with typewriter effect.
    public void Show(string text, bool typewriter = true)
    {
        gameObject.SetActive(true);
        SetCompact(false);
        fullText = text ?? "";
        if (typing != null) StopCoroutine(typing);
        typing = null;

        if (typewriter && isActiveAndEnabled)
            typing = StartCoroutine(TypeRoutine());
        else
            label.text = fullText;

        Follow();
    }

    // Small "E" style prompt.
    public void ShowPrompt(string text)
    {
        gameObject.SetActive(true);
        if (typing != null) StopCoroutine(typing);
        typing = null;
        SetCompact(true);
        fullText = text ?? "";
        label.text = fullText;
        Follow();
    }

    public void FinishTyping()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
        label.text = fullText;
    }

    public void Hide()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
        gameObject.SetActive(false);
    }

    private void SetCompact(bool compact)
    {
        fitter.horizontalFit = compact ? ContentSizeFitter.FitMode.PreferredSize
                                       : ContentSizeFitter.FitMode.Unconstrained;
        label.horizontalOverflow = compact ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        label.fontSize = compact ? 26 : 30;
        panel.sizeDelta = new Vector2(compact ? panel.sizeDelta.x : BubbleWidth, panel.sizeDelta.y);
        panelImage.color = compact ? new Color(0.1f, 0.1f, 0.12f, 0.85f) : new Color(1f, 1f, 1f, 0.96f);
        label.color = compact ? Color.white : new Color(0.08f, 0.08f, 0.1f);
        tail.color = panelImage.color;
        tail.enabled = !compact;
        labelLayout.preferredWidth = -1f;
    }

    private IEnumerator TypeRoutine()
    {
        label.text = "";
        // Rich-text tags are added in one go so they don't flash on screen half-typed.
        int i = 0;
        while (i < fullText.Length)
        {
            if (fullText[i] == '<')
            {
                int close = fullText.IndexOf('>', i);
                if (close > i) { i = close + 1; label.text = fullText.Substring(0, i); continue; }
            }
            i++;
            label.text = fullText.Substring(0, i);
            yield return new WaitForSeconds(1f / charsPerSecond);
        }
        typing = null;
    }

    private void LateUpdate()
    {
        if (anchor == null) { Destroy(gameObject); return; }
        Follow();
    }

    private void Follow()
    {
        if (anchor != null) transform.position = anchor.position + offset;
    }
}
