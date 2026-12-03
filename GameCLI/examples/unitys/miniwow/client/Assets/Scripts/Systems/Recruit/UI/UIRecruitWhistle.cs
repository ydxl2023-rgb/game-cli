using Oathx.Widget;
using UnityEngine;

/// <summary>Owns the recovered type-two whistle presentation without replaying the first-chapter movie.</summary>
[Config("Assets/Data/Widgets/Recruit/UIRecruitWhistle.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIRecruitWhistle : UIWidget<VMRecruitWhistle>
{
    /// <summary>Authored original effect surface with the recovered idle and fracture branches.</summary>
    [SerializeField]
    private RecruitWhistleView presentation;

    /// <summary>Sends the actual owned presentation completion through the normal Widget sender.</summary>
    public void CompletePresentation()
    {
        Send(new ReqRecruitMovieFinished());
    }

    /// <summary>Connects the original full-screen click to its owned animation.</summary>
    /// <returns>Whether binding completed.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.FractureClick = button => presentation.Fracture();

        return true;
    }

}
