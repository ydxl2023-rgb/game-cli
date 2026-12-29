using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared parchment, scrolling view and actions for village services.</summary>
internal abstract class UIServicePanel
{
    /// <summary>Parchment panel.</summary>
    protected readonly RectTransform frame;

    /// <summary>Scrollable service list.</summary>
    protected readonly RectTransform content;

    /// <summary>Owner of the delivery sprites.</summary>
    protected readonly UIHome hud;

    /// <summary>Shared HUD typeface.</summary>
    protected readonly Font font;

    /// <summary>Parchment text color.</summary>
    protected readonly Color ink = new Color32(78, 46, 28, 255);

    protected UIServicePanel(UIHome owner, GameObject visit, Action close)
    {
        hud = owner;
        if (Oathx.Widget.UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
            clock.SetVisible(false);

        frame = (RectTransform)visit.transform.Find("Window");
        var background = frame.GetComponent<Image>();
        background.sprite = hud.counterPaper;
        background.type = Image.Type.Simple;
        background.color = Color.white;
        frame.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        frame.sizeDelta = new Vector2(1000, 1660);
        var area = (RectTransform)hud.transform;
        float scale = Mathf.Min(1f, area.rect.width / 1060, area.rect.height / 1800);
        if (scale > 0)
            frame.localScale = Vector3.one * scale;

        var title = frame.Find("Title").GetComponent<Text>();
        font = title.font;
        title.gameObject.SetActive(false);
        StyleHeading(Label(frame, title.text, 0, 153, 850, 62, 47));
        var dismiss = Click(frame, "×", 385, 153, 80, 74, close, Color.white);
        dismiss.image.sprite = hud.mailTemplate.secondarySprite;
        dismiss.image.type = Image.Type.Sliced;
        Box(frame, "Rule", 0, 201, 850, 2, ink);

        var view = Box(frame, "Items", 0, 752, 850, 810, Color.clear);
        view.gameObject.AddComponent<RectMask2D>();
        content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(view, false);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = view;
        scroll.content = content;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    /// <summary>Create a top-anchored background.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="name">Display or control name.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="color">Fill color.</param>
    /// <returns>Created panel.</returns>
    protected RectTransform Box(Transform root, string name, float x, float y, float width, float height, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        image.color = color;

        return rect;
    }

    /// <summary>Create non-interactive counter text.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="value">Display text.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="size">Maximum font size.</param>
    /// <returns>Created label.</returns>
    protected Text Label(Transform root, string value, float x, float y, float width, float height, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        var rect = text.rectTransform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        text.font = font;
        text.fontSize = size;
        text.text = value;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = ink;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 24;
        text.resizeTextMaxSize = size;

        return text;
    }

    /// <summary>Emphasize product names and headings on the parchment.</summary>
    /// <param name="label">Counter heading.</param>
    protected static void StyleHeading(Text label)
    {
        label.fontStyle = FontStyle.Bold;
        label.color = new Color32(49, 27, 16, 255);
    }

    /// <summary>Bind a counter command.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="caption">Button label.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="handler">Click action.</param>
    /// <param name="color">Fill color.</param>
    /// <returns>Bound button.</returns>
    protected Button Click(Transform root, string caption, float x, float y, float width, float height,
        Action handler, Color color)
    {
        var rect = Box(root, caption, x, y, width, height, color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => handler());
        var label = Label(rect, caption, 0, height / 2, width - 12, height, 36);
        label.color = new Color32(255, 242, 209, 255);
        label.alignment = TextAnchor.MiddleCenter;

        return button;
    }

    /// <summary>Reuse the original confirmation control for counter transactions.</summary>
    protected Button CounterAction(string name, string caption, float x, float width, Action action)
    {
        var button = UnityEngine.Object.Instantiate(hud.mailTemplate.actionTemplate, frame, false);
        button.name = name;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -1490);
        rect.sizeDelta = new Vector2(width, 86);

        var label = button.GetComponentInChildren<Text>(true);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.rectTransform.sizeDelta = new Vector2(-16, 0);
        label.text = caption;
        button.onClick.AddListener(action.Invoke);
        button.gameObject.SetActive(true);

        return button;
    }
}
