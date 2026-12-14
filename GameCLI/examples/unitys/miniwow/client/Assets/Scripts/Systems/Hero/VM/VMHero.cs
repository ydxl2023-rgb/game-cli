using Oathx.Widget;

/// <summary>Bindings for the hero roster and its detail overlays.</summary>
public partial class VMHero : VM
{
    /// <summary>Hero close click intention.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Hero deploy click intention.</summary>
    [Binding]
    ButtonClick deployClick;

    /// <summary>Hero pet click intention.</summary>
    [Binding]
    ButtonClick petClick;

    /// <summary>Hero filter 0click intention.</summary>
    [Binding]
    ButtonClick filter0Click;

    /// <summary>Hero filter 1click intention.</summary>
    [Binding]
    ButtonClick filter1Click;

    /// <summary>Hero filter 2click intention.</summary>
    [Binding]
    ButtonClick filter2Click;

    /// <summary>Hero filter 3click intention.</summary>
    [Binding]
    ButtonClick filter3Click;

    /// <summary>Hero filter 4click intention.</summary>
    [Binding]
    ButtonClick filter4Click;

    /// <summary>Hero filter 5click intention.</summary>
    [Binding]
    ButtonClick filter5Click;

    /// <summary>Hero previous click intention.</summary>
    [Binding]
    ButtonClick previousClick;

    /// <summary>Hero next click intention.</summary>
    [Binding]
    ButtonClick nextClick;

    /// <summary>Hero back click intention.</summary>
    [Binding]
    ButtonClick backClick;

    /// <summary>Hero attribute click intention.</summary>
    [Binding]
    ButtonClick attributeClick;

    /// <summary>Hero skill 0click intention.</summary>
    [Binding]
    ButtonClick skill0Click;

    /// <summary>Hero skill 1click intention.</summary>
    [Binding]
    ButtonClick skill1Click;

    /// <summary>Hero skill 2click intention.</summary>
    [Binding]
    ButtonClick skill2Click;

    /// <summary>Hero upgrade click intention.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Hero general click intention.</summary>
    [Binding]
    ButtonClick generalClick;

    /// <summary>Hero compose click intention.</summary>
    [Binding]
    ButtonClick composeClick;

    /// <summary>Hero equipment click intention.</summary>
    [Binding]
    ButtonClick equipmentClick;

    /// <summary>Hero skills click intention.</summary>
    [Binding]
    ButtonClick skillsClick;

    /// <summary>Hero pet detail click intention.</summary>
    [Binding]
    ButtonClick petDetailClick;

    /// <summary>Hero piece click intention.</summary>
    [Binding]
    ButtonClick pieceClick;

    /// <summary>Hero preview click intention.</summary>
    [Binding]
    ButtonClick previewClick;

    /// <summary>Hero dismiss click intention.</summary>
    [Binding]
    ButtonClick dismissClick;

    /// <summary>Hero confirm click intention.</summary>
    [Binding]
    ButtonClick confirmClick;

    /// <summary>Hero result click intention.</summary>
    [Binding]
    ButtonClick resultClick;

    /// <summary>Hero deployed title label.</summary>
    [Binding(typeof(SyncText))]
    string deployedTitle;

    /// <summary>Hero detail name label.</summary>
    [Binding(typeof(SyncText))]
    string detailName;

    /// <summary>Hero detail trade label.</summary>
    [Binding(typeof(SyncText))]
    string detailTrade;

    /// <summary>Hero detail power label.</summary>
    [Binding(typeof(SyncText))]
    string detailPower;

    /// <summary>Hero skill 0level label.</summary>
    [Binding(typeof(SyncText))]
    string skill0Level;

    /// <summary>Hero skill 1level label.</summary>
    [Binding(typeof(SyncText))]
    string skill1Level;

    /// <summary>Hero skill 2level label.</summary>
    [Binding(typeof(SyncText))]
    string skill2Level;

    /// <summary>Hero level label.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>Hero stats label.</summary>
    [Binding(typeof(SyncText))]
    string stats;

    /// <summary>Hero current star label.</summary>
    [Binding(typeof(SyncText))]
    string currentStar;

    /// <summary>Hero next star label.</summary>
    [Binding(typeof(SyncText))]
    string nextStar;

    /// <summary>Hero bonus label.</summary>
    [Binding(typeof(SyncText))]
    string bonus;

    /// <summary>Hero change label.</summary>
    [Binding(typeof(SyncText))]
    string change;

    /// <summary>Hero general text label.</summary>
    [Binding(typeof(SyncText))]
    string generalText;

    /// <summary>Hero fragments label.</summary>
    [Binding(typeof(SyncText))]
    string fragments;

    /// <summary>Hero compose count label.</summary>
    [Binding(typeof(SyncText))]
    string composeCount;

    /// <summary>Hero modal title label.</summary>
    [Binding(typeof(SyncText))]
    string modalTitle;

    /// <summary>Hero modal name label.</summary>
    [Binding(typeof(SyncText))]
    string modalName;

    /// <summary>Hero modal description label.</summary>
    [Binding(typeof(SyncText))]
    string modalDescription;

    /// <summary>Hero confirm text label.</summary>
    [Binding(typeof(SyncText))]
    string confirmText;

    /// <summary>Hero last power label.</summary>
    [Binding(typeof(SyncText))]
    string lastPower;

    /// <summary>Hero next power label.</summary>
    [Binding(typeof(SyncText))]
    string nextPower;

    /// <summary>Hero last attack label.</summary>
    [Binding(typeof(SyncText))]
    string lastAttack;

    /// <summary>Hero last armor label.</summary>
    [Binding(typeof(SyncText))]
    string lastArmor;

    /// <summary>Hero last health label.</summary>
    [Binding(typeof(SyncText))]
    string lastHealth;

    /// <summary>Hero next attack label.</summary>
    [Binding(typeof(SyncText))]
    string nextAttack;

    /// <summary>Hero next armor label.</summary>
    [Binding(typeof(SyncText))]
    string nextArmor;

    /// <summary>Hero next health label.</summary>
    [Binding(typeof(SyncText))]
    string nextHealth;

    /// <summary>Hero result skill label.</summary>
    [Binding(typeof(SyncText))]
    string resultSkill;

    /// <summary>Hero last skill level label.</summary>
    [Binding(typeof(SyncText))]
    string lastSkillLevel;

    /// <summary>Hero next skill level label.</summary>
    [Binding(typeof(SyncText))]
    string nextSkillLevel;

    /// <summary>Hero transient feedback label.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Hero background artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string background;

    /// <summary>Hero quality artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string quality;

    /// <summary>Hero body artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string body;

    /// <summary>Hero trade artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string trade;

    /// <summary>Hero skill 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string skill0;

    /// <summary>Hero skill 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string skill1;

    /// <summary>Hero skill 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string skill2;

    /// <summary>Hero chip artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string chip;

    /// <summary>Hero compose chip artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string composeChip;

    /// <summary>Hero detail star 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string detailStar0;

    /// <summary>Hero detail star 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string detailStar1;

    /// <summary>Hero detail star 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string detailStar2;

    /// <summary>Hero current 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string current0;

    /// <summary>Hero current 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string current1;

    /// <summary>Hero current 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string current2;

    /// <summary>Hero next 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string next0;

    /// <summary>Hero next 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string next1;

    /// <summary>Hero next 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string next2;

    /// <summary>Hero modal icon artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string modalIcon;

    /// <summary>Hero modal new icon artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string modalNewIcon;

    /// <summary>Hero last 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string last0;

    /// <summary>Hero last 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string last1;

    /// <summary>Hero last 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string last2;

    /// <summary>Hero after 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string after0;

    /// <summary>Hero after 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string after1;

    /// <summary>Hero after 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string after2;

    /// <summary>Hero last skill artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string lastSkill;

    /// <summary>Hero next skill artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string nextSkill;

    /// <summary>Hero roster visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool rosterVisible;

    /// <summary>Hero detail visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool detailVisible;

    /// <summary>Hero empty visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool emptyVisible;

    /// <summary>Hero filter 0visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter0Visible;

    /// <summary>Hero filter 1visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter1Visible;

    /// <summary>Hero filter 2visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter2Visible;

    /// <summary>Hero filter 3visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter3Visible;

    /// <summary>Hero filter 4visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter4Visible;

    /// <summary>Hero filter 5visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool filter5Visible;

    /// <summary>Hero body visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool bodyVisible;

    /// <summary>Hero skill 0locked state.</summary>
    [Binding(typeof(SyncVisible))]
    bool skill0Locked;

    /// <summary>Hero skill 1locked state.</summary>
    [Binding(typeof(SyncVisible))]
    bool skill1Locked;

    /// <summary>Hero skill 2locked state.</summary>
    [Binding(typeof(SyncVisible))]
    bool skill2Locked;

    /// <summary>Hero owned visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool ownedVisible;

    /// <summary>Hero upgrade visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Hero maximum visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool maximumVisible;

    /// <summary>Hero general selected state.</summary>
    [Binding(typeof(SyncVisible))]
    bool generalSelected;

    /// <summary>Hero compose visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool composeVisible;

    /// <summary>Hero modal visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool modalVisible;

    /// <summary>Hero modal icon visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool modalIconVisible;

    /// <summary>Hero modal new visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool modalNewVisible;

    /// <summary>Hero confirm visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool confirmVisible;

    /// <summary>Hero result visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool resultVisible;

    /// <summary>Hero last skill visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool lastSkillVisible;

    /// <summary>Hero next skill visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextSkillVisible;

    /// <summary>Hero power visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool powerVisible;

    /// <summary>Hero specific fill fraction.</summary>
    [Binding(typeof(SyncImageAmount))]
    float specificFill;

    /// <summary>Hero general fill fraction.</summary>
    [Binding(typeof(SyncImageAmount))]
    float generalFill;

    /// <summary>Hero compose fill fraction.</summary>
    [Binding(typeof(SyncImageAmount))]
    float composeFill;

    /// <summary>Hero deployed roster.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroCard> deployed;

    /// <summary>Hero undeployed roster.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroCard> undeployed;

    /// <summary>Displays the acquired click button binding.</summary>
    [Binding]
    ButtonClick acquiredClick;

    /// <summary>Displays the equipment go button binding.</summary>
    [Binding]
    ButtonClick equipmentGo;

    /// <summary>Displays the acquired name text binding.</summary>
    [Binding(typeof(SyncText))]
    string acquiredName;

    /// <summary>Displays the acquired trade text binding.</summary>
    [Binding(typeof(SyncText))]
    string acquiredTrade;

    /// <summary>Displays the acquired text 0 text binding.</summary>
    [Binding(typeof(SyncText))]
    string acquiredText0;

    /// <summary>Displays the acquired text 1 text binding.</summary>
    [Binding(typeof(SyncText))]
    string acquiredText1;

    /// <summary>Displays the acquired text 2 text binding.</summary>
    [Binding(typeof(SyncText))]
    string acquiredText2;

    /// <summary>Displays the acquired body sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredBody;

    /// <summary>Displays the acquired quality sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredQuality;

    /// <summary>Displays the acquired 0 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquired0;

    /// <summary>Displays the acquired 1 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquired1;

    /// <summary>Displays the acquired 2 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquired2;

    /// <summary>Displays the acquired skill 0 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredSkill0;

    /// <summary>Displays the acquired skill 1 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredSkill1;

    /// <summary>Displays the acquired skill 2 sprite binding.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredSkill2;

    /// <summary>Displays the acquired visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool acquiredVisible;

    /// <summary>Displays the equipment visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool equipmentVisible;

    /// <summary>Displays the compose disabled state.</summary>
    [Binding(typeof(SyncVisible))]
    bool composeDisabled;

    /// <summary>Displays the no change visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool noChangeVisible;

    /// <summary>Original change interaction.</summary>
    [Binding]
    ButtonClick changeClick;

    /// <summary>Original blur interaction.</summary>
    [Binding]
    ButtonClick blurClick;

    /// <summary>Original modal skill interaction.</summary>
    [Binding]
    ButtonClick modalSkillClick;

    /// <summary>Original modal new interaction.</summary>
    [Binding]
    ButtonClick modalNewClick;

    /// <summary>Original last skill interaction.</summary>
    [Binding]
    ButtonClick lastSkillClick;

    /// <summary>Original next skill interaction.</summary>
    [Binding]
    ButtonClick nextSkillClick;

    /// <summary>Original acquired skill 0 interaction.</summary>
    [Binding]
    ButtonClick acquiredSkill0Click;

    /// <summary>Original acquired skill 1 interaction.</summary>
    [Binding]
    ButtonClick acquiredSkill1Click;

    /// <summary>Original acquired skill 2 interaction.</summary>
    [Binding]
    ButtonClick acquiredSkill2Click;

    /// <summary>Original bubble dismiss interaction.</summary>
    [Binding]
    ButtonClick bubbleDismissClick;

    /// <summary>Original stats dismiss interaction.</summary>
    [Binding]
    ButtonClick statsDismissClick;

    /// <summary>Original bubble name caption.</summary>
    [Binding(typeof(SyncText))]
    string bubbleName;

    /// <summary>Original bubble level caption.</summary>
    [Binding(typeof(SyncText))]
    string bubbleLevel;

    /// <summary>Original bubble description caption.</summary>
    [Binding(typeof(SyncText))]
    string bubbleDescription;

    /// <summary>Original bubble next caption.</summary>
    [Binding(typeof(SyncText))]
    string bubbleNext;

    /// <summary>Original stat description caption.</summary>
    [Binding(typeof(SyncText))]
    string statDescription;

    /// <summary>Original stat owner caption.</summary>
    [Binding(typeof(SyncText))]
    string statOwner;

    /// <summary>Original change visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool changeVisible;

    /// <summary>Original bubble visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool bubbleVisible;

    /// <summary>Original skill bubble visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillBubbleVisible;

    /// <summary>Original stat bubble visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statBubbleVisible;

    /// <summary>Original stats visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statsVisible;

    /// <summary>Original acquired body visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool acquiredBodyVisible;

    /// <summary>Original change image.</summary>
    [Binding(typeof(SyncSprite))]
    string changeIcon;

    /// <summary>Original bubble image.</summary>
    [Binding(typeof(SyncSprite))]
    string bubbleIcon;

    /// <summary>Original acquired trade image.</summary>
    [Binding(typeof(SyncSprite))]
    string acquiredTradeIcon;

    /// <summary>Original stat list rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroStat> statList;

    /// <summary>Original linked language explanation.</summary>
    [Binding(typeof(SyncText))]
    string linkDescription;

    /// <summary>Nested explanation visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool linkVisible;

    /// <summary>Returns to the skill information underneath the explanation.</summary>
    [Binding]
    ButtonClick linkDismissClick;

    /// <summary>Actual earned experience interval or maximum-level caption.</summary>
    [Binding(typeof(SyncText))]
    string experience;

    /// <summary>Current threshold progress, capped visually without discarding earned experience.</summary>
    [Binding(typeof(SyncImageAmount))]
    float experienceFill;

    /// <summary>Explicit temporary prerequisite blocking the next earned level.</summary>
    [Binding(typeof(SyncText))]
    string experienceGate;

    /// <summary>Equipment open strength.</summary>
    [Binding]
    ButtonClick openStrength;

    /// <summary>Equipment close strength.</summary>
    [Binding]
    ButtonClick closeStrength;

    /// <summary>Equipment blur strength.</summary>
    [Binding]
    ButtonClick blurStrength;

    /// <summary>Equipment confirm strength.</summary>
    [Binding]
    ButtonClick confirmStrength;

    /// <summary>Equipment equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool equipmentPage;

    /// <summary>Equipment strength page.</summary>
    [Binding(typeof(SyncVisible))]
    bool strengthPage;

    /// <summary>Equipment growth page.</summary>
    [Binding(typeof(SyncVisible))]
    bool growthPage;

    /// <summary>Original upgrade controls under the owned hero footer.</summary>
    [Binding(typeof(SyncVisible))]
    bool ownedGrowth;

    /// <summary>Equipment gear empty.</summary>
    [Binding(typeof(SyncVisible))]
    bool gearEmpty;

    /// <summary>Equipment gear details.</summary>
    [Binding(typeof(SyncVisible))]
    bool gearDetails;

    /// <summary>Equipment enhancement available.</summary>
    [Binding(typeof(SyncVisible))]
    bool enhancementAvailable;

    /// <summary>Equipment enhancement requirement.</summary>
    [Binding(typeof(SyncVisible))]
    bool enhancementRequirement;

    /// <summary>Equipment enhancement gate.</summary>
    [Binding(typeof(SyncVisible))]
    bool enhancementGate;

    /// <summary>Equipment strength preview.</summary>
    [Binding(typeof(SyncVisible))]
    bool strengthPreview;

    /// <summary>Equipment strength max.</summary>
    [Binding(typeof(SyncVisible))]
    bool strengthMax;

    /// <summary>Equipment gear name.</summary>
    [Binding(typeof(SyncText))]
    string gearName;

    /// <summary>Equipment strength name.</summary>
    [Binding(typeof(SyncText))]
    string strengthName;

    /// <summary>Equipment strength current.</summary>
    [Binding(typeof(SyncText))]
    string strengthCurrent;

    /// <summary>Equipment strength next.</summary>
    [Binding(typeof(SyncText))]
    string strengthNext;

    /// <summary>Equipment strength label.</summary>
    [Binding(typeof(SyncText))]
    string strengthLabel;

    /// <summary>Equipment gear slots.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMHeroGear> gearSlots;

    /// <summary>Equipment strength slots.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMHeroGear> strengthSlots;

    /// <summary>Equipment gear rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroGearStat> gearRows;

    /// <summary>Equipment strength rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroGearStat> strengthRows;

    /// <summary>Equipment strength costs.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHeroGearCost> strengthCosts;

    /// <summary>Equipment close ingredient.</summary>
    [Binding]
    ButtonClick closeIngredient;

    /// <summary>Equipment primary source.</summary>
    [Binding]
    ButtonClick primarySource;

    /// <summary>Equipment secondary source.</summary>
    [Binding]
    ButtonClick secondarySource;

    /// <summary>Equipment ingredient name.</summary>
    [Binding(typeof(SyncText))]
    string ingredientName;

    /// <summary>Equipment ingredient count.</summary>
    [Binding(typeof(SyncText))]
    string ingredientCount;

    /// <summary>Equipment ingredient tier.</summary>
    [Binding(typeof(SyncText))]
    string ingredientTier;

    /// <summary>Equipment ingredient description.</summary>
    [Binding(typeof(SyncText))]
    string ingredientDescription;

    /// <summary>Equipment primary source text.</summary>
    [Binding(typeof(SyncText))]
    string primarySourceText;

    /// <summary>Equipment secondary source text.</summary>
    [Binding(typeof(SyncText))]
    string secondarySourceText;

    /// <summary>Equipment ingredient visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool ingredientVisible;

    /// <summary>Equipment extra source visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool extraSourceVisible;

    /// <summary>Equipment ingredient frame.</summary>
    [Binding(typeof(SyncSprite))]
    string ingredientFrame;

    /// <summary>Equipment ingredient icon.</summary>
    [Binding(typeof(SyncSprite))]
    string ingredientIcon;
}
