using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;

/// <summary>Shared backpack operations and committed inventory replies.</summary>
public sealed class BagSystem : RuntimeSystem
{
    /// <summary>Listen for expansion and dismantling.</summary>
    public override bool OnActive()
    {
        Subscribe<ReqBagAction>(OnBagAction);

        return true;
    }

    /// <summary>Remove subscriptions at logout.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
    }

    /// <summary>Request an inventory change.</summary>
    private bool OnBagAction(ReqBagAction request)
    {
        return Submit(request.heroId, request.action, request.items);
    }

    /// <summary>Attach the authenticated profile and expected revision.</summary>
    public static bool Submit(int heroId, BagAction action, string[] items)
    {
        Rpc.ChangeBag(new ReqChangeBag
        {
            heroId = heroId,
            action = action,
            items = items,
            revision = XEntityManager.GetSingleton().QueryEntity<MasterEntity>().revision,
            sessionToken = XEntityManager.GetSingleton().QueryEntity<LoginEntity>().sessionToken
        });

        return true;
    }

    /// <summary>Refresh the inventory even when the character page was closed before delivery.</summary>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool ChangeBag(int code, BagResponse response)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        bool success = master && code == (int)ServerError.None && master.ApplyBag(response);
        if (success && response.equipmentChanged)
            XPluginUtility.FireEvent(new HeroEquipmentChanged { heroId = response.hero.heroId });

        if (UISystem.GetSingleton().TryGetWidget<UICharacter>(out var widget))
            widget.OnResult(success);

        return success;
    }
}

/// <summary>Action on one or more inventory instances.</summary>
public class ReqBagAction : UIRequestEvent
{
    /// <summary>Persistent hero identity.</summary>
    public int heroId;

    /// <summary>Requested inventory operation.</summary>
    public BagAction action;

    /// <summary>Selected item identities.</summary>
    public string[] items = System.Array.Empty<string>();
}
