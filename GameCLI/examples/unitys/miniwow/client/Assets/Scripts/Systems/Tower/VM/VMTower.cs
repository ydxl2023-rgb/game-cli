using Oathx.Widget;

/// <summary>Bound controls and dynamic labels for the original tower pages.</summary>
public partial class VMTower : VM
{
    /// <summary>One entry for each committed seal, including duplicates.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMStatueItem> sweptSeals;

    /// <summary>Handle the Exit control.</summary>
    [Binding]
    ButtonClick exitClick;

    /// <summary>Handle the Keys control.</summary>
    [Binding]
    ButtonClick keysClick;

    /// <summary>Handle the Help control.</summary>
    [Binding]
    ButtonClick helpClick;

    /// <summary>Handle the Ranking control.</summary>
    [Binding]
    ButtonClick rankingClick;

    /// <summary>Handle the Challenge control.</summary>
    [Binding]
    ButtonClick challengeClick;

    /// <summary>Handle the EmptyTeam control.</summary>
    [Binding]
    ButtonClick emptyTeamClick;

    /// <summary>Handle the Sweep control.</summary>
    [Binding]
    ButtonClick sweepClick;

    /// <summary>Handle the Details control.</summary>
    [Binding]
    ButtonClick detailsClick;

    /// <summary>Handle the CloseInfo control.</summary>
    [Binding]
    ButtonClick closeInfoClick;

    /// <summary>Handle the CloseDetails control.</summary>
    [Binding]
    ButtonClick closeDetailsClick;

    /// <summary>Handle the CloseKeys control.</summary>
    [Binding]
    ButtonClick closeKeysClick;

    /// <summary>Handle the Purchase control.</summary>
    [Binding]
    ButtonClick purchaseClick;

    /// <summary>Handle the CloseTeam control.</summary>
    [Binding]
    ButtonClick closeTeamClick;

    /// <summary>Handle the Quick control.</summary>
    [Binding]
    ButtonClick quickClick;

    /// <summary>Handle the Start control.</summary>
    [Binding]
    ButtonClick startClick;

    /// <summary>Handle the CloseSweep control.</summary>
    [Binding]
    ButtonClick closeSweepClick;

    /// <summary>Handle the Less control.</summary>
    [Binding]
    ButtonClick lessClick;

    /// <summary>Handle the More control.</summary>
    [Binding]
    ButtonClick moreClick;

    /// <summary>Handle the ConfirmSweep control.</summary>
    [Binding]
    ButtonClick confirmSweepClick;

    /// <summary>Handle the Skip control.</summary>
    [Binding]
    ButtonClick skipClick;

    /// <summary>Handle the Return control.</summary>
    [Binding]
    ButtonClick returnClick;

    /// <summary>Handle the Adjust control.</summary>
    [Binding]
    ButtonClick adjustClick;

    /// <summary>Handle the Continue control.</summary>
    [Binding]
    ButtonClick continueClick;

    /// <summary>Handle the Inspect control.</summary>
    [Binding]
    ButtonClick inspectClick;

    /// <summary>Handle the CloseStats control.</summary>
    [Binding]
    ButtonClick closeStatsClick;

    /// <summary>Handle the CloseDrops control.</summary>
    [Binding]
    ButtonClick closeDropsClick;

    /// <summary>Project the FloorLabel value.</summary>
    [Binding(typeof(SyncText))]
    string floorLabel;

    /// <summary>Project the LastFloor value.</summary>
    [Binding(typeof(SyncText))]
    string lastFloor;

    /// <summary>Project the GuardPower value.</summary>
    [Binding(typeof(SyncText))]
    string guardPower;

    /// <summary>Project the KeyCount value.</summary>
    [Binding(typeof(SyncText))]
    string keyCount;

    /// <summary>Project the NextDrop value.</summary>
    [Binding(typeof(SyncText))]
    string nextDrop;

    /// <summary>Project the DetailTitle value.</summary>
    [Binding(typeof(SyncText))]
    string detailTitle;

    /// <summary>Project the TeamTitle value.</summary>
    [Binding(typeof(SyncText))]
    string teamTitle;

    /// <summary>Project the QuickLabel value.</summary>
    [Binding(typeof(SyncText))]
    string quickLabel;

    /// <summary>Project the AttackPower value.</summary>
    [Binding(typeof(SyncText))]
    string attackPower;

    /// <summary>Project the DefensePower value.</summary>
    [Binding(typeof(SyncText))]
    string defensePower;

    /// <summary>Project the KeyRecovery value.</summary>
    [Binding(typeof(SyncText))]
    string keyRecovery;

    /// <summary>Project the BuyLeft value.</summary>
    [Binding(typeof(SyncText))]
    string buyLeft;

    /// <summary>Project the SweepAmount value.</summary>
    [Binding(typeof(SyncText))]
    string sweepAmount;

    /// <summary>Project the BattleLayer value.</summary>
    [Binding(typeof(SyncText))]
    string battleLayer;

    /// <summary>Project the Rounds value.</summary>
    [Binding(typeof(SyncText))]
    string rounds;

    /// <summary>Original localized tower rules.</summary>
    [Binding(typeof(SyncText))]
    string guideText;

    /// <summary>Same HeroMainCom template used by the trial roster.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaHero> roster;
}
