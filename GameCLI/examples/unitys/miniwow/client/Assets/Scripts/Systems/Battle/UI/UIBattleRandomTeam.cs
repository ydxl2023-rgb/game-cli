using Oathx.Widget;
using UnityEngine;

/// <summary>Original TeamSettleCom entrance tracks, including per-team stagger.</summary>
public sealed class UIBattleRandomTeam : UIWidget<VMBattleRandomTeam>
{
    /// <summary>Original title plate, title, hero plate/icon, line, item plate/icon in source order.</summary>
    [SerializeField]
    private RectTransform[] movingParts;

    /// <summary>Original row backdrop, hero list and item list alpha tracks.</summary>
    [SerializeField]
    private CanvasGroup[] fadingParts;

    /// <summary>Whole-row visibility before its original delayed entrance.</summary>
    [SerializeField]
    private CanvasGroup visibility;

    /// <summary>Original part end positions retained across viewport changes.</summary>
    private readonly Vector2[] ends = new Vector2[7];

    /// <summary>Elapsed independent UI time.</summary>
    private float elapsed;

    /// <summary>Retires both nested original lists before removing the team.</summary>
    /// <param name="model">Current model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
        {
            while (vm.Heroes.Count > 0)
                vm.Heroes.RemoveAt(vm.Heroes.Count - 1);
            while (vm.Items.Count > 0)
                vm.Items.RemoveAt(vm.Items.Count - 1);
        }

        base.Unref(model);
    }

    /// <summary>Captures native source geometry after the existing list synchronizer binds.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        elapsed = 0;
        for (int index = 0; index < movingParts.Length; index++)
            ends[index] = movingParts[index].anchoredPosition;
        visibility.alpha = 0;
        visibility.blocksRaycasts = false;
        Tick(-vm.entranceDelay);

        return true;
    }

    /// <summary>Uses source timers without inheriting the combat speed multiplier.</summary>
    private void Update()
    {
        if (!vm)
            return;

        elapsed += Time.deltaTime;
        Tick(elapsed - vm.entranceDelay);
    }

    /// <summary>Ports original in transition positions and alpha tracks.</summary>
    /// <param name="time">Time after this row's original stagger.</param>
    private void Tick(float time)
    {
        visibility.alpha = time >= 0 ? 1 : 0;
        visibility.blocksRaycasts = time >= 0;
        float[] from = { -266, -230, -68, -58, -137, -68, -58 };
        float[] to = { -9, 34, 36, 45, 122, 36, 41 };
        for (int index = 0; index < movingParts.Length; index++)
        {
            float start = index >= 5 ? .33333334f : .25f;
            float value = Mathf.Clamp01((time - start) / .33333334f);
            float eased = index >= 5 ? value * (2 - value)
                : index == 1 || index == 4 ? Mathf.Sqrt(1 - (value - 1) * (value - 1))
                : value == 1 ? 1 : 1 - Mathf.Pow(2, -10 * value);
            movingParts[index].anchoredPosition = ends[index]
                + Vector2.right * ((from[index] - to[index]) * 1.5f * (1 - eased));
        }
        fadingParts[0].alpha = .2f * Ease(time / .25f);
        fadingParts[1].alpha = Ease((time - .4166667f) / .33333334f);
        fadingParts[2].alpha = Ease((time - .5f) / .33333334f);
    }

    /// <summary>Original ease5 quadratic deceleration.</summary>
    /// <param name="value">Track progress.</param>
    /// <returns>Clamped eased value.</returns>
    private static float Ease(float value)
    {
        value = Mathf.Clamp01(value);

        return value * (2 - value);
    }
}
