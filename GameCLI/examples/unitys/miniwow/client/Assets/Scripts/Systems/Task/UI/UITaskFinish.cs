using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;

/// <summary>Displays original completion scrolls without consuming gameplay input.</summary>
[Config("Assets/Data/Widgets/Task/UITaskFinish.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UITaskFinish : UIWidget<VMTaskFinish>
{
    /// <summary>Authored scroll with the original opening and closing animation.</summary>
    [SerializeField]
    private GameObject scroll;

    /// <summary>Safe-top adjustment preserving the original gap above the compact battle result title.</summary>
    [SerializeField]
    private float battleScrollOffset;

    /// <summary>Committed task announcements waiting for their presentation turn.</summary>
    private readonly Queue<int> pending = new Queue<int>();

    /// <summary>Owned announcement playback.</summary>
    private Coroutine playback;

    /// <summary>Releases announcements when the owning task system closes.</summary>
    public override void Deactive()
    {
        if (playback != null)
            StopCoroutine(playback);

        playback = null;
        pending.Clear();
        scroll.SetActive(false);

        base.Deactive();
    }

    /// <summary>Queues a committed completion using its configured description.</summary>
    /// <param name="taskId">Completed task configuration key.</param>
    public void Show(int taskId)
    {
        pending.Enqueue(taskId);
        if (playback == null)
            playback = StartCoroutine(PlayAnnouncements());
    }

    /// <summary>Initializes an invisible, noninteractive announcement layer.</summary>
    /// <returns>Whether binding completed.</returns>
    protected override bool Bind()
    {
        scroll.SetActive(false);

        return true;
    }

    /// <summary>Keeps activity headers and reward captures clear until the owning page closes.</summary>
    /// <param name="ui">Current widget owner.</param>
    /// <returns>Whether a modal needs the unobstructed screen, including its screenshot frame.</returns>
    private static bool IsCovered(UISystem ui)
    {
        return ui.TryGetWidget<UIChapterTask>(out _) || ui.TryGetWidget<UIChapterReward>(out _)
            || ui.TryGetWidget<UISevenDaySign>(out _) || ui.TryGetWidget<UIGrowthTrial>(out _)
            || ui.TryGetWidget<UIDailyTask>(out _);
    }

    /// <summary>Plays each original scroll transition once.</summary>
    /// <returns>The owned presentation sequence.</returns>
    private IEnumerator PlayAnnouncements()
    {
        while (pending.Count > 0)
        {
            var config = Config.Excel.taskConfig[pending.Dequeue()];
            yield return new WaitForSecondsRealtime(config.TipsDelayTime / 1000f);
            var ui = UISystem.GetSingleton();
            while (IsCovered(ui))
                yield return null;

            vm.Title = Config.Excel.propLanguageById(int.Parse(config.Description));
            var rectangle = (RectTransform)scroll.transform;
            rectangle.anchoredPosition = config.TaskConditionType == Config.ETaskConditionType.PassedBattleId
                ? Vector2.up * battleScrollOffset : Vector2.zero;
            scroll.SetActive(true);
            var animator = scroll.GetComponent<Animator>();
            float remaining = 2.5f;
            while (remaining > 0)
            {
                yield return null;
                if (IsCovered(ui))
                {
                    // Preserve this transition while a later popup captures and displays its backdrop.
                    animator.keepAnimatorStateOnDisable = true;
                    scroll.SetActive(false);
                    while (IsCovered(ui))
                        yield return null;

                    scroll.SetActive(true);
                    animator.keepAnimatorStateOnDisable = false;
                }
                else
                    remaining -= Time.unscaledDeltaTime;
            }
            scroll.SetActive(false);
            rectangle.anchoredPosition = Vector2.zero;
        }

        playback = null;
    }
}
