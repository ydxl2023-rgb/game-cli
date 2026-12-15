using Oathx.Widget;

/// <summary>Bindings for the original normal-call page and its durable result.</summary>
public partial class VMRecruitCall : VM
{
    /// <summary>One source-configured normal call.</summary>
    [Binding]
    ButtonClick drawClick;

    /// <summary>Return without altering a committed result.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Close the already committed result.</summary>
    [Binding]
    ButtonClick resultCloseClick;

    /// <summary>Current whistle inventory.</summary>
    [Binding(typeof(SyncText))]
    string whistles;

    /// <summary>Current premium currency inventory.</summary>
    [Binding(typeof(SyncText))]
    string diamonds;

    /// <summary>Source-configured single-call cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Source name of the first candidate.</summary>
    [Binding(typeof(SyncText))]
    string firstName;

    /// <summary>Source name of the second candidate.</summary>
    [Binding(typeof(SyncText))]
    string secondName;

    /// <summary>Source name of the third candidate.</summary>
    [Binding(typeof(SyncText))]
    string thirdName;

    /// <summary>Source name of the committed result.</summary>
    [Binding(typeof(SyncText))]
    string resultName;

    /// <summary>Original body illustration for the actual recruited hero.</summary>
    [Binding(typeof(SyncSprite))]
    string resultPortrait;

    /// <summary>Business rejection without an invented outcome.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Whether the normal-call page is visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool callVisible;

    /// <summary>Whether an already committed result is being presented.</summary>
    [Binding(typeof(SyncVisible))]
    bool resultVisible;

    /// <summary>Source multiplication mode outside this chapter's first-call rule.</summary>
    [Binding]
    ButtonClick multipleClick;

    /// <summary>Source level information outside the implemented first-call rule.</summary>
    [Binding]
    ButtonClick levelClick;

    /// <summary>Source normal-call information entrance.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Actual owned hero fragments against the source first-star requirement.</summary>
    [Binding(typeof(SyncText))]
    string resultPieces;

    /// <summary>Actual source fragment progress, independent of result acknowledgement.</summary>
    [Binding(typeof(SyncImageAmount))]
    float resultProgress;

    /// <summary>Whether the source candidate-light reveal owns the page.</summary>
    [Binding(typeof(SyncVisible))]
    bool callingVisible;

    /// <summary>Reveals the already saved result without another economic operation.</summary>
    [Binding]
    ButtonClick callingSkipClick;

    /// <summary>Actual tracked task projected through the existing task text format.</summary>
    [Binding(typeof(SyncText))]
    string taskText;

    /// <summary>Fragments awarded by this exact result, separate from current chip inventory.</summary>
    [Binding(typeof(SyncText))]
    string resultFragmentText;

    /// <summary>Original icon for the selected result hero's actual fragment item.</summary>
    [Binding(typeof(SyncSprite))]
    string resultPieceIcon;

    /// <summary>Original profession badge for the actual result hero.</summary>
    [Binding(typeof(SyncSprite))]
    string resultTradeIcon;

    /// <summary>Current effective chance of the first source candidate.</summary>
    [Binding(typeof(SyncText))]
    string firstProbability;

    /// <summary>Current effective chance of the second source candidate.</summary>
    [Binding(typeof(SyncText))]
    string secondProbability;

    /// <summary>Current effective chance of the third source candidate.</summary>
    [Binding(typeof(SyncText))]
    string thirdProbability;

    /// <summary>Whether the first candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstUnavailableVisible;

    /// <summary>Whether the second candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondUnavailableVisible;

    /// <summary>Whether the third candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdUnavailableVisible;

    /// <summary>Recruitment againClick presentation binding.</summary>
    [Binding]
    ButtonClick againClick;

    /// <summary>Recruitment changeClick presentation binding.</summary>
    [Binding]
    ButtonClick changeClick;

    /// <summary>Recruitment refreshClick presentation binding.</summary>
    [Binding]
    ButtonClick refreshClick;

    /// <summary>Recruitment freeRefreshClick presentation binding.</summary>
    [Binding]
    ButtonClick freeRefreshClick;

    /// <summary>Recruitment paidRefreshClick presentation binding.</summary>
    [Binding]
    ButtonClick paidRefreshClick;

    /// <summary>Recruitment popupCloseClick presentation binding.</summary>
    [Binding]
    ButtonClick popupCloseClick;

    /// <summary>Recruitment abandonConfirmClick presentation binding.</summary>
    [Binding]
    ButtonClick abandonConfirmClick;

    /// <summary>Recruitment levelText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string levelText;

    /// <summary>Recruitment experienceText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string experienceText;

    /// <summary>Recruitment expireText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string expireText;

    /// <summary>Recruitment multipleText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string multipleText;

    /// <summary>Recruitment againCost presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string againCost;

    /// <summary>Recruitment originalCost presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string originalCost;

    /// <summary>Recruitment freeRefreshText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string freeRefreshText;

    /// <summary>Recruitment paidRefreshCost presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string paidRefreshCost;

    /// <summary>Recruitment levelCurrent presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string levelCurrent;

    /// <summary>Recruitment levelNext presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string levelNext;

    /// <summary>Recruitment infoTitle presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string infoTitle;

    /// <summary>Recruitment infoDescription presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string infoDescription;

    /// <summary>Recruitment levelUpText presentation binding.</summary>
    [Binding(typeof(SyncText))]
    string levelUpText;

    /// <summary>Recruitment firstPortrait presentation binding.</summary>
    [Binding(typeof(SyncSprite))]
    string firstPortrait;

    /// <summary>Recruitment secondPortrait presentation binding.</summary>
    [Binding(typeof(SyncSprite))]
    string secondPortrait;

    /// <summary>Recruitment thirdPortrait presentation binding.</summary>
    [Binding(typeof(SyncSprite))]
    string thirdPortrait;

    /// <summary>Recruitment firstDrawVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstDrawVisible;

    /// <summary>Recruitment againDrawVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool againDrawVisible;

    /// <summary>Recruitment changeVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool changeVisible;

    /// <summary>Recruitment multipleVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool multipleVisible;

    /// <summary>Recruitment refreshVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool refreshVisible;

    /// <summary>Recruitment refreshPopupVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool refreshPopupVisible;

    /// <summary>Recruitment levelPopupVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool levelPopupVisible;

    /// <summary>Recruitment infoPopupVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool infoPopupVisible;

    /// <summary>Recruitment abandonPopupVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool abandonPopupVisible;

    /// <summary>Recruitment levelUpPopupVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool levelUpPopupVisible;

    /// <summary>Recruitment firstCandidateVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstCandidateVisible;

    /// <summary>Recruitment secondCandidateVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondCandidateVisible;

    /// <summary>Recruitment thirdCandidateVisible presentation binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdCandidateVisible;

    /// <summary>Recruitment experienceProgress presentation binding.</summary>
    [Binding(typeof(SyncImageAmount))]
    float experienceProgress;

    /// <summary>Recruitment levelRows presentation binding.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMRecruitLevelRow> levelRows;

    /// <summary>Recruitment levelUpRows presentation binding.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMRecruitLevelRow> levelUpRows;

    /// <summary>Actual first candidate profession badge.</summary>
    [Binding(typeof(SyncSprite))]
    string firstTradeIcon;

    /// <summary>Actual second candidate profession badge.</summary>
    [Binding(typeof(SyncSprite))]
    string secondTradeIcon;

    /// <summary>Actual third candidate profession badge.</summary>
    [Binding(typeof(SyncSprite))]
    string thirdTradeIcon;

    /// <summary>Original triple-value marker on the candidate cards.</summary>
    [Binding(typeof(SyncVisible))]
    bool candidateMultipleVisible;

    /// <summary>Original daily abandon-warning preference checkbox.</summary>
    [Binding]
    ButtonClick abandonWarningClick;

    /// <summary>Actual pending checkbox selection before confirmation.</summary>
    [Binding(typeof(SyncVisible))]
    bool abandonWarningSelected;

    /// <summary>Inspects the first displayed candidate.</summary>
    [Binding]
    ButtonClick firstCandidateClick;

    /// <summary>Inspects the second displayed candidate.</summary>
    [Binding]
    ButtonClick secondCandidateClick;

    /// <summary>Inspects the third displayed candidate.</summary>
    [Binding]
    ButtonClick thirdCandidateClick;

    /// <summary>Closes the preview without dismissing the recruitment page.</summary>
    [Binding]
    ButtonClick candidatePreviewCloseClick;

    /// <summary>Full-screen input ownership while inspecting one candidate.</summary>
    [Binding(typeof(SyncVisible))]
    bool candidatePreviewVisible;

    /// <summary>Loaded read-only candidate details.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroVisible;

    /// <summary>Projected hero portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string previewHero;

    /// <summary>Original portrait quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string heroFrame;

    /// <summary>Hero profession icon.</summary>
    [Binding(typeof(SyncSprite))]
    string heroTrade;

    /// <summary>Hero character name.</summary>
    [Binding(typeof(SyncText))]
    string heroName;

    /// <summary>Source maximum attack.</summary>
    [Binding(typeof(SyncText))]
    string heroAttack;

    /// <summary>Source maximum armor.</summary>
    [Binding(typeof(SyncText))]
    string heroArmor;

    /// <summary>Source maximum health.</summary>
    [Binding(typeof(SyncText))]
    string heroLife;

    /// <summary>Maximum-star skill image in slot 0.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill0;

    /// <summary>Maximum-star skill level in slot 0.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel0;

    /// <summary>Maximum-star skill image in slot 1.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill1;

    /// <summary>Maximum-star skill level in slot 1.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel1;

    /// <summary>Maximum-star skill image in slot 2.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill2;

    /// <summary>Maximum-star skill level in slot 2.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel2;

    /// <summary>Opens the original skill in candidate slot 0.</summary>
    [Binding]
    ButtonClick previewSkill0Click;

    /// <summary>Opens the original skill in candidate slot 1.</summary>
    [Binding]
    ButtonClick previewSkill1Click;

    /// <summary>Opens the original skill in candidate slot 2.</summary>
    [Binding]
    ButtonClick previewSkill2Click;

    /// <summary>Returns to the open candidate without changing the pool.</summary>
    [Binding]
    ButtonClick bubbleDismissClick;

    /// <summary>Returns to the same skill and scroll positions.</summary>
    [Binding]
    ButtonClick linkDismissClick;

    /// <summary>Owns input above the candidate while a skill is shown.</summary>
    [Binding(typeof(SyncVisible))]
    bool bubbleVisible;

    /// <summary>Name of the selected maximum-star version.</summary>
    [Binding(typeof(SyncText))]
    string bubbleName;

    /// <summary>Original skill image.</summary>
    [Binding(typeof(SyncSprite))]
    string bubbleIcon;

    /// <summary>Localized version caption.</summary>
    [Binding(typeof(SyncText))]
    string bubbleLevel;

    /// <summary>Initial skill effect and its actual unlock gate.</summary>
    [Binding(typeof(SyncText))]
    string bubbleDescription;

    /// <summary>Ordered later effects of the same skill.</summary>
    [Binding(typeof(SyncText))]
    string bubbleNext;

    /// <summary>Owns input above the skill description.</summary>
    [Binding(typeof(SyncVisible))]
    bool linkVisible;

    /// <summary>Original explanation of the tapped word.</summary>
    [Binding(typeof(SyncText))]
    string linkDescription;
}
