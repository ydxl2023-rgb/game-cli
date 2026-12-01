using System.Collections.Generic;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates Login and its server selector without authentication side effects.</summary>
public class LoginSystem : RuntimeSystem
{
    /// <summary>Subscribe and open the login page.</summary>
    /// <returns>True when loading was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqLoginEnterGame>(OnEnterGame);
        Subscribe<ReqLoginOpenServers>(OnOpenServers);
        Subscribe<ReqLoginOpenNotice>(OnOpenNotice);
        Subscribe<ReqLoginCloseServers>(OnCloseServers);
        Subscribe<ReqLoginSelectCategory>(OnSelectCategory);
        Subscribe<ReqLoginSelectServer>(OnSelectServer);
        Subscribe<ReqLoginFeaturePending>(OnFeaturePending);

        return InstallLogin();
    }

    /// <summary>Release owned windows and listeners.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallLogin();
    }

    /// <summary>Read the configured catalog and request the login page.</summary>
    /// <returns>True when page loading was accepted.</returns>
    private bool InstallLogin()
    {
        if (!IsActive())
            return false;

        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (!entity)
            return false;

        var servers = new List<ServerEntry>();
        foreach (var row in Config.Excel.loginServerConfig.Values)
        {
            string name = int.TryParse(row.Name, out int languageId)
                ? Config.Excel.propLanguageById(languageId) : row.Name;

            servers.Add(new ServerEntry
            {
                id = row.NumID,
                name = name,
                state = (ServerState)row.State,
                recommended = row.Recommended != 0
            });
        }

        if (!entity.SetServers(servers) || !entity.RestoreSelection())
            return false;

        return UISystem.GetSingleton().OpenWidget<UILogin>(widget =>
        {
            if (widget)
            {
                widget.Invalidate(entity);
                XApp.GetSingleton().ShowLaunchBackground();
            }
        });
    }

    /// <summary>Close all windows owned by Login.</summary>
    private void UninstallLogin()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIServerSelect),
            typeof(UILogin)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Report pending authentication without publishing success.</summary>
    /// <param name="request">Entry intent.</param>
    private void OnEnterGame(ReqLoginEnterGame request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity && entity.CanEnter())
            ShowPending(Config.Excel.LOGIN_AUTH_PENDING);
    }

    /// <summary>Open the selector owned by Login.</summary>
    /// <param name="request">Selector intent.</param>
    private void OnOpenServers(ReqLoginOpenServers request)
    {
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIServerSelect>(widget =>
        {
            if (widget)
            {
                var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
                if (entity)
                    widget.Invalidate(entity);
            }
        });
    }

    /// <summary>Report the pending notice service.</summary>
    /// <param name="request">Notice intent.</param>
    private void OnOpenNotice(ReqLoginOpenNotice request)
    {
        ShowPending(Config.Excel.LOGIN_NOTICE_PENDING);
    }

    /// <summary>Close the selector without changing selection.</summary>
    /// <param name="request">Close intent.</param>
    private void OnCloseServers(ReqLoginCloseServers request)
    {
        CloseServers();
    }

    /// <summary>Refresh the selected category.</summary>
    /// <param name="request">Category intent.</param>
    private void OnSelectCategory(ReqLoginSelectCategory request)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIServerSelect>(out var widget))
            widget.SelectCategory(request.index);
    }

    /// <summary>Persist a valid selected server and refresh the login page.</summary>
    /// <param name="request">Selection intent.</param>
    private void OnSelectServer(ReqLoginSelectServer request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity && entity.SelectServer(request.serverId))
        {
            if (UISystem.GetSingleton().TryGetWidget<UILogin>(out var widget))
                widget.Invalidate(entity);

            CloseServers();
        }
    }

    /// <summary>Report an unconnected product feature.</summary>
    /// <param name="request">Feature intent.</param>
    private void OnFeaturePending(ReqLoginFeaturePending request)
    {
        ShowPending(Config.Excel.LOGIN_FEATURE_PENDING);
    }

    /// <summary>Display a pending operation message from CommonText.</summary>
    /// <param name="id">CommonText identifier.</param>
    /// <returns>True when the page was refreshed.</returns>
    private bool ShowPending(int id)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (!entity)
            return false;

        entity.SetPendingMessage(id);

        return UISystem.GetSingleton().TryGetWidget<UILogin>(out var widget) && widget.Invalidate(entity);
    }

    /// <summary>Close only the server selector.</summary>
    private void CloseServers()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIServerSelect)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
