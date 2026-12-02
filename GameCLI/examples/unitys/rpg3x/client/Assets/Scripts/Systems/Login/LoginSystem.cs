using System.Collections.Generic;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates the legacy login controls without authentication side effects.</summary>
public class LoginSystem : RuntimeSystem
{
    /// <summary>Subscribe and open the login page.</summary>
    /// <returns>True when loading was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqLoginEnterGame>(OnEnterGame);
        Subscribe<ReqLoginSelectServer>(OnSelectServer);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<LoginEntryReset>(OnEntryReset);

        return InstallLogin();
    }

    /// <summary>Release owned windows and listeners.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity)
            entity.EndHomeEntry(false, false);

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
            typeof(UILogin)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Request a local scene visit without publishing online authentication.</summary>
    /// <param name="request">Entry intent.</param>
    private void OnEnterGame(ReqLoginEnterGame request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity && entity.BeginHomeEntry())
        {
            ShowPending(Config.Excel.LOGIN_HOME_LOADING);
            XPluginUtility.FireEvent(new LocalHomeEntryRequested());
        }
    }

    /// <summary>Record the selected local server only after scene readiness.</summary>
    /// <param name="result">Home readiness notification.</param>
    private void OnHomeReady(HomeReady result)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity && entity.enteringHome)
            entity.EndHomeEntry(true, false);
    }

    /// <summary>Restore the entry controls after a failed or canceled transition.</summary>
    /// <param name="result">Transition result.</param>
    private void OnEntryReset(LoginEntryReset result)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity)
        {
            entity.EndHomeEntry(false, result.failed);
            ShowPending(entity.messageId);
        }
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


        }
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

}
