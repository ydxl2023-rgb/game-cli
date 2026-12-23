using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

/// <summary>Compares managed parser output against the original synchronous Player.</summary>
internal static class ConfigCheck
{
    /// <summary>Loads real input in one job and probes malformed key rejection independently.</summary>
    /// <param name="args">Generated resource directory and digest output.</param>
    public static void Main(string[] args)
    {
        Type batch = typeof(GamePlugin).GetNestedType("ConfigBatch", BindingFlags.NonPublic);
        var request = Activator.CreateInstance(batch);
        foreach (var path in Directory.GetFiles(args[0], "*.bytes").OrderBy(x => x))
        {
            var type = typeof(GamePlugin).Assembly.GetType("Config." + Path.GetFileNameWithoutExtension(path), true);
            batch.GetMethod("Add").Invoke(request, new object[] { type, File.ReadAllBytes(path) });
        }

        Task.Run(() => batch.GetMethod("Parse").Invoke(request, null)).Wait();
        var tables = (Dictionary<string, object>)batch.GetMethod("GetTables").Invoke(request, null);
        var validate = typeof(GamePlugin).GetMethod("ValidateStartupSystems", BindingFlags.NonPublic | BindingFlags.Static);
        var systems = (Dictionary<int, Config.FunctionSystem>)tables["functionSystemConfig"];
        validate.Invoke(null, new object[] { systems });

        RejectSystems(validate, new Dictionary<int, Config.FunctionSystem>());
        var copy = new Dictionary<int, Config.FunctionSystem>(systems);
        copy.Remove(Config.Excel.SYS_LOGIN);
        RejectSystems(validate, copy);
        copy[Config.Excel.SYS_LOGIN] = systems[Config.Excel.SYS_LOGIN];
        copy[999] = JsonConvert.DeserializeObject<Config.FunctionSystem>(
            "{\"ID\":999,\"ClassType\":\"MissingStartupSystem\",\"InstallOnStartup\":1}");
        RejectSystems(validate, copy);

        using var hash = System.Security.Cryptography.SHA256.Create();
        using var output = new StreamWriter(args[1]);
        foreach (var table in tables)
        {
            var json = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(table.Value));
            var digest = BitConverter.ToString(hash.ComputeHash(json));
            output.WriteLine($"{table.Key}\t{((IDictionary)table.Value).Count}\t{digest}");
        }

        Reject(batch, typeof(Config.LanguageConfig), "{\"name\":\"languageConfig\",\"data\":{\"1\":\"x\",\"01\":\"y\"}}",
            "duplicate configuration key");
        Reject(batch, typeof(Config.FunctionSystemConfig), "{\"name\":\"functionSystemConfig\",\"data\":{\"1\":null}}",
            "Null configuration row");
        Reject(batch, typeof(Config.LanguageConfig), "{\"name\":\"x\",\"NAME\":\"languageConfig\",\"data\":{}}",
            "Duplicate configuration member");
        Reject(batch, typeof(Config.LanguageConfig), "{\"name\":\"languageConfig\",\"data\":null}",
            "Missing configuration data");
    }

    /// <summary>Checks that invalid system configuration cannot proceed to publication.</summary>
    /// <param name="validate">Shipping system configuration check.</param>
    /// <param name="rows">Altered copy isolated from the real dictionary.</param>
    private static void RejectSystems(MethodInfo validate, Dictionary<int, Config.FunctionSystem> rows)
    {
        try
        {
            validate.Invoke(null, new object[] { rows });
            throw new Exception("Accepted invalid system configuration");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is InvalidDataException
            || ex.InnerException is TypeLoadException)
        {
            Console.WriteLine(ex.InnerException.Message);
        }
    }

    /// <summary>Verifies one specific parser failure before publication.</summary>
    /// <param name="batch">Private shipping batch type.</param>
    /// <param name="type">Generated configuration type.</param>
    /// <param name="json">Invalid JSON fixture.</param>
    /// <param name="expected">Expected failure message fragment.</param>
    private static void Reject(Type batch, Type type, string json, string expected)
    {
        var bad = Activator.CreateInstance(batch);
        batch.GetMethod("Add").Invoke(bad, new object[] { type, Encoding.UTF8.GetBytes(json) });
        batch.GetMethod("Parse").Invoke(bad, null);
        try
        {
            batch.GetMethod("GetTables").Invoke(bad, null);
            throw new Exception("Accepted invalid data " + json);
        }
        catch (TargetInvocationException ex) when (ex.GetBaseException().Message.Contains(expected))
        {
            Console.WriteLine(ex.GetBaseException().Message);
        }
    }
}
