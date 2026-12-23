using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Oathx.Bundle.Assets;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Installs product infrastructure and manages configured module lifecycles.</summary>
public sealed class GamePlugin : XPlugin
{
    /// <summary>Invalidates configuration callbacks after shutdown or another startup.</summary>
    private int startupGeneration;

    /// <summary>Controls when configured modules and entities may access the Excel fields.</summary>
    private ConfigState configState;

    /// <summary>Managed input owned by the current startup until publication or cancellation.</summary>
    private ConfigBatch pendingConfig;

    /// <summary>Tracks the plugin's configuration boundary independently of login and scene readiness.</summary>
    private enum ConfigState
    {
        /// <summary>The plugin has no installed services.</summary>
        Stopped,

        /// <summary>The UI services are available before startup.</summary>
        Installed,

        /// <summary>Resources or parsed data are still pending.</summary>
        Loading,

        /// <summary>All generated fields have been published.</summary>
        Ready,

        /// <summary>A new startup may retry the failed load.</summary>
        Failed
    }

    /// <summary>Installs the UI infrastructure used by this offline product.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool Install()
    {
        if (configState == ConfigState.Stopped)
        {
            InstallUISystem();
            configState = ConfigState.Installed;
        }

        return true;
    }

    /// <summary>Requests asynchronous configuration loading before entity and system installation.</summary>
    /// <returns>Whether startup was accepted, not whether asynchronous readiness completed.</returns>
    public override bool Startup()
    {
        if (configState == ConfigState.Loading || configState == ConfigState.Ready)
            return true;

        if (configState == ConfigState.Stopped)
            Install();

        configState = ConfigState.Loading;
        startupGeneration++;
        XApp.GetSingleton().ShowLaunchBackground();

        bool accepted = TryLoadConfigFilesAsync(succeeded =>
        {
            if (!succeeded)
            {
                configState = ConfigState.Failed;
                Debug.LogError("MINIWOW_CONFIG_LOAD_FAILED");

                return;
            }

            configState = ConfigState.Ready;

            try
            {
                InstallEntities();
                InstallSystems();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                Shutdown();
            }
        });

        if (!accepted)
            configState = ConfigState.Failed;

        return accepted;
    }

    /// <summary>Updates installed modules and their logical entities.</summary>
    /// <param name="deltaTime">Elapsed frame time.</param>
    public override void Update(float deltaTime)
    {
        base.Update(deltaTime);
        if (configState != ConfigState.Ready)
            return;

        XEntityManager.GetSingleton().Update(deltaTime);
    }

    /// <summary>Stops business modules before releasing entities and UI services.</summary>
    public override void Shutdown()
    {
        if (configState == ConfigState.Stopped)
            return;

        configState = ConfigState.Stopped;
        startupGeneration++;
        pendingConfig?.Cancel();
        pendingConfig = null;

        UninstallSystems();
        RuntimeManager.GetSingleton().Shutdown();

        UninstallEntities();
        UninstallUISystem();
    }

    /// <summary>Also stops the plugin when the generic unload path skips Shutdown.</summary>
    public override void Uninstall()
    {
        Shutdown();
    }

    /// <summary>Installs a configured module and rolls back unsuccessful activation.</summary>
    /// <param name="type">The configured runtime module type.</param>
    /// <returns>The installed module.</returns>
    public override XEventModule Load(System.Type type)
    {
        if (configState != ConfigState.Ready)
            throw new System.InvalidOperationException("Cannot load systems before configuration is ready.");

        if (!TryGetFunctionSystem(type, out var configuration))
            throw new System.InvalidOperationException($"No valid system configuration for {type.FullName}.");

        if (removes.Contains(type.Name))
            throw new System.InvalidOperationException($"System {type.FullName} is pending removal.");

        bool existing = modules.TryGetValue(type.Name, out var module);
        if (existing && module.GetType() != type)
            throw new System.InvalidOperationException(
                $"System name {type.Name} is already registered to another type.");

        try
        {
            if (!existing)
            {
                module = (XEventModule)System.Activator.CreateInstance(type);
                module.SetDispatcher(this);
                if (!module.Install())
                    throw new System.InvalidOperationException($"System {type.FullName} refused installation.");

                modules.Add(type.Name, module);
            }

            if (configuration.Active != 0 && !module.Active())
                throw new System.InvalidOperationException($"System {type.FullName} refused activation.");

            return module;
        }
        catch
        {
            if (existing)
                Unload(type);
            else if (module != null)
            {
                ReleaseSystem(module);
                modules.Remove(type.Name);
            }

            throw;
        }
    }

    /// <summary>Uses the same lifecycle policy as the runtime-type overload.</summary>
    /// <typeparam name="T">The configured module type.</typeparam>
    /// <returns>The installed module.</returns>
    public override T Load<T>()
    {
        return (T)Load(typeof(T));
    }

    /// <summary>Stops and uninstalls a module once before deferred removal.</summary>
    /// <param name="type">The module type to release.</param>
    public override void Unload(System.Type type)
    {
        if (removes.Contains(type.Name) || !modules.TryGetValue(type.Name, out var module))
            return;

        ReleaseSystem(module);
        Remove(type.Name);
    }

    /// <summary>Uses the same teardown policy as the runtime-type overload.</summary>
    /// <typeparam name="T">The module type to release.</typeparam>
    public override void Unload<T>()
    {
        Unload(typeof(T));
    }

    /// <summary>Uninstalls every registered module and clears pending removals.</summary>
    public override void UnloadAll()
    {
        foreach (var module in modules.Values.ToArray())
            Unload(module.GetType());

        modules.Clear();
        removes.Clear();
    }

    /// <summary>Returns the installed coordinator for editor diagnostics.</summary>
    /// <returns>The registered coordinator, or null.</returns>
    public MasterSystem GetMaster()
    {
        return QuerySystem<MasterSystem>();
    }

    /// <summary>Queries the existing registry without loading another module.</summary>
    /// <typeparam name="T">The module type.</typeparam>
    /// <returns>The registered module, or null.</returns>
    public T QuerySystem<T>() where T : RuntimeSystem
    {
        return modules.TryGetValue(typeof(T).Name, out var module) ? module as T : null;
    }

    /// <summary>Attempts both teardown stages even when a module reports an exception.</summary>
    /// <param name="module">The installed or partially installed module.</param>
    private void ReleaseSystem(XEventModule module)
    {
        try
        {
            if (module.IsActive())
                module.Detive();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }

        try
        {
            module.Uninstall();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    /// <summary>Configures the product's independent UI adapters.</summary>
    private void InstallUISystem()
    {
        MetadataSyncFactory.GetSingleton().Register(nameof(SyncAnchoredPosition), new SyncAnchoredPosition());
        MetadataSyncFactory.GetSingleton().Register(nameof(SyncFancyView), new SyncFancyView());
        MetadataSyncFactory.GetSingleton().Register(nameof(SyncFancyGridScrollView), new SyncFancyGridScrollView());
        MetadataSyncFactory.GetSingleton().Register(nameof(SyncFancyGridClick), new SyncFancyGridClick());

        var configure = new ResourceConfigure(new GameUISender()) {
            loader = new GameUILoader(),
            cacher = new UIDefaultCacher()
        };

        UISystem.GetSingleton().Startup(configure);
    }

    /// <summary>Releases the UI services after business modules stop.</summary>
    private void UninstallUISystem()
    {
        UISystem.GetSingleton().Shutdown();
    }

    /// <summary>Installs entities explicitly marked for startup.</summary>
    private void InstallEntities()
    {
        var types = new List<System.Type>();
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (type.IsAbstract || !typeof(XEntity).IsAssignableFrom(type))
                continue;
            if (type.GetCustomAttributes(typeof(Initialize), true)
                .Cast<Initialize>()
                .Any(attribute => attribute.InstallType == InstallType.Startup))
                types.Add(type);
        }

        XEntityManager.GetSingleton().Startup(types);
    }

    /// <summary>Destroys runtime entities only when the entire plugin shuts down.</summary>
    private void UninstallEntities()
    {
        XEntityManager.GetSingleton().Shutdown();
    }

    /// <summary>Installs startup modules selected by the product configuration.</summary>
    private void InstallSystems()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        foreach (var row in Config.Excel.functionSystemConfig.Values)
        {
            if (row.InstallOnStartup != 0)
                Load(assembly.GetType(row.ClassType, true));
        }
    }

    /// <summary>Stops every module owned by this plugin.</summary>
    private void UninstallSystems()
    {
        UnloadAll();
    }

    /// <summary>Finds a configured runtime type without throwing for an ordinary missing entry.</summary>
    /// <param name="type">The requested type.</param>
    /// <param name="configuration">The matching configuration entry.</param>
    /// <returns>Whether a matching concrete runtime module is configured.</returns>
    private bool TryGetFunctionSystem(System.Type type, out Config.FunctionSystem configuration)
    {
        configuration = null;
        if (type.IsAbstract || !typeof(RuntimeSystem).IsAssignableFrom(type))
            return false;

        configuration = Config.Excel.functionSystemConfig.Values.FirstOrDefault(row => row.ClassType == type.FullName);

        return configuration != null;
    }

    /// <summary>Loads the configured directory or bundle using the reference project's resource entry.</summary>
    /// <param name="complete">Receives the current startup result.</param>
    /// <returns>Whether a supported configuration load was accepted.</returns>
    private bool TryLoadConfigFilesAsync(System.Action<bool> complete)
    {
        var configure = XApp.GetSingleton().GetAppConfigure();
        if (!configure || string.IsNullOrWhiteSpace(configure.cfgBundle))
        {
            Debug.LogError("MINIWOW_CONFIG_SOURCE_MISSING");

            return false;
        }

#if !UNITY_EDITOR
        if (configure.bundleSource == AppBundleSource.Local)
        {
            Debug.LogError("MINIWOW_LOCAL_CONFIG_REQUIRES_EDITOR");

            return false;
        }
#endif
        XCoroutine.Run(LoadConfigBundleAsync(configure, startupGeneration, complete));

        return true;
    }

    /// <summary>Reads Unity assets on the main thread and waits without blocking the player loop.</summary>
    /// <param name="configure">The application's resource source and configuration path.</param>
    /// <param name="generation">Startup owning this request.</param>
    /// <param name="complete">Called after publication or a failure in the current startup.</param>
    /// <returns>The resource and parsing operation.</returns>
    private IEnumerator LoadConfigBundleAsync(XAppConfigure configure, int generation, System.Action<bool> complete)
    {
        Object[] assets = null;
#if UNITY_EDITOR
        if (configure.bundleSource == AppBundleSource.Local)
        {
            try
            {
                assets = LoadConfigDirectory<TextAsset>(configure.cfgBundle);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
            }
        }
        else
#endif
        {
            yield return XRes.LoadBundleAsync(configure.cfgBundle, bundle =>
            {
                if (generation != startupGeneration || !bundle)
                    return;

                try
                {
                    assets = bundle.LoadAllAssets();
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                }
            });
        }

        if (generation != startupGeneration || configState != ConfigState.Loading)
            yield break;

        Task job;
        try
        {
            pendingConfig = PrepareConfig(Assembly.GetExecutingAssembly(), assets);
            assets = null;
            job = Task.Run(pendingConfig.Parse);
        }
        catch (System.Exception exception)
        {
            pendingConfig = null;
            Debug.LogException(exception);
            complete(false);

            yield break;
        }

        while (!job.IsCompleted)
            yield return null;

        if (generation != startupGeneration || configState != ConfigState.Loading)
            yield break;

        var batch = pendingConfig;
        pendingConfig = null;

        complete(PublishConfig(batch));
    }

    /// <summary>Copies configuration bytes while the resource objects are accessible.</summary>
    /// <param name="assembly">Assembly containing generated table types.</param>
    /// <param name="assets">Resources supplied by the configured source.</param>
    /// <returns>A managed batch with no Unity object references.</returns>
    private ConfigBatch PrepareConfig(Assembly assembly, Object[] assets)
    {
        if (assets == null || assets.Length == 0)
            throw new InvalidDataException("Missing configuration assets.");

        var batch = new ConfigBatch();
        foreach (var resource in assets)
        {
            if (!(resource is TextAsset asset))
                continue;

            var type = assembly.GetType(GetConfigTypeName(asset.name));
            if (type != null && typeof(Config.IConfigData).IsAssignableFrom(type))
                batch.Add(type, asset.bytes);
        }

        return batch;
    }

    /// <summary>Validates all tables before changing any field and restores previous values on failure.</summary>
    /// <param name="batch">Finished configuration operation.</param>
    /// <returns>Whether the complete configuration is available.</returns>
    private bool PublishConfig(ConfigBatch batch)
    {
        var previous = new List<(FieldInfo field, object value)>();
        try
        {
            if (!TryGetExcelFields(out var fields))
                return false;

            var parsed = batch.GetTables();
            if (parsed.Count != fields.Count)
                throw new InvalidDataException("Incomplete configuration.");

            foreach (var pair in parsed)
            {
                if (!fields.TryGetValue(pair.Key, out var field) || !field.FieldType.IsInstanceOfType(pair.Value))
                    throw new InvalidDataException($"Invalid configuration field {pair.Key}.");
            }

            var systems = parsed[nameof(Config.Excel.functionSystemConfig)];
            ValidateStartupSystems((IReadOnlyDictionary<int, Config.FunctionSystem>)systems);

            foreach (var pair in parsed)
            {
                var field = fields[pair.Key];
                previous.Add((field, field.GetValue(null)));
                field.SetValue(null, pair.Value);
            }

            return true;
        }
        catch (System.Exception exception)
        {
            foreach (var entry in previous)
            {
                try
                {
                    entry.field.SetValue(null, entry.value);
                }
                catch (System.Exception rollbackError)
                {
                    Debug.LogException(rollbackError);
                }
            }

            Debug.LogException(exception);

            return false;
        }
    }

    /// <summary>Checks the configured startup entry points before publishing a new Excel generation.</summary>
    /// <param name="systems">Staged product system definitions.</param>
    private static void ValidateStartupSystems(IReadOnlyDictionary<int, Config.FunctionSystem> systems)
    {
        if (!systems.TryGetValue(Config.Excel.SYS_MASTER, out var master)
            || master.ClassType != typeof(MasterSystem).FullName || master.InstallOnStartup == 0 || master.Active == 0
            || !systems.TryGetValue(Config.Excel.SYS_LOGIN, out var login)
            || login.ClassType != typeof(LoginSystem).FullName || login.InstallOnStartup == 0 || login.Active == 0)
            throw new InvalidDataException("Missing active startup coordinator or login system.");

        var assembly = Assembly.GetExecutingAssembly();
        var names = new HashSet<string>();
        foreach (var pair in systems)
        {
            var row = pair.Value;
            if (row.ID != pair.Key || !names.Add(row.ClassType))
                throw new InvalidDataException($"Invalid system entry {pair.Key}.");

            if (row.InstallOnStartup == 0)
                continue;

            var type = assembly.GetType(row.ClassType, true);
            if (type.IsAbstract || !typeof(RuntimeSystem).IsAssignableFrom(type))
                throw new InvalidDataException($"Invalid startup system {row.ClassType}.");
        }
    }

    /// <summary>Collects the public static readonly fields generated by the Excel exporter.</summary>
    /// <param name="fields">Fields indexed by their generated names.</param>
    /// <returns>Whether the assembly contains configuration targets.</returns>
    private bool TryGetExcelFields(out Dictionary<string, FieldInfo> fields)
    {
        fields = new Dictionary<string, FieldInfo>();
        foreach (var field in typeof(Config.Excel).GetFields())
        {
            if (field.IsPublic && field.IsStatic && field.IsInitOnly)
                fields.Add(field.Name, field);
        }

        return fields.Count > 0;
    }

    /// <summary>Resolves the generated configuration namespace from a resource name.</summary>
    /// <param name="name">Text asset name without its extension.</param>
    /// <returns>The generated configuration type name.</returns>
    private string GetConfigTypeName(string name)
    {
        return $"Config.{name}";
    }

#if UNITY_EDITOR
    /// <summary>Provides synchronous configuration previews for the existing editor inspection tools.</summary>
    /// <param name="assembly">Generated configuration assembly.</param>
    /// <param name="assets">Local preview assets.</param>
    /// <returns>Whether all preview fields were installed.</returns>
    private bool ReadConfigFiles(Assembly assembly, Object[] assets)
    {
        if (configState != ConfigState.Stopped || assets == null || assets.Length == 0)
            return false;

        var batch = PrepareConfig(assembly, assets);
        batch.Parse();

        return PublishConfig(batch);
    }

    /// <summary>Reads local configuration resources through the Unity asset database.</summary>
    /// <typeparam name="T">The configuration resource type.</typeparam>
    /// <param name="path">Directory from the application configuration.</param>
    /// <returns>Resources or an empty array for a missing directory.</returns>
    private T[] LoadConfigDirectory<T>(string path) where T : Object
    {
        var assets = new List<T>();
        if (Directory.Exists(path))
        {
            var files = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { path });
            foreach (var file in files)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(file);
                var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
                if (asset)
                    assets.Add(asset);
            }
        }

        return assets.ToArray();
    }
#endif

    /// <summary>Owns one ordered parse, including any error after the initiating coroutine stops.</summary>
    private sealed class ConfigBatch
    {
        /// <summary>Generated types and independent byte arrays in resource order.</summary>
        private readonly List<(System.Type type, byte[] bytes)> input = new List<(System.Type, byte[])>();

        /// <summary>Unpublished tables indexed by generated Excel field name.</summary>
        private readonly Dictionary<string, object> tables = new Dictionary<string, object>();

        /// <summary>Stop between tables when the plugin shuts down.</summary>
        private volatile bool cancelled;

        /// <summary>Observed on the worker even if the main coroutine has been stopped.</summary>
        private System.Exception failure;

        /// <summary>Stages an independent configuration payload before dispatch.</summary>
        /// <param name="type">Generated table type.</param>
        /// <param name="bytes">Original UTF-8 payload.</param>
        public void Add(System.Type type, byte[] bytes)
        {
            input.Add((type, bytes));
        }

        /// <summary>Stops parsing at the next table boundary without waiting for the worker.</summary>
        public void Cancel()
        {
            cancelled = true;
        }

        /// <summary>Parses managed input in order without accessing Unity or publishing any result.</summary>
        public void Parse()
        {
            try
            {
                var encoding = new System.Text.UTF8Encoding(false, true);
                var serializer = JsonSerializer.CreateDefault();
                serializer.CheckAdditionalContent = true;
                for (int i = 0; i < input.Count && !cancelled; i++)
                {
                    var type = input[i].type;
                    var text = encoding.GetString(input[i].bytes);
                    input[i] = default;

                    using var reader = new ConfigReader(text);
                    var table = (Config.IConfigData)serializer.Deserialize(reader, type);
                    string name = char.ToLowerInvariant(type.Name[0]) + type.Name.Substring(1);
                    if (table?.GetName() != name)
                        throw new InvalidDataException($"Invalid configuration name for {type.Name}.");

                    var data = (IDictionary)table.GetData();
                    if (data == null)
                        throw new InvalidDataException($"Missing configuration data for {type.Name}.");

                    foreach (var value in data.Values)
                    {
                        if (value == null)
                            throw new InvalidDataException($"Null configuration row in {type.Name}.");
                    }

                    tables.Add(name, data);
                }
            }
            catch (System.Exception exception)
            {
                failure = exception;
            }
            finally
            {
                input.Clear();
            }
        }

        /// <summary>Surfaces worker errors before exposing staged results to the publisher.</summary>
        /// <returns>Parsed tables after successful completion.</returns>
        public Dictionary<string, object> GetTables()
        {
            if (failure != null)
                throw new InvalidDataException("Configuration parsing failed.", failure);

            return tables;
        }
    }

    /// <summary>Rejects repeated primary keys before JSON.NET can overwrite a generated dictionary entry.</summary>
    private sealed class ConfigReader : JsonTextReader
    {
        /// <summary>Root members use the same case-insensitive matching as JSON.NET.</summary>
        private readonly HashSet<string> members = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>Numeric keys in the current data object.</summary>
        private readonly HashSet<int> keys = new HashSet<int>();

        /// <summary>Opens one generated table.</summary>
        /// <param name="text">Decoded configuration document.</param>
        public ConfigReader(string text) : base(new StringReader(text))
        {
        }

        /// <summary>Checks keys at the row level without materializing a JSON tree.</summary>
        /// <returns>Whether the reader advanced to a token.</returns>
        public override bool Read()
        {
            if (!base.Read())
                return false;

            if (TokenType == JsonToken.PropertyName && Depth == 1 && !members.Add((string)Value))
                throw new InvalidDataException($"Duplicate configuration member {Value}.");

            if (TokenType == JsonToken.PropertyName && Depth == 2)
            {
                if (!int.TryParse((string)Value, out int id) || !keys.Add(id))
                    throw new InvalidDataException($"Invalid or duplicate configuration key {Value}.");
            }

            return true;
        }
    }
}

/// <summary>Loads future widgets through the existing framework resource layer.</summary>
public sealed class GameUILoader : UILoader
{
    /// <summary>Loads a resource by its compile-time type.</summary>
    /// <param name="path">Resource path.</param>
    /// <param name="done">Completion callback.</param>
    /// <returns>The loading coroutine.</returns>
    public Coroutine LoadAsync<T>(string path, System.Action<Object> done) where T : Object
    {
        return Oathx.Bundle.Assets.XRes.LoadAsync<T>(path, done);
    }

    /// <summary>Loads a resource by its runtime type.</summary>
    /// <param name="path">Resource path.</param>
    /// <param name="type">Resource type.</param>
    /// <param name="done">Completion callback.</param>
    /// <returns>The loading coroutine.</returns>
    public Coroutine LoadAsync(string path, System.Type type, System.Action<Object> done)
    {
        return Oathx.Bundle.Assets.XRes.LoadAsync(path, type, done);
    }
}

/// <summary>Adapts widget intentions to synchronous plugin events or the application event queue.</summary>
public sealed class GameUISender : UISender
{
    /// <summary>Immediately dispatches application events through the plugin utility.</summary>
    /// <param name="request">The widget intention.</param>
    /// <returns>Whether the request implements the application event contract.</returns>
    public bool Send(IUIRequest request)
    {
        return request is IEvent message && XPluginUtility.FireEvent(message);
    }

    /// <summary>Queues valid application events through the existing event loop.</summary>
    /// <param name="request">The widget intention.</param>
    /// <returns>Whether the application accepted the event.</returns>
    public bool Post(IUIRequest request)
    {
        return request is IEvent message && XPluginUtility.PostEvent(message);
    }
}
