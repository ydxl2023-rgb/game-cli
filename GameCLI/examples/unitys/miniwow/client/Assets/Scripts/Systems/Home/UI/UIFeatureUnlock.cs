using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Closes the current batch of freshly unlocked features.</summary>
public sealed class ReqFeatureUnlockClose : UIRequestEvent { }

/// <summary>Displays one original notification batch from a newly claimed task.</summary>
[Config("Assets/Data/Widgets/Home/UIFeatureUnlock.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIFeatureUnlock : UIWidget<VMFeatureUnlock>
{
    /// <summary>Centered original FunctionLabel slots.</summary>
    [SerializeField]
    private RectTransform[] entries;

    /// <summary>Icon graphics in label order.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Localized feature names in label order.</summary>
    [SerializeField]
    private Text[] titles;

    /// <summary>Original FunctionIcon sprites authored from the reviewed catalog.</summary>
    [SerializeField]
    private Sprite[] sprites;

    /// <summary>Original feature identities parallel to the sprite catalog.</summary>
    [SerializeField]
    private int[] featureIds;

    /// <summary>Owns the static frame beneath the notification.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Original in transition authored on the content group.</summary>
    [SerializeField]
    private Animation entrance;

    /// <summary>Releases the screenshot before normal closure.</summary>
    /// <param name="complete">Framework completion callback.</param>
    public override void Close(System.Action complete)
    {
        backdrop.Release();
        base.Close(complete);
    }

    /// <summary>Stops presentation on immediate session shutdown.</summary>
    public override void Deactive()
    {
        entrance.Stop();
        backdrop.Release();
        base.Deactive();
    }

    /// <summary>Projects the original centered flow and its 38-unit gap.</summary>
    /// <param name="features">Entries sharing a single committed unlock condition.</param>
    /// <returns>Whether the backdrop and labels were prepared.</returns>
    public bool Invalidate(Config.HomeFeature[] features)
    {
        if (features.Length > entries.Length || !backdrop.Capture(null))
            return false;

        backdrop.presentationReady += OnBackdropReady;
        for (int i = 0; i < entries.Length; i++)
        {
            var slot = entries[i];
            slot.gameObject.SetActive(i < features.Length);
            if (i >= features.Length)
                continue;

            var feature = features[i];
            icons[i].sprite = sprites[System.Array.IndexOf(featureIds, feature.ID)];
            titles[i].text = CommonText.Get(feature.NameTextID);
            slot.anchoredPosition = new Vector2((i - (features.Length - 1) * .5f) * (slot.sizeDelta.x + 57f), 0f);
        }

        return true;
    }

    /// <summary>Connects the original background click to the Home owner.</summary>
    /// <returns>Whether the binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.FeatureCloseClick = Send<ReqFeatureUnlockClose>;

        return true;
    }

    /// <summary>Starts the source animation on the first visible frame.</summary>
    private void OnBackdropReady()
    {
        backdrop.presentationReady -= OnBackdropReady;
        entrance.Play();
    }
}
