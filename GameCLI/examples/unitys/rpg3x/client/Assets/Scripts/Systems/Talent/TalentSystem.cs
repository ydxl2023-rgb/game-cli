using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;

/// <summary>Own the talent window and server-confirmed progression.</summary>
public sealed class TalentSystem : RuntimeSystem
{
    /// <summary>Register character and talent page actions.</summary>
    /// <returns>True when the action was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqOpenTalent>(OnOpen);
        Subscribe<ReqCloseTalent>(OnClose);
        Subscribe<ReqAllocateTalent>(OnAllocate);

        return true;
    }

    /// <summary>Release page and listeners.</summary>
    public override void OnDetive()
    {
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

        XPluginUtility.FireEvent(new HeroTalentsChanged { heroId = id });
        if (ui.TryGetWidget<UICharacter>(out var character))
            character.RefreshTalent(id);
        if (ui.TryGetWidget<UITalent>(out var talent))
            talent.Refresh(response.hero);

        return true;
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
            if (widget)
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
            reset = request.reset
        });

        return true;
    }
}

/// <summary>Selected roster entry.</summary>
public sealed class ReqOpenTalent : UIRequestEvent
{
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

    /// <summary>Confirmed reset.</summary>
    public bool reset;
}

/// <summary>Update the deployed actor at a frame boundary.</summary>
public sealed class HeroTalentsChanged : IEvent
{
    /// <summary>Updated hero.</summary>
    public int heroId;
}
