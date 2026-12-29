using System;
using System.Collections.Generic;
using System.Reflection;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using Oathx.Core;
using Oathx.Widget;
using Oathx.Rpc;

/// <summary>Installs configured product modules after local data is ready.</summary>
public partial class GamePlugin : XPlugin
{
    /// <summary>Frame timing shared by the village and expedition.</summary>
    private readonly FrameRateDisplay frameRate = Debug.isDebugBuild ? new FrameRateDisplay() : null;

    /// <summary>Application-owned local protocol implementation.</summary>
    private LocalServer localServer;

    /// <summary>Prevent new modules while all owned systems are being released.</summary>
    private bool unloadingSystems;

    /// <summary>Initialize UI infrastructure.</summary>
    /// <returns>True when initialization completes.</returns>
    public override bool Install()
    {
        Oathx.Avatar.XAvatarSystem.Initialize(new Oathx.Battle.Render.ActorAvatarLoader());

        return InstallUISystem();
    }

    /// <summary>Release plugin registration resources.</summary>
    public override void Uninstall()
    {
        Oathx.Avatar.XAvatarSystem.DestroyAllAvatar();
    }

    /// <summary>Load configuration, entities and configured product systems.</summary>
    /// <returns>True when the rpg3x entry is ready.</returns>
    public override bool Startup()
    {
        LoadConfigFiles();
        RedPointSystem.GetSingleton().Startup();
        InstallLocalServer();
        try
        {
            InstallEntities();
            InstallSystems();
        }
        catch
        {
            try
            {
                UninstallSystems();
            }
            finally
            {
                try
                {
                    ShutdownLocalServer();
                }
                finally
                {
                    UninstallEntities();
                }
            }
            throw;
        }

        return true;
    }

    /// <summary>Release UI infrastructure.</summary>
    public override void Shutdown()
    {
        frameRate?.Shutdown();

        try
        {
            UninstallSystems();
        }
        finally
        {
            try
            {
                ShutdownLocalServer();
            }
            finally
            {
                UninstallEntities();
                UninstallUISystem();
            }
        }
    }

    /// <summary>Advance entities and deferred module operations.</summary>
    /// <param name="deltaTime">Frame duration.</param>
    public override void Update(float deltaTime)
    {
        frameRate?.Update();

        XNetRpc.Update(deltaTime);
        XEntityManager.GetSingleton().Update(deltaTime);
        base.Update(deltaTime);
        foreach (var module in modules.Values)
        {
            if (module is RuntimeSystem system && system.IsActive())
                system.Update(deltaTime);
        }

        RedPointSystem.GetSingleton().Refresh();
    }

    /// <summary>Install a module and register its protocols before activation.</summary>
    /// <param name="type">Concrete module type.</param>
    /// <returns>The existing or newly activated module.</returns>
    public override XEventModule Load(Type type)
    {
        if (unloadingSystems || removes.Contains(type.Name))
            throw new InvalidOperationException("System unloading must finish before loading: " + type.Name);

        if (modules.TryGetValue(type.Name, out var existing))
            return existing;

        var module = (XEventModule)Activator.CreateInstance(type);
        module.SetDispatcher(this);
        var registered = false;
        try
        {
            if (!module.Install())
                throw new InvalidOperationException("System installation failed: " + type.Name);

            registered = true;
            XNetRpc.RegisterProtocol(module);
            modules.Add(type.Name, module);
            if (!module.Active())
                throw new InvalidOperationException("System activation failed: " + type.Name);
        }
        catch (Exception error)
        {
            modules.Remove(type.Name);
            try
            {
                ReleaseModule(module, registered);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException("System loading and cleanup failed.", error, cleanupError);
            }
            throw;
        }

        return module;
    }

    /// <summary>Use the same loading policy for generic callers.</summary>
    /// <typeparam name="T">Concrete module type.</typeparam>
    /// <returns>The installed module.</returns>
    public override T Load<T>()
    {
        return (T)Load(typeof(T));
    }

    /// <summary>Deactivate and unregister a module before deferred collection removal.</summary>
    /// <param name="type">Module type to release.</param>
    public override void Unload(Type type)
    {
        if (!modules.TryGetValue(type.Name, out var module) || removes.Contains(type.Name))
            return;

        base.Remove(type.Name);
        ReleaseModule(module, true);
    }

    /// <summary>Use the same unloading policy for generic callers.</summary>
    /// <typeparam name="T">Module type to release.</typeparam>
    public override void Unload<T>()
    {
        Unload(typeof(T));
    }

    /// <summary>Release all modules even when one module fails to deactivate.</summary>
    public override void UnloadAll()
    {
        if (unloadingSystems)
            return;

        unloadingSystems = true;
        var errors = new List<Exception>();
        try
        {
            var snapshot = new List<XEventModule>(modules.Values);
            foreach (var module in snapshot)
            {
                try
                {
                    Unload(module.GetType());
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }
        }
        finally
        {
            modules.Clear();
            removes.Clear();
            unloadingSystems = false;
        }
        if (errors.Count != 0)
            throw new AggregateException("One or more systems failed to unload.", errors);
    }

    /// <summary>Release activation, RPC and installation resources in dependency order.</summary>
    /// <param name="module">Owned module to release.</param>
    /// <param name="registered">Whether RPC registration was attempted and needs cleanup.</param>
    private static void ReleaseModule(XEventModule module, bool registered)
    {
        try
        {
            if (module.IsActive())
                module.Detive();
        }
        finally
        {
            try
            {
                if (registered)
                    XNetRpc.UnregisterProtocol(module);
            }
            finally
            {
                module.Uninstall();
            }
        }
    }

    /// <summary>Install the UI resource services without any business modules.</summary>
    /// <returns>True after UI initialization.</returns>
    private bool InstallUISystem()
    {
        ResourceConfigure configure = new ResourceConfigure(new GameUISender())
        {
            loader = new GameUILoader(),
            cacher = new UIDefaultCacher()
        };

        UISystem.GetSingleton().Startup(configure);

        Type[] syncs = new Type[]
        {
            typeof(SyncFancyGridScrollView),
            typeof(SyncFancyGridClick)
        };

        UISystem.GetSingleton().RegisterSyncActions(syncs);

        return true;
    }

    /// <summary>Release the UI resource services.</summary>
    private void UninstallUISystem()
    {
        RedPointSystem.GetSingleton().Shutdown();
        UISystem.GetSingleton().Shutdown();
    }

    /// <summary>Load configured local assets using the reference IConfigData field mapping.</summary>
    private void LoadConfigFiles()
    {
        var configure = XApp.GetSingleton().GetAppConfigure();
        if (configure.bundleSource != AppBundleSource.Local)
            throw new NotSupportedException("This baseline requires local configuration assets.");

#if UNITY_EDITOR
        var fields = new Dictionary<string, FieldInfo>();
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.IsInitOnly)
                fields.Add(field.Name, field);
        }

        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:TextAsset", new[] { configure.cfgBundle });
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Type type = typeof(Excel).Assembly.GetType("Config." + asset.name);
            if (type == null)
                throw new InvalidOperationException("Unknown configuration asset: " + asset.name);

            var data = (IConfigData)JsonConvert.DeserializeObject(asset.text, type);
            fields[data.GetName()].SetValue(null, data.GetData());
        }

        if (Excel.commonTextConfig == null || Excel.languageConfig == null
            || Excel.loginServerConfig == null || Excel.functionSystemConfig == null || Excel.sceneConfig == null)
            throw new InvalidOperationException("Required configuration is missing.");
#else
        throw new NotSupportedException("Player configuration packaging has not been configured.");
#endif
    }

    /// <summary>Install storage and bind local protocol sessions without creating player entities.</summary>
    private void InstallLocalServer()
    {
        try
        {
            localServer = new LocalServer(Application.persistentDataPath, Application.version);
            XNetRpc.Startup(new object[] { new RpcInterface() });
            XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(localServer));
            XNetRpc.BindSession(XRpcType.Http, new XLocalSession(localServer));
        }
        catch
        {
            ShutdownLocalServer();
            throw;
        }
    }

    /// <summary>Close local storage and remove all session and protocol registrations.</summary>
    private void ShutdownLocalServer()
    {
        var server = localServer;
        localServer = null;
        try
        {
            server?.Dispose();
        }
        finally
        {
            XNetRpc.Shutdown();
        }
    }

    /// <summary>Create entities marked for startup by the framework.</summary>
    private void InstallEntities()
    {
        var types = new List<Type>();
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            var initialize = type.GetCustomAttribute<Initialize>();
            if (initialize != null && initialize.InstallType == InstallType.Startup)
                types.Add(type);
        }

        XEntityManager.GetSingleton().Startup(types);
    }

    /// <summary>Release all product entities.</summary>
    private void UninstallEntities()
    {
        XEntityManager.GetSingleton().Shutdown();
    }

    /// <summary>Activate only modules selected by the product configuration.</summary>
    private void InstallSystems()
    {
        foreach (var row in Excel.functionSystemConfig.Values)
        {
            if (row.InstallOnStartup != 0)
            {
                Type type = Assembly.GetExecutingAssembly().GetType(row.ClassType, true);
                Load(type);
            }
        }
    }

    /// <summary>Deactivate modules before entity and UI teardown.</summary>
    private void UninstallSystems()
    {
        UnloadAll();
    }

}

/// <summary>Loads rpg3x UI assets through the framework resource layer.</summary>
public class GameUILoader : UILoader
{
    /// <summary>Load a typed UI resource.</summary>
    /// <param name="path">Asset path.</param>
    /// <param name="done">Completion callback.</param>
    /// <returns>The resource loading coroutine.</returns>
    public UnityEngine.Coroutine LoadAsync<T>(string path, System.Action<UnityEngine.Object> done)
        where T : UnityEngine.Object
    {
        return Oathx.Bundle.Assets.XRes.LoadAsync<T>(path, done);
    }

    /// <summary>Load a UI resource with a runtime type.</summary>
    /// <param name="path">Asset path.</param>
    /// <param name="type">Resource type.</param>
    /// <param name="done">Completion callback.</param>
    /// <returns>The resource loading coroutine.</returns>
    public UnityEngine.Coroutine LoadAsync(string path, System.Type type, System.Action<UnityEngine.Object> done)
    {
        return Oathx.Bundle.Assets.XRes.LoadAsync(path, type, done);
    }
}


/// <summary>Routes widget intents through the application event boundary.</summary>
public class GameUISender : UISender
{
    /// <summary>Dispatch an application intent immediately.</summary>
    /// <param name="request">Widget intent.</param>
    /// <returns>True when accepted.</returns>
    public bool Send(IUIRequest request)
    {
        return request is UIRequestEvent message && XPluginUtility.FireEvent(message);
    }

    /// <summary>Queue an application intent.</summary>
    /// <param name="request">Widget intent.</param>
    /// <returns>True when queued.</returns>
    public bool Post(IUIRequest request)
    {
        return request is UIRequestEvent message && XPluginUtility.PostEvent(message);
    }
}
