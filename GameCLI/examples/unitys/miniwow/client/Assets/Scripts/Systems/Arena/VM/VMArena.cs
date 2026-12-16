using Oathx.Widget;

/// <summary>Display bindings for the Arena view.</summary>
public partial class VMArena : VM
{
    /// <summary>Arena trial exit action.</summary>
    [Binding]
    ButtonClick trialExitClick;

    /// <summary>Arena enter action.</summary>
    [Binding]
    ButtonClick enterClick;

    /// <summary>Arena rank exit action.</summary>
    [Binding]
    ButtonClick rankExitClick;

    /// <summary>Arena challenge action.</summary>
    [Binding]
    ButtonClick challengeClick;

    /// <summary>Arena defense action.</summary>
    [Binding]
    ButtonClick defenseClick;

    /// <summary>Arena reward action.</summary>
    [Binding]
    ButtonClick rewardClick;

    /// <summary>Arena history action.</summary>
    [Binding]
    ButtonClick historyClick;

    /// <summary>Arena shop action.</summary>
    [Binding]
    ButtonClick shopClick;

    /// <summary>Arena challenge exit action.</summary>
    [Binding]
    ButtonClick challengeExitClick;

    /// <summary>Arena buy open action.</summary>
    [Binding]
    ButtonClick buyOpenClick;

    /// <summary>Arena refresh action.</summary>
    [Binding]
    ButtonClick refreshClick;

    /// <summary>Arena buy exit action.</summary>
    [Binding]
    ButtonClick buyExitClick;

    /// <summary>Arena buy confirm action.</summary>
    [Binding]
    ButtonClick buyConfirmClick;

    /// <summary>Arena attack exit action.</summary>
    [Binding]
    ButtonClick attackExitClick;

    /// <summary>Arena defend exit action.</summary>
    [Binding]
    ButtonClick defendExitClick;

    /// <summary>Arena attack confirm action.</summary>
    [Binding]
    ButtonClick attackConfirmClick;

    /// <summary>Arena defend confirm action.</summary>
    [Binding]
    ButtonClick defendConfirmClick;

    /// <summary>Arena attack clear action.</summary>
    [Binding]
    ButtonClick attackClearClick;

    /// <summary>Arena defend clear action.</summary>
    [Binding]
    ButtonClick defendClearClick;

    /// <summary>Arena skip action.</summary>
    [Binding]
    ButtonClick skipClick;

    /// <summary>Arena speed action.</summary>
    [Binding]
    ButtonClick speedClick;

    /// <summary>Arena result exit action.</summary>
    [Binding]
    ButtonClick resultExitClick;

    /// <summary>Arena statistic action.</summary>
    [Binding]
    ButtonClick statisticClick;

    /// <summary>Arena history exit action.</summary>
    [Binding]
    ButtonClick historyExitClick;

    /// <summary>Arena records exit action.</summary>
    [Binding]
    ButtonClick recordsExitClick;

    /// <summary>Arena stats exit action.</summary>
    [Binding]
    ButtonClick statsExitClick;

    /// <summary>Arena rewards exit action.</summary>
    [Binding]
    ButtonClick rewardsExitClick;

    /// <summary>Arena shop exit action.</summary>
    [Binding]
    ButtonClick shopExitClick;

    /// <summary>Arena exchange exit action.</summary>
    [Binding]
    ButtonClick exchangeExitClick;

    /// <summary>Arena plus action.</summary>
    [Binding]
    ButtonClick plusClick;

    /// <summary>Arena minus action.</summary>
    [Binding]
    ButtonClick minusClick;

    /// <summary>Arena exchange confirm action.</summary>
    [Binding]
    ButtonClick exchangeConfirmClick;

    /// <summary>Arena bubble exit action.</summary>
    [Binding]
    ButtonClick bubbleExitClick;

    /// <summary>Arena trial summary label.</summary>
    [Binding(typeof(SyncText))]
    string trialSummary;

    /// <summary>Arena personal rank label.</summary>
    [Binding(typeof(SyncText))]
    string personalRank;

    /// <summary>Arena personal power label.</summary>
    [Binding(typeof(SyncText))]
    string personalPower;

    /// <summary>Arena personal points label.</summary>
    [Binding(typeof(SyncText))]
    string personalPoints;

    /// <summary>Arena ticket count label.</summary>
    [Binding(typeof(SyncText))]
    string ticketCount;

    /// <summary>Arena refresh cost label.</summary>
    [Binding(typeof(SyncText))]
    string refreshCost;

    /// <summary>Arena purchase cost label.</summary>
    [Binding(typeof(SyncText))]
    string purchaseCost;

    /// <summary>Arena purchase left label.</summary>
    [Binding(typeof(SyncText))]
    string purchaseLeft;

    /// <summary>Arena purchase prompt label.</summary>
    [Binding(typeof(SyncText))]
    string purchasePrompt;

    /// <summary>Arena attack power label.</summary>
    [Binding(typeof(SyncText))]
    string attackPower;

    /// <summary>Arena defend power label.</summary>
    [Binding(typeof(SyncText))]
    string defendPower;

    /// <summary>Arena opponent name label.</summary>
    [Binding(typeof(SyncText))]
    string opponentName;

    /// <summary>Arena opponent power label.</summary>
    [Binding(typeof(SyncText))]
    string opponentPower;

    /// <summary>Arena round text label.</summary>
    [Binding(typeof(SyncText))]
    string roundText;

    /// <summary>Arena battle opponent label.</summary>
    [Binding(typeof(SyncText))]
    string battleOpponent;

    /// <summary>Arena result opponent label.</summary>
    [Binding(typeof(SyncText))]
    string resultOpponent;

    /// <summary>Arena result points label.</summary>
    [Binding(typeof(SyncText))]
    string resultPoints;

    /// <summary>Arena enemy points label.</summary>
    [Binding(typeof(SyncText))]
    string enemyPoints;

    /// <summary>Arena result rank label.</summary>
    [Binding(typeof(SyncText))]
    string resultRank;

    /// <summary>Arena history rank label.</summary>
    [Binding(typeof(SyncText))]
    string historyRank;

    /// <summary>Arena shop balance label.</summary>
    [Binding(typeof(SyncText))]
    string shopBalance;

    /// <summary>Arena reward time label.</summary>
    [Binding(typeof(SyncText))]
    string rewardTime;

    /// <summary>Arena goods name label.</summary>
    [Binding(typeof(SyncText))]
    string goodsName;

    /// <summary>Arena goods desc label.</summary>
    [Binding(typeof(SyncText))]
    string goodsDesc;

    /// <summary>Arena goods amount label.</summary>
    [Binding(typeof(SyncText))]
    string goodsAmount;

    /// <summary>Arena goods price label.</summary>
    [Binding(typeof(SyncText))]
    string goodsPrice;

    /// <summary>Arena standings rows.</summary>
    [Binding(typeof(SyncFancyView))]
    VList<VMArenaRank> standings;

    /// <summary>Arena records rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaRecord> records;

    /// <summary>Arena attack roster rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaHero> attackRoster;

    /// <summary>Arena defense roster rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaHero> defenseRoster;

    /// <summary>Trial entry for the unlocked tower.</summary>
    [Binding]
    ButtonClick towerEnterClick;

    /// <summary>Current layer or final completion label.</summary>
    [Binding(typeof(SyncText))]
    string towerSummary;

    /// <summary>Live tower key balance.</summary>
    [Binding(typeof(SyncText))]
    string towerKeys;
}
