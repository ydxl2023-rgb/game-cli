using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Territory output detail and original threshold descriptions.</summary>
public sealed partial class UIManor
{
    /// <summary>Four original threshold controls.</summary>
    [SerializeField]
    private Button[] woodButtons;

    /// <summary>Unreached markers.</summary>
    [SerializeField]
    private GameObject[] woodInactive;

    /// <summary>Reached markers.</summary>
    [SerializeField]
    private GameObject[] woodActive;

    /// <summary>Progress track and band captions.</summary>
    [SerializeField]
    private GameObject[] woodScale;

    /// <summary>Normal output before the level gate.</summary>
    [SerializeField]
    private GameObject[] woodBasic;

    /// <summary>Progress up to the final output threshold.</summary>
    [SerializeField]
    private Image woodFill;

    /// <summary>Full-page tap receiver for the open hint.</summary>
    [SerializeField]
    private Button woodDismiss;

    /// <summary>Shared original description bubble.</summary>
    [SerializeField]
    private RectTransform woodHint;

    /// <summary>Pointer to the tapped marker.</summary>
    [SerializeField]
    private RectTransform woodArrow;

    /// <summary>Relative change in probability.</summary>
    [SerializeField]
    private Text woodCaption;

    /// <summary>Subscribe once to the four original threshold instances.</summary>
    private void BindLevelInfo()
    {
        for (int i = 0; i < woodButtons.Length; i++)
        {
            int index = i;
            woodButtons[i].onClick.AddListener(() => ShowLevelHint(index));
        }

        woodDismiss.onClick.AddListener(CloseLevelHint);
    }

    /// <summary>Remove this widget's listeners with the owning page.</summary>
    private void UnbindLevelInfo()
    {
        CloseLevelHint();
        woodDismiss.onClick.RemoveListener(CloseLevelHint);
        foreach (var button in woodButtons)
            button.onClick.RemoveAllListeners();
    }

    /// <summary>Read only the cumulative wood credited at the current level.</summary>
    private void RefreshLevelInfo()
    {
        var setup = Excel.manorGlobalConfig[1];
        bool visible = state.level > setup.StoneOutputLvLimit;
        foreach (var node in woodBasic)
            node.SetActive(!visible);

        foreach (var node in woodScale)
            node.SetActive(visible);

        var bands = setup.StoneThresholds;
        woodFill.fillAmount = Mathf.Clamp01((float)state.woodOutput / bands[bands.Count - 1]);
        for (int i = 0; i < woodButtons.Length; i++)
        {
            bool reached = state.woodOutput >= bands[i];
            woodButtons[i].gameObject.SetActive(visible);
            woodActive[i].SetActive(reached);
            woodInactive[i].SetActive(!reached);
        }
    }

    /// <summary>Anchor the source bubble to the tapped marker and clamp its horizontal edges.</summary>
    /// <param name="index">Band in original display order.</param>
    private void ShowLevelHint(int index)
    {
        int delta = Excel.manorGlobalConfig[1].StoneRates[index] - 100;
        woodCaption.text = delta == 0 ? CommonText.Get(Excel.TEXT_MANOR_STONE_NORMAL)
            : Format(delta > 0 ? Excel.TEXT_MANOR_STONE_MORE : Excel.TEXT_MANOR_STONE_LESS, Mathf.Abs(delta));

        woodDismiss.gameObject.SetActive(true);
        var layer = (RectTransform)woodDismiss.transform;
        var target = (RectTransform)woodButtons[index].transform;
        var position = layer.InverseTransformPoint(target.TransformPoint(Vector2.up * target.rect.height / 2));
        float half = woodHint.rect.width / 2;
        float x = Mathf.Clamp(position.x, layer.rect.xMin + half, layer.rect.xMax - half);
        float height = woodHint.rect.height;
        woodHint.localPosition = new Vector3(x, position.y + woodArrow.rect.height + height / 2, 0);
        woodArrow.anchoredPosition = new Vector2(position.x - x + half, -height);
    }

    /// <summary>Release the bubble's temporary input shield.</summary>
    private void CloseLevelHint()
    {
        woodDismiss.gameObject.SetActive(false);
    }
}
