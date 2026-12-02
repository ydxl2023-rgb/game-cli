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

    /// <summary>Plays each original scroll transition once.</summary>
    /// <returns>The owned presentation sequence.</returns>
    private IEnumerator PlayAnnouncements()
    {
        while (pending.Count > 0)
        {
            var config = Config.Excel.taskConfig[pending.Dequeue()];
            yield return new WaitForSecondsRealtime(config.TipsDelayTime / 1000f);
            vm.Title = Config.Excel.propLanguageById(int.Parse(config.Description));
            scroll.SetActive(true);
            yield return new WaitForSecondsRealtime(2.5f);
            scroll.SetActive(false);
        }

        playback = null;
    }
}
