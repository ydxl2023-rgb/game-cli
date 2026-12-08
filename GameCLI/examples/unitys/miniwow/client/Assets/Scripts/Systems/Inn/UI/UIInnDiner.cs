using Oathx.Widget;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native Metadata projection of the original noninteractive ShopHero component.</summary>
public sealed class UIInnDiner : UIWidget<VMInnDiner>
{
    /// <summary>Original body image whose facing follows its position within the room.</summary>
    [SerializeField]
    private Image bodyImage;

    /// <summary>Clears the released occupant artwork before its list object is destroyed.</summary>
    /// <param name="refVM">Actual diner whose binding is being released.</param>
    public override void Unref(VM refVM)
    {
        if (!vm || !ReferenceEquals(vm, refVM))
            return;

        base.Unref(refVM);
        bodyImage.enabled = false;
        bodyImage.sprite = null;
    }

    /// <summary>Places each actual occupant once within the original room's floor region.</summary>
    /// <returns>Whether the current diner presentation is bound.</returns>
    protected override bool Bind()
    {
        var rect = (RectTransform)transform;
        var room = (RectTransform)rect.parent;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.anchoredPosition = new Vector2(Random.Range(0, room.rect.width),
            Random.Range(0, room.rect.height));
        var scale = bodyImage.rectTransform.localScale;
        scale.x = Mathf.Abs(scale.x) * (rect.anchoredPosition.x > room.rect.width * .5f ? -1 : 1);
        bodyImage.rectTransform.localScale = scale;
        foreach (var diner in room.Cast<Transform>().Select(child => child.GetComponent<UIInnDiner>())
            .Where(diner => diner && diner.vm)
            .OrderByDescending(diner => ((RectTransform)diner.transform).anchoredPosition.y).ToArray())
            diner.transform.SetAsLastSibling();

        return true;
    }

    /// <summary>Shows only the actual body sprite supplied by the existing asynchronous binding.</summary>
    private void LateUpdate()
    {
        bodyImage.enabled = vm && bodyImage.sprite;
    }
}
