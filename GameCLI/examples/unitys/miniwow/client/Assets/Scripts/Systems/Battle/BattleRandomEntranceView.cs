using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original BossEntrancePage native transition names.</summary>
public static class BattleRandomEntranceAnimationNames
{
    /// <summary>Source popup entrance and original gather/close button bounce.</summary>
    public const string entrance = "RandomBossEntranceIn";
}

/// <summary>Projects the original BossEntrancePage with only the supported local cost and battle.</summary>
public sealed class BattleRandomEntranceView : MonoBehaviour
{
    /// <summary>Original popup fade and button-scale tracks.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>Original configured battle caption.</summary>
    [SerializeField]
    private Text battleName;

    /// <summary>Actual horn cost and owned balance displayed on the original battle button.</summary>
    [SerializeField]
    private Text cost;

    /// <summary>Actual configured event reward, separate from undisclosed monster drops.</summary>
    [SerializeField]
    private Text reward;

    /// <summary>Original MonsterShow models paired with each supported battle.</summary>
    [SerializeField]
    private GameObject[] qualityPreviews;

    /// <summary>Original battle identities paired with the installed MonsterShow models.</summary>
    [SerializeField]
    private int[] previewStageIds;

    /// <summary>Parent Widget-owned original gather intention.</summary>
    private Action gather;

    /// <summary>Parent Widget-owned popup close intention.</summary>
    private Action close;

    /// <summary>Emits the original gather button intention without charging inventory.</summary>
    public void Gather()
    {
        gather();
    }

    /// <summary>Closes the preview without changing or charging the actual event.</summary>
    public void Close()
    {
        close();
    }

    /// <summary>Displays the original actual battle and manual horn cost.</summary>
    /// <param name="definition">Actual configured random battle.</param>
    /// <param name="source">Original exploration event definition.</param>
    /// <param name="balance">Current real horn inventory.</param>
    /// <param name="gathered">Parent-owned gather intention.</param>
    /// <param name="closed">Parent-owned close intention.</param>
    internal void Show(Config.BattleEntry definition, Config.ExploreRandomEvent source, long balance,
        Action gathered, Action closed)
    {
        gather = gathered;
        close = closed;
        battleName.text = CommonText.Get(definition.NameTextID);
        cost.text = string.Format(CommonText.Get(Config.Excel.TEXT_DUNGEON_COST), source.CostAmount, balance);
        reward.text = CommonText.Get(definition.DescriptionSourceTextID);
        for (int index = 0; index < qualityPreviews.Length; index++)
            qualityPreviews[index].SetActive(previewStageIds[index] == definition.ID);
        gameObject.SetActive(true);
        motion.Play(BattleRandomEntranceAnimationNames.entrance, PlayMode.StopAll);
    }
}
