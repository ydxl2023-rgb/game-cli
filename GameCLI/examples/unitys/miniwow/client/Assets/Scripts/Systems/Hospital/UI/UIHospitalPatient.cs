using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the original ShopHero body and deadline for one real hospital service.</summary>
public sealed class UIHospitalPatient : UIWidget<VMHospitalPatient>
{
    /// <summary>Original body whose facing follows its position in the hospital room.</summary>
    [SerializeField]
    private Image bodyImage;

    /// <summary>Clears released artwork before the actual list instance is destroyed.</summary>
    /// <param name="value">Patient model being detached.</param>
    public override void Unref(VM value)
    {
        if (!vm || !ReferenceEquals(vm, value))
            return;

        base.Unref(value);
        bodyImage.enabled = false;
        bodyImage.sprite = null;
    }

    /// <summary>Places a real patient once within the original complete floor region.</summary>
    /// <returns>Whether the current display was bound.</returns>
    protected override bool Bind()
    {
        var rect = (RectTransform)transform;
        var room = (RectTransform)rect.parent;
        rect.anchorMin = new Vector2(Random.Range(0f, 1f), Random.Range(0f, 1f));
        rect.anchorMax = rect.anchorMin;
        rect.anchoredPosition = Vector2.zero;
        var scale = bodyImage.rectTransform.localScale;
        scale.x = Mathf.Abs(scale.x) * (rect.anchorMin.x > .5f ? -1 : 1);
        bodyImage.rectTransform.localScale = scale;
        foreach (var patient in room.Cast<Transform>().Select(child => child.GetComponent<UIHospitalPatient>())
            .Where(patient => patient && patient.vm)
            .OrderByDescending(patient => ((RectTransform)patient.transform).anchorMin.y).ToArray())
            patient.transform.SetAsLastSibling();

        return true;
    }

    /// <summary>Shows the current patient's actual loaded sprite without a cold white rectangle.</summary>
    private void LateUpdate()
    {
        bodyImage.enabled = vm && bodyImage.sprite;
    }
}
