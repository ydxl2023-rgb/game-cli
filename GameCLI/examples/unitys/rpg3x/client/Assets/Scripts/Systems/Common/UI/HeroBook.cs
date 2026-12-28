using System;
using System.Linq;
using Config;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared book controls. The owning widget supplies all selection and action handlers.</summary>
public sealed class HeroBook : MonoBehaviour
{
    [SerializeField]
    private RectTransform layout;

    /// <summary>Keep all controls inside the available safe rectangle.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (layout)
        {
            var area = ((RectTransform)transform).rect;
            layout.localScale = Vector3.one * Mathf.Min(area.width / 1080f, area.height / 1920f);
        }
    }

    [SerializeField]
    private Sprite[] icons;

    [SerializeField]
    private Button portrait;

    [SerializeField]
    private Text heading;

    [SerializeField]
    private Text detail;

    [SerializeField]
    private Text level;

    [SerializeField]
    private Text description;

    [SerializeField]
    private Text hint;

    [SerializeField]
    private Button action;

    /// <summary>Current detail action, shared by learning and upgrades.</summary>
    internal RectTransform actionTarget => (RectTransform)action.transform;

    /// <summary>Resolve the existing skill and portrait assets by their configuration names.</summary>
    public Sprite Icon(string path)
    {
        var name = System.IO.Path.GetFileName(path);

        return icons.FirstOrDefault(sprite => sprite.name == name);
    }

    /// <summary>Display all unlocked heroes without changing the active Home actor.</summary>
    public void Roster(MasterEntity master, int selected, Action<HeroEntity> choose)
    {
        OnRectTransformDimensionsChange();

        var content = (RectTransform)portrait.transform.parent;
        var heroes = master.GetUnlockHeros();
        content.sizeDelta = new Vector2(content.sizeDelta.x, heroes.Length * 170);

        for (int i = 0; i < heroes.Length; i++)
        {
            var hero = heroes[i];
            var config = Excel.characterConfig[hero.configurationId];
            var button = Cell(portrait, i);

            button.transform.Find("Ring").GetComponent<Image>().color = selected == hero.heroId
                ? new Color32(255, 218, 111, 255) : new Color32(145, 124, 102, 255);
            button.transform.Find("Mask/Face").GetComponent<Image>().sprite = Icon(config.HeadUrl);

            button.onClick.AddListener(() => choose(hero));
        }

        for (int i = heroes.Length + 1; i < content.childCount; i++)
            content.GetChild(i).gameObject.SetActive(false);
    }

    /// <summary>Reuse each instantiated list item and replace the previous selection handler.</summary>
    public static Button Cell(Button template, int index)
    {
        var parent = template.transform.parent;
        var button = parent.childCount > index + 1
            ? parent.GetChild(index + 1).GetComponent<Button>() : Instantiate(template, parent);

        button.gameObject.SetActive(true);
        button.onClick.RemoveAllListeners();

        return button;
    }

    /// <summary>Update the page title and the fixed detail panel.</summary>
    public void Describe(int title, string name, string rank, string text, string message, int label,
        UnityEngine.Events.UnityAction click)
    {
        heading.text = CommonText.Get(title);
        detail.text = name;
        level.text = rank;
        description.text = text;
        hint.text = message;
        action.gameObject.SetActive(click != null);
        action.GetComponentInChildren<Text>(true).text = CommonText.Get(label);
        action.onClick.RemoveAllListeners();
        action.interactable = click != null;

        if (click != null)
            action.onClick.AddListener(click);
    }
}
