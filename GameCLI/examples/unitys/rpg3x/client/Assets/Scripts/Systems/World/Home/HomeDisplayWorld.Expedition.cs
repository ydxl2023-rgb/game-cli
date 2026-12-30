using System;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Party selection and remaining enemies on the Home HUD.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Village actors share a parent separate from the expedition joystick.</summary>
    internal GameObject actorRoot
    {
        get { return root; }
    }

    /// <summary>Selection or retreat controls for the current visit.</summary>
    private GameObject formation;
    private Texture2D overview;
    private string overviewPath;

    /// <summary>Keep progress separate from clickable actions.</summary>
    private Text encounterStatus;
    private Button retreatButton;
    private Button marchButton;

    /// <summary>One shared action for all nearby chapter plants.</summary>
    private Button plantButton;

    /// <summary>Plant shown when the player pressed the button.</summary>
    private LevelPlant plantTarget;

    /// <summary>Pressed target consumed at the next level update.</summary>
    private LevelPlant plantClick;

    /// <summary>Keep short pickup feedback separate from the encounter counter.</summary>
    private Text plantFeedback;
    private int roomNumber;
    private bool trialRun;
    private Transform villageHud;
    private UIWorldTime villageTime;
    private UIHome partyHud;

    /// <summary>Last enemy count rendered.</summary>
    private int remaining;

    /// <summary>Whether the visit occupies the facility prompt.</summary>
    public bool formationOpen
    {
        get { return formation; }
    }

    /// <summary>Task supplying the current chapter and team rules.</summary>
    internal int formationTask { get; private set; }

    /// <summary>Show the chapter map and eligible companions.</summary>
    internal void ShowFormation(MasterEntity master, int mission, HeroEntity[] heroes,
        Func<int, int[], bool> depart)
    {
        CloseFormation();
        UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud);
        FrameRateDisplay.settlementVisible = true;
        formationTask = mission;
        formation = hud.CreateNpcVisit("Expedition", "关卡远征", CloseFormation, string.Empty);
        if (UISystem.GetSingleton().TryGetWidget(out villageTime))
            villageTime.gameObject.SetActive(false);

        int chapter = TaskParameters.Definition(mission).levelChapter;
        var route = LevelRoute.Load(chapter);
        string path = route.thumbnail == null ? LevelGround.TexturePath(chapter) : LevelGround.OverviewPath(chapter);
        var panel = formation;

        void Show(Texture2D image)
        {
            new UILevelExpedition(hud, panel, master, mission, heroes, tradeRoute.businesses,
                route, image, depart, CloseFormation);
        }

        if (overview && path == overviewPath)
            Show(overview);
        else
        {
            var group = panel.AddComponent<CanvasGroup>();
            group.alpha = 0;
            Oathx.Bundle.Assets.XRes.LoadAsync<Texture2D>(path, asset =>
            {
                if (panel && panel == formation)
                {
                    overview = (Texture2D)asset;
                    overviewPath = path;
                    Show(overview);
                    group.alpha = 1;
                }
            });
        }
    }

    /// <summary>Replace the party selector with one compact retreat control.</summary>
    /// <param name="count">Initial guard count.</param>
    /// <param name="retreat">Leave without claiming the task.</param>
    public void ShowRetreat(int count, int number, Action retreat, Action march, bool trial)
    {
        CloseFormation();
        formation = CreateVisit("ExpeditionCombat", 0.91f);
        retreatButton = VisitButton(formation, "Retreat", new Vector2(-365, 0), "Dismiss");
        var advance = VisitButton(formation, "March", new Vector2(365, 0), "Expedition");
        marchButton = advance;
        ActionLabel(advance).text = "前往";
        advance.gameObject.SetActive(false);
        plantButton = VisitButton(formation, "Gather", Vector2.zero, "GatherHerb");
        plantButton.onClick.AddListener(() => plantClick = plantTarget);
        plantButton.gameObject.SetActive(false);
        roomNumber = number;
        trialRun = trial;
        ActionLabel(retreatButton).text = "返村";
        encounterStatus = UnityEngine.Object.Instantiate(ActionLabel(retreatButton), formation.transform, false);
        encounterStatus.name = "EncounterStatus";
        encounterStatus.rectTransform.anchorMin = encounterStatus.rectTransform.anchorMax = Vector2.one * .5f;
        encounterStatus.rectTransform.anchoredPosition = Vector2.zero;
        encounterStatus.rectTransform.sizeDelta = new Vector2(470, 120);
        encounterStatus.alignment = TextAnchor.MiddleCenter;
        encounterStatus.resizeTextForBestFit = true;
        encounterStatus.resizeTextMinSize = 22;
        encounterStatus.resizeTextMaxSize = 32;
        encounterStatus.raycastTarget = false;
        plantFeedback = UnityEngine.Object.Instantiate(encounterStatus, formation.transform, false);
        plantFeedback.name = "HarvestFeedback";
        plantFeedback.rectTransform.anchoredPosition = Vector2.down * 205;
        plantFeedback.text = string.Empty;
        advance.onClick.AddListener(() => march());
        retreatButton.onClick.AddListener(() => retreat());
        villageHud = formation.transform.parent;
        formation.transform.SetParent(villageHud.parent, false);
        partyHud = villageHud.GetComponent<UIHome>();
        partyHud.PlaceChallenge(formation.transform);
        villageHud.gameObject.SetActive(false);
        if (UISystem.GetSingleton().TryGetWidget(out villageTime))
            villageTime.gameObject.SetActive(false);

        ShowJoystick();
        remaining = -1;
        UpdateRemaining(count);
    }

    /// <summary>Offer a single round collection button in the active expedition canvas.</summary>
    /// <param name="plant">Nearest accessible plant.</param>
    /// <returns>Whether the offered plant was clicked.</returns>
    internal bool OfferPlant(LevelPlant plant)
    {
        bool pressed = plant && plantClick == plant;
        plantClick = null;
        if (plantTarget != plant)
        {
            plantTarget = plant;
            if (plant)
                ActionLabel(plantButton).text = "采集" + plant.title;
        }

        if (!plant)
        {
            plantButton.gameObject.SetActive(false);

            return false;
        }

        var parent = (RectTransform)formation.transform;
        var canvas = parent.GetComponentInParent<Canvas>();
        var point = npcCamera.WorldToScreenPoint(plant.transform.position + Vector3.up);
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, camera, out var local);
        plantButton.transform.localPosition = new Vector3(local.x, local.y + 90, 0);
        plantButton.gameObject.SetActive(!pressed && point.z > 0 && npcCamera.pixelRect.Contains(point));

        return pressed;
    }

    /// <summary>Show the result in the visible expedition canvas.</summary>
    /// <param name="message">Localized collection result.</param>
    internal void ShowFieldResult(string message)
    {
        plantFeedback.text = message;
        plantFeedback.canvasRenderer.SetAlpha(1);
        plantFeedback.CrossFadeAlpha(0, 2f, true);
    }

    internal void AttachExpeditionHud(Oathx.Battle.Render.CombatHud overlay)
    {
        overlay.Attach(partyHud, formation.transform.parent);
    }

    /// <summary>Share the chief's taunt control while the village HUD is hidden.</summary>
    public void UpdateChallenge(Oathx.Battle.IActor chief)
    {
        partyHud.ShowChallenge(chief, true);
    }

    /// <summary>Show the total number of guards still alive in the area.</summary>
    public void UpdateRemaining(int count)
    {
        if (remaining != count)
        {
            remaining = count;
            string mode = trialRun ? "试炼" : "远征";
            encounterStatus.text = $"{mode} · 第{roomNumber}关  剩余{count}";
            marchButton.gameObject.SetActive(false);
        }
    }

    /// <summary>Keep the party in the scene while the server records the clear.</summary>
    internal void SavingRoom()
    {
        retreatButton.interactable = false;
        marchButton.gameObject.SetActive(false);
        encounterStatus.text = $"第{roomNumber}关  保存中";
    }

    private GameObject settlement;

    internal bool showingSettlement => settlement;

    /// <summary>Block field controls until the player chooses how to leave the cleared area.</summary>
    internal void ShowSettlement(LevelMap map, LevelMap next, TaskResponse result, string cargo,
        LevelReport report, Dictionary<int, int> gathered, MasterEntity master, Action leave, Action proceed)
    {
        formation.SetActive(false);
        joystickRoot.SetActive(false);
        FrameRateDisplay.settlementVisible = true;
        settlement = partyHud.CreateNpcVisit("LevelClear", "", null, string.Empty);
        settlement.transform.SetParent(formation.transform.parent, false);
        settlement.GetComponent<Image>().color = new Color(0, 0, 0, .58f);
        var emblem = marchButton.transform.Find("ActivityIcon").GetComponent<RawImage>();
        new UILevelExpedition(partyHud, settlement, emblem, map, next, result, cargo, report, gathered, master, leave, () =>
        {
            CloseSettlement();
            formation.SetActive(true);
            proceed();
        });
    }

    private void CloseSettlement()
    {
        FrameRateDisplay.settlementVisible = false;
        if (!settlement)
            return;

        settlement.SetActive(false);
        UnityEngine.Object.Destroy(settlement);
        settlement = null;
        ShowJoystick();
    }

    /// <summary>Show both places until combat changes the new area's remaining count.</summary>
    internal void OpenNextRoom(LevelMap completed, LevelMap next, int count)
    {
        roomNumber = next.number;
        remaining = count;
        retreatButton.interactable = true;
        marchButton.gameObject.SetActive(true);
        string mode = trialRun ? "试炼" : "远征";
        encounterStatus.text = $"第{completed.number}关 {completed.roomName} · 已通\n"
            + $"{mode} · 第{next.number}关 {next.roomName}  剩余{count}";
    }

    /// <summary>Leave the last area open for harvesting until the player chooses to return.</summary>
    internal void FinishChapter(LevelMap completed)
    {
        retreatButton.interactable = true;
        marchButton.gameObject.SetActive(false);
        string result = trialRun ? "试炼结束" : "章节通关";
        encounterStatus.text = $"第{completed.number}关 {completed.roomName} · 已通\n{result}";
    }

    /// <summary>Remove the current controls immediately on return or cancellation.</summary>
    public void CloseFormation()
    {
        CloseSettlement();
        if (formation)
        {
            if (villageHud)
            {
                partyHud.PlaceChallenge(null);
                partyHud = null;
                villageHud.gameObject.SetActive(true);
            }

            if (villageTime)
                villageTime.gameObject.SetActive(true);

            villageTime = null;
            villageHud = null;
            formation.SetActive(false);
            UnityEngine.Object.Destroy(formation);
            formationTask = 0;
            formation = null;
            encounterStatus = null;
            retreatButton = null;
            marchButton = null;
            plantButton = null;
            plantTarget = null;
            plantClick = null;
            plantFeedback = null;
        }
    }
}
