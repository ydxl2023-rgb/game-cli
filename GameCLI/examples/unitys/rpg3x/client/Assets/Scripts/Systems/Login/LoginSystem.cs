using System;
using System.Collections.Generic;
using Oathx.Rpc;
using UnityEngine;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>
/// Coordinates host discovery, login authorization and the existing login page.
/// </summary>
public class LoginSystem : RuntimeSystem
{
    /// <summary>
    /// Subscribe and open the login page.
    /// </summary>
    /// <returns>True when loading was accepted.</returns>
    public override bool OnActive()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        entity.ClearSession();

        Subscribe<ReqLoginEnterGame>(OnEnterGame);
        Subscribe<ReqLoginSelectServer>(OnSelectServer);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<LoginEntryReset>(OnEntryReset);

        return InstallLogin();
    }

    /// <summary>
    /// Release owned windows and listeners.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity)
            entity.EndHomeEntry(false, false);

        UninstallLogin();
    }

    /// <summary>
    /// Consume host discovery before initiating the login request.
    /// </summary>
    /// <param name="code">Protocol outcome.</param>
    /// <param name="response">Discovered endpoint and grant.</param>
    /// <returns>True when login was submitted.</returns>
    [RpcServerCallClient(XRpcType.Http)]
    public bool Host(int code, HostResponse response)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (code != (int)ServerError.None || response.serverId != entity.selectedServer
            || string.IsNullOrEmpty(response.ticket))
        {
            FailLogin(code == 0 ? ServerError.InvalidRequest : (ServerError)code, "Host discovery was rejected.");

            return false;
        }

        try
        {
            if (!TryUseLoginEndpoint(response.host, entity.selectedServer))
            {
                FailLogin(ServerError.InvalidRequest, "Invalid login endpoint.");

                return false;
            }

            ShowPending(Config.Excel.LOGIN_AUTHENTICATING);

            var request = new ReqLogin
            {
                requestId = Guid.NewGuid().ToString("N"),
                accountId = entity.accountId,
                serverId = entity.selectedServer,
                version = Application.version,
                ticket = response.ticket
            };

            Rpc.Login(request, null);
        }
        catch (Exception exception)
        {
            FailLogin(ServerError.Unavailable, exception.Message);

            return false;
        }

        return true;
    }

    /// <summary>
    /// Apply successful authorization before publishing the entry event.
    /// </summary>
    /// <param name="code">Protocol outcome.</param>
    /// <param name="response">Committed player session.</param>
    /// <returns>True when authorization was applied and Home entry was requested.</returns>
    [RpcServerCallClient(XRpcType.Http)]
    public bool Login(int code, LoginResponse response)
    {
        if (code != (int)ServerError.None)
        {
            FailLogin((ServerError)code, response?.message ?? "Login was rejected.");

            return false;
        }

        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        try
        {
            if (response.data == null || response.data.pid != response.pid)
                throw new InvalidOperationException("Login did not include complete player data.");

            entity.ApplyLogin(response);

            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            if (!master.ApplyData(response.data))
                throw new InvalidOperationException("Login returned an obsolete player revision.");
        }
        catch (InvalidOperationException exception)
        {
            FailLogin(ServerError.InvalidRequest, exception.Message);

            return false;
        }

        ShowPending(Config.Excel.LOGIN_HOME_LOADING);
        XPluginUtility.FireEvent(new LoginSucceeded { pid = entity.pid });

        return true;
    }

    /// <summary>
    /// Read the configured catalog and request the login page.
    /// </summary>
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

    /// <summary>
    /// Close all windows owned by Login.
    /// </summary>
    private void UninstallLogin()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UILogin)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>
    /// Start host discovery once while retaining the selected server and login page.
    /// </summary>
    /// <param name="request">Entry intent.</param>
    /// <returns>True when host discovery was submitted.</returns>
    private bool OnEnterGame(ReqLoginEnterGame request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (!entity || !entity.BeginHomeEntry())
            return false;

        entity.ClearSession();
        ShowPending(Config.Excel.LOGIN_CONNECTING);

        try
        {
            var message = new ReqHost
            {
                requestId = Guid.NewGuid().ToString("N"),
                accountId = entity.accountId,
                serverId = entity.selectedServer,
                version = Application.version
            };

            Rpc.Host(message, null);
        }
        catch (Exception exception)
        {
            FailLogin(ServerError.Unavailable, exception.Message);

            return false;
        }

        return true;
    }

    /// <summary>
    /// Validate and bind the endpoint returned by host discovery.
    /// </summary>
    /// <param name="host">Absolute local or HTTP login endpoint.</param>
    /// <param name="selected">Requested server identity.</param>
    /// <returns>True when the endpoint is ready for login.</returns>
    private bool TryUseLoginEndpoint(string host, int selected)
    {
        if (!Uri.TryCreate(host, UriKind.Absolute, out var endpoint))
            return false;

        if (endpoint.Scheme == "local")
        {
            return host == "local://server/" + selected
                && XNetRpc.TryGetSession(XRpcType.Http, out var session) && session.Type == XRpcType.Local;
        }

        if (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps)
            return false;

        XNetRpc.DestroyServer(XRpcType.Http);

        var server = new XRpcServerInfo
        {
            type = XRpcType.Http,
            host = endpoint.AbsoluteUri.TrimEnd('/'),
            addr = endpoint.Host,
            port = endpoint.Port
        };

        return XNetRpc.TryCreateServer(server, out _);
    }

    /// <summary>
    /// Reset failed protocol work without emitting a game-entry event.
    /// </summary>
    /// <param name="error">Stable failure category.</param>
    /// <param name="message">Diagnostic detail without credentials.</param>
    private void FailLogin(ServerError error, string message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        entity.ClearSession();
        entity.EndHomeEntry(false, false);
        ShowPending(Config.Excel.LOGIN_AUTH_FAILED);

        Debug.LogWarning("Login failed: " + error + ": " + message);
        XPluginUtility.FireEvent(new LoginFailed { error = error });
    }

    /// <summary>
    /// Record the selected local server only after scene readiness.
    /// </summary>
    /// <param name="result">Home readiness notification.</param>
    private void OnHomeReady(HomeReady result)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (entity && entity.enteringHome)
            entity.EndHomeEntry(true, false);
    }

    /// <summary>
    /// Restore the entry controls after a failed or canceled transition.
    /// </summary>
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

    /// <summary>
    /// Persist a valid selected server and refresh the login page.
    /// </summary>
    /// <param name="request">Selection intent.</param>
    private void OnSelectServer(ReqLoginSelectServer request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (!entity || !entity.SelectServer(request.serverId))
            return;

        if (UISystem.GetSingleton().TryGetWidget<UILogin>(out var widget))
            widget.Invalidate(entity);
    }

    /// <summary>
    /// Display a pending operation message from CommonText.
    /// </summary>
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
