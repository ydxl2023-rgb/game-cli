using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the recovered native exploration marker without owning exploration state.</summary>
public sealed class BattleMapExplorerView : MonoBehaviour
{
    /// <summary>One source movie clip with the original per-frame delay retained.</summary>
    [Serializable]
    private sealed class StatusClip
    {
        /// <summary>Activity represented by this native clip.</summary>
        [SerializeField]
        private ExploreMapHeroState state;

        /// <summary>Explicit image target at the original movie-clip rectangle.</summary>
        [SerializeField]
        private Image target;

        /// <summary>Frames restored into their original padded atlas space.</summary>
        [SerializeField]
        private Sprite[] frames;

        /// <summary>Native frame interval plus that frame's additional delay, in seconds.</summary>
        [SerializeField]
        private float[] durations;

        /// <summary>Chooses this clip and samples native looping frame durations.</summary>
        /// <param name="current">Actual current activity.</param>
        /// <param name="elapsed">Elapsed presentation time since this activity began.</param>
        public void Sample(ExploreMapHeroState current, float elapsed)
        {
            bool visible = current == state;
            target.gameObject.SetActive(visible);
            if (!visible)
                return;

            float duration = 0;
            foreach (float frameDuration in durations)
                duration += frameDuration;

            float time = elapsed % duration;
            int index = 0;
            while (index < durations.Length - 1 && time >= durations[index])
            {
                time -= durations[index];
                index++;
            }
            target.sprite = frames[index];
        }
    }

    /// <summary>Native marker root with bottom-center source pivot.</summary>
    [SerializeField]
    private RectTransform marker;

    /// <summary>Original raw padded portrait, distinct from the footer composite.</summary>
    [SerializeField]
    private Image portrait;

    /// <summary>Quality decorations in native controller-page order.</summary>
    [SerializeField]
    private GameObject[] qualities;

    /// <summary>Profession decorations in native controller-index order.</summary>
    [SerializeField]
    private GameObject[] professions;

    /// <summary>Original selected gold backing and shadow.</summary>
    [SerializeField]
    private GameObject[] selectedDecorations;

    /// <summary>Five original list segments, each ten pixels wide with a two-pixel gap.</summary>
    [SerializeField]
    private GameObject[] actionPower;

    /// <summary>Native activity clips, including the original additional frame delays.</summary>
    [SerializeField]
    private StatusClip[] clips;

    /// <summary>Source-pixel to authored canvas-unit conversion.</summary>
    [SerializeField]
    private float units;

    /// <summary>Identity whose selection intention this component emits.</summary>
    private int heroId;

    /// <summary>Presentation status used only to avoid restarting the same native movie clip.</summary>
    private ExploreMapHeroState displayedState;

    /// <summary>Presentation time at the last actual status or identity change.</summary>
    private float stateStarted;

    /// <summary>Parent-owned selection callback; the component never changes business data.</summary>
    private Action<int> select;

    /// <summary>Emits the marker identity through its parent-owned selection callback.</summary>
    public void Select()
    {
        if (displayedState != ExploreMapHeroState.None)
            select(heroId);
    }

    /// <summary>Projects a detached actual explorer and source-configured appearance.</summary>
    /// <param name="hero">Actual exploration snapshot.</param>
    /// <param name="head">Raw original portrait.</param>
    /// <param name="quality">Original hero quality controller index.</param>
    /// <param name="profession">Original profession controller index.</param>
    /// <param name="selected">Whether this identity is currently selected.</param>
    /// <param name="selection">Parent-owned selection intention.</param>
    internal void Show(ExploreMapHeroSnapshot hero, Sprite head, int quality, int profession,
        bool selected, Action<int> selection)
    {
        if (heroId != hero.heroId || displayedState != hero.state)
            stateStarted = Time.unscaledTime;

        heroId = hero.heroId;
        displayedState = hero.state;
        select = selection;
        portrait.sprite = head;
        marker.anchoredPosition = new Vector2(hero.position.x, -hero.position.y) * units;
        for (int index = 0; index < qualities.Length; index++)
            qualities[index].SetActive(index == quality);

        for (int index = 0; index < professions.Length; index++)
            professions[index].SetActive(index == profession);

        foreach (var decoration in selectedDecorations)
            decoration.SetActive(selected);

        int count = Mathf.FloorToInt((float)hero.stamina / hero.staminaCapacity * actionPower.Length);
        for (int index = 0; index < actionPower.Length; index++)
            actionPower[index].SetActive(index < count);

        foreach (var clip in clips)
            clip.Sample(displayedState, Time.unscaledTime - stateStarted);
    }

    /// <summary>Samples the currently displayed source clip between business refreshes.</summary>
    private void Update()
    {
        foreach (var clip in clips)
            clip.Sample(displayedState, Time.unscaledTime - stateStarted);
    }
}
