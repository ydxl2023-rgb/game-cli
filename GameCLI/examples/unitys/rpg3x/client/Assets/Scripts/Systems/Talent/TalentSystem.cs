using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;
using UnityEngine;

/// <summary>Own the talent window and server-confirmed progression.</summary>
public sealed class TalentSystem : RuntimeSystem
{
    private TutorialSpotlight spotlight;
    private int chiefId;
    private int lesson;
    private bool available;

    /// <summary>Register character and talent page actions.</summary>
    /// <returns>True when the action was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeEntered>(OnEntered);
        Subscribe<HomeClosed>(OnClosed);
        Subscribe<HeroPromoted>(OnPromoted);
        Subscribe<ReqOpenTalent>(OnOpen);
        Subscribe<ReqCloseTalent>(OnClose);
        Subscribe<ReqAllocateTalent>(OnAllocate);

        return true;
    }

    /// <summary>Release page and listeners.</summary>
    public override void OnDetive()
    {
        ClearLesson();
        UnsubscribeAll();

        CloseTalent();
    }

    /// <summary>Apply the committed tree even if the user has closed the page.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Authoritative roster update.</param>
    /// <returns>True when the action was accepted.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool ChangeTalent(int code, TalentResponse response)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var ui = UISystem.GetSingleton();
        if (!master || code != (int)ServerError.None || !master.ApplyTalent(response))
        {
            if (ui.TryGetWidget<UITalent>(out var page))
                page.Feedback(Config.Excel.TALENT_RETRY);

            return false;
        }

        int id = response.hero.heroId;
        if (id == chiefId)
            RefreshLesson(response.hero);


        XPluginUtility.FireEvent(new HeroTalentsChanged { heroId = id });
        if (ui.TryGetWidget<UICharacter>(out var character))
            character.RefreshTalent(id);
        if (ui.TryGetWidget<UITalent>(out var talent))
            talent.Refresh(response.hero);

        return true;
    }

    /// <summary>Recover unspent points and unfinished lessons from the committed hero.</summary>
    private bool OnEntered(HomeEntered entry)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        chiefId = master.mainHeroId;
        var indicators = RedPointSystem.GetSingleton();
        indicators.Set("canGuide", false);
        indicators.Set("chiefSelected", true);
        RefreshLesson(master.GetHero(chiefId).Capture());

        return true;
    }

    /// <summary>Release page references before the next login.</summary>
    private bool OnClosed(HomeClosed entry)
    {
        ClearLesson();

        return true;
    }

    private void ClearLesson()
    {
        chiefId = 0;
        available = false;
        lesson = 0;
        if (spotlight)
            Object.Destroy(spotlight.gameObject);

        spotlight = null;
    }

    /// <summary>Refresh an already open tree without opening a new page.</summary>
    private bool OnPromoted(HeroPromoted request)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var hero = master.GetHero(request.heroId).Capture();
        if (request.heroId == master.mainHeroId)
        {
            chiefId = request.heroId;
            RefreshLesson(hero);
        }

        if (UISystem.GetSingleton().TryGetWidget<UITalent>(out var page))
            page.Refresh(hero);

        return true;
    }

    /// <summary>Keep the earliest unlearned step when one battle awards multiple levels.</summary>
    private void RefreshLesson(HeroData hero)
    {
        int points = TalentRules.Remaining(hero);
        int cost = TalentRules.cost;
        var indicators = RedPointSystem.GetSingleton();
        indicators.Set("talentPoints", points);
        indicators.Set("talentCost", cost);
        available = points >= cost;
        lesson = available ? TalentRules.Guide(hero, 0) : 0;
    }

    /// <summary>Guide only visible controls, suspending the lesson without changing the player's selection.</summary>
    public override void Update(float deltaTime)
    {
        if (chiefId == 0)
            return;

        var ui = UISystem.GetSingleton();
        bool canGuide = ui.TryGetWidget<UIHome>(out var homeView) && homeView.canGuide && !homeView.dialogueOpen;
        var top = ui.GetTopWidget();
        var character = top as UICharacter;
        var indicators = RedPointSystem.GetSingleton();
        indicators.Set("canGuide", canGuide);
        indicators.Set("chiefSelected", !character || character.chiefSelected);

        bool safe = canGuide && available;

        RectTransform target = null;
        if (top is UITalent page)
            target = page.LessonTarget(chiefId, safe ? lesson : 0);
        else if (safe && lesson != 0)
        {
            if (character && character.chiefSelected && !character.detail.activeSelf)
                target = character.talentEntry;
            else if (top is UIHome || top is UIWorldTime)
                target = homeView.heroEntry;
        }

        if (!target || !target.gameObject.activeInHierarchy)
        {
            if (spotlight)
                spotlight.gameObject.SetActive(false);

            return;
        }

        var owner = target.GetComponentInParent<IWidget>();
        if (!spotlight)
            spotlight = TutorialSpotlight.Create(owner.transform);
        else if (spotlight.transform.parent != owner.transform)
            spotlight.transform.SetParent(owner.transform, false);

        spotlight.gameObject.SetActive(true);
        spotlight.Focus(target);
    }

    /// <summary>Open the tree of the selected hero.</summary>
    /// <param name="request">Requested action and target hero.</param>
    /// <returns>True when the action was accepted.</returns>
    private bool OnOpen(ReqOpenTalent request)
    {
        if (!IsActive())
            return false;

        return UISystem.GetSingleton().OpenWidget<UITalent>(widget =>
        {
            if (widget && request.previewId != 0)
                widget.Preview(request.previewId);
            else if (widget)
            {
                var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                widget.Show(master.GetHero(request.heroId));
            }
        });
    }

    /// <summary>Return to the roster.</summary>
    /// <param name="request">Requested action and target hero.</param>
    /// <returns>True when the action was accepted.</returns>
    private bool OnClose(ReqCloseTalent request)
    {
        CloseTalent();

        return true;
    }

    /// <summary>Cancel a pending load or close the displayed tree.</summary>
    private void CloseTalent()
    {
        System.Type[] widgets = { typeof(UITalent) };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Submit one allocation against the latest committed revision.</summary>
    /// <param name="request">Requested action and target hero.</param>
    /// <returns>True when the action was accepted.</returns>
    private bool OnAllocate(ReqAllocateTalent request)
    {
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();

        Rpc.ChangeTalent(new ReqChangeTalent
        {
            sessionToken = login.sessionToken,
            revision = master.revision,
            heroId = request.heroId,
            talentId = request.talentId,
            action = request.action,
            reset = request.reset
        });

        return true;
    }
}

/// <summary>Selected roster entry.</summary>
public sealed class ReqOpenTalent : UIRequestEvent
{
    /// <summary>Station offer to inspect without allocating ranks.</summary>
    public int previewId;

    /// <summary>Persistent identity.</summary>
    public int heroId;
}

/// <summary>Return to the character page.</summary>
public sealed class ReqCloseTalent : UIRequestEvent
{
}

/// <summary>Learn one rank or refund all ranks.</summary>
public sealed class ReqAllocateTalent : UIRequestEvent
{
    /// <summary>Persistent identity.</summary>
    public int heroId;

    /// <summary>Selected talent.</summary>
    public int talentId;

    /// <summary>Single rank, refund or recommendation.</summary>
    public TalentAction action;

    /// <summary>Confirmed reset.</summary>
    public bool reset;
}

/// <summary>Update the deployed actor at a frame boundary.</summary>
public sealed class HeroTalentsChanged : IEvent
{
    /// <summary>Updated hero.</summary>
    public int heroId;
}

/// <summary>The player earned one or more levels in a committed kill batch.</summary>
public sealed class HeroPromoted : IEvent
{
    public int heroId;
    public int previousLevel;
}
