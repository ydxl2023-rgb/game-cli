using Newtonsoft.Json;

/// <summary>Configured environmental effect applied by a skill timeline.</summary>
public enum HomeEnvironmentEffect
{
    /// <summary>No environmental operation.</summary>
    None,
    /// <summary>Remove a configured disaster fire.</summary>
    Extinguish,

    /// <summary>Stabilize an injured guest without completing hospital treatment.</summary>
    FirstAid
}

/// <summary>Data shared by the fixed simulation and its scene presentation.</summary>
public sealed class HomeEnvironmentSkill
{
    /// <summary>Environmental operation.</summary>
    public HomeEnvironmentEffect kind { get; set; }

    /// <summary>World-space area radius.</summary>
    public float radius { get; set; }

    /// <summary>Channel duration in simulation seconds.</summary>
    public float duration { get; set; }

    /// <summary>Maximum ground targeting distance.</summary>
    public float range { get; set; }

    /// <summary>Spatial particle prefab.</summary>
    public string effectPath { get; set; }

    /// <summary>Read an optional environment operation from the skill table.</summary>
    /// <param name="skillId">Configured skill identity.</param>
    /// <returns>Environment operation, or null for an ordinary combat skill.</returns>
    public static HomeEnvironmentSkill Read(int skillId)
    {
        var value = Config.Excel.skillConfig[skillId].EnvironmentEffect;

        return string.IsNullOrEmpty(value) ? null : JsonConvert.DeserializeObject<HomeEnvironmentSkill>(value);
    }
}
