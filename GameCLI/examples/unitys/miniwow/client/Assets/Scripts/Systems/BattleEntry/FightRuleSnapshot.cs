using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Retains detached local resolution inputs for edits within one match response.</summary>
internal sealed class FightRuleSnapshot
{
    /// <summary>Frozen stage outcome and reward rules.</summary>
    internal Config.FightRule rule
    { get; private set; }

    /// <summary>Frozen lane damage, display order and pacing.</summary>
    internal Config.FightLane[] lanes
    { get; private set; }

    /// <summary>Frozen enemy formations and health.</summary>
    internal Config.FightWave[] waves
    { get; private set; }

    /// <summary>Frozen model attributes and action selection inputs.</summary>
    internal IReadOnlyDictionary<int, Config.FightModel> models
    { get; private set; }

    /// <summary>Frozen hit counts used by result generation.</summary>
    internal IReadOnlyDictionary<int, Config.FightPlay> plays
    { get; private set; }

    /// <summary>Original-unit owned attributes frozen at the same boundary as rules and playback.</summary>
    internal IReadOnlyDictionary<int, BlacksmithAttributes> attributes
    { get; private set; } = new Dictionary<int, BlacksmithAttributes>();

    /// <summary>Copies the current product configuration exactly once at match creation.</summary>
    /// <param name="stageId">Requested stage.</param>
    internal FightRuleSnapshot(int stageId)
    {
        rule = Copy(Config.Excel.fightRuleConfig[stageId]);
        lanes = Copy(Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == stageId)
            .OrderBy(row => row.Lane).ToArray());
        waves = Copy(Config.Excel.fightWaveConfig.Values.Where(row => row.StageID == stageId)
            .OrderBy(row => row.Wave).ToArray());
        models = Copy(Config.Excel.fightModelConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        plays = Copy(Config.Excel.fightPlayConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
    }

    /// <summary>Freezes owned attribute inputs without retaining caller-owned arrays or equipment identities.</summary>
    /// <param name="stageId">Selected configured stage.</param>
    /// <param name="owned">Detached original-unit attribute inputs.</param>
    internal FightRuleSnapshot(int stageId, BlacksmithAttributes[] owned) : this(stageId)
    {
        attributes = Copy(owned.ToDictionary(row => row.heroId, row => row));
    }

    /// <summary>Copies frozen inputs without reading subsequently installed configuration.</summary>
    /// <param name="original">Previously captured match inputs.</param>
    private FightRuleSnapshot(FightRuleSnapshot original)
    {
        rule = Copy(original.rule);
        lanes = Copy(original.lanes);
        waves = Copy(original.waves);
        models = Copy(original.models.ToDictionary(pair => pair.Key, pair => pair.Value));
        plays = Copy(original.plays.ToDictionary(pair => pair.Key, pair => pair.Value));
        attributes = Copy(original.attributes.ToDictionary(pair => pair.Key, pair => pair.Value));
    }

    /// <summary>Creates independent calculation inputs for a new owner of the same attempt.</summary>
    /// <returns>A detached copy of the original configuration snapshot.</returns>
    internal FightRuleSnapshot Capture()
    {
        return new FightRuleSnapshot(this);
    }

    /// <summary>Uses generated JSON contracts to copy nested mutable configuration lists.</summary>
    /// <typeparam name="T">Actual generated configuration type.</typeparam>
    /// <param name="value">Current configuration input.</param>
    /// <returns>Detached configuration values.</returns>
    private static T Copy<T>(T value)
    {
        return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value));
    }
}
