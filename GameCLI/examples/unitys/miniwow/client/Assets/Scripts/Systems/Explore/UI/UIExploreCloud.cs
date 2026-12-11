using System;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;

/// <summary>Requests release of the completed original cloud overlay.</summary>
public sealed class ReqExploreCloudClose : UIRequestEvent { }

/// <summary>Original cloud transition animation.</summary>
public static class ExploreCloudAnimationNames
{
    /// <summary>Original in-out cloud sweep.</summary>
    public const string sweep = "in_out";
}

/// <summary>Owns only the original cloud animation and its one-second covered-map handoff.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreCloud.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIExploreCloud : UIWidget<VMExploreCloud>
{
    /// <summary>Original e_tansuo_yun_1 source skeleton.</summary>
    [SerializeField]
    private SkeletonGraphic clouds;

    /// <summary>Actual covered-map callback, consumed once rather than retained after switching.</summary>
    private Action covered;

    /// <summary>Source transition presentation clock.</summary>
    private float elapsed;

    /// <summary>Begins the original animation without modifying selected-area business data.</summary>
    /// <param name="switchMap">Presentation handoff while the source clouds cover the screen.</param>
    public void Begin(Action switchMap)
    {
        if (!vm)
            return;

        elapsed = 0;
        covered = switchMap;
        vm.Visible = true;
        clouds.Initialize(true);
        clouds.UnscaledTime = true;
        clouds.AnimationState.SetAnimation(0, ExploreCloudAnimationNames.sweep, false);
    }

    /// <summary>Advances the original one-second handoff and 1.667-second uncover interval.</summary>
    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= 1 && covered != null)
        {
            var callback = covered;
            covered = null;
            callback();
        }
        if (elapsed >= 2.667f)
            Send<ReqExploreCloudClose>(null);
    }
}
