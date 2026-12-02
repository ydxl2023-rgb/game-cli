using System;
using System.Collections.Generic;
using System.Reflection;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using Oathx.Core;
using Oathx.Widget;

/// <summary>Installs configured product modules after local data is ready.</summary>
public class GamePlugin : XPlugin
{
    /// <summary>Initialize UI infrastructure.</summary>
    /// <returns>True when initialization completes.</returns>
    public override bool Install()
    {
        return InstallUISystem();
    }

    /// <summary>Release plugin registration resources.</summary>
    public override void Uninstall()
    {
    }

    /// <summary>Load configuration, entities and configured product systems.</summary>
    /// <returns>True when the rpg3x entry is ready.</returns>
    public override bool Startup()
    {
        LoadConfigFiles();
        InstallEntities();
        InstallSystems();

        return true;
    }

    /// <summary>Release UI infrastructure.</summary>
    public override void Shutdown()
    {
        UninstallSystems();
        UninstallEntities();
        UninstallUISystem();
    }

    /// <summary>Advance entities and deferred module operations.</summary>
    /// <param name="deltaTime">Frame duration.</param>
    public override void Update(float deltaTime)
    {
        XEntityManager.GetSingleton().Update(deltaTime);
        base.Update(deltaTime);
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
