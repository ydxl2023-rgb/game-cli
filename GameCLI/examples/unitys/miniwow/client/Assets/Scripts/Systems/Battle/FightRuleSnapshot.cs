using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Retains detached local resolution inputs for edits within one match response.</summary>
internal sealed class FightRuleSnapshot
{
    /// <summary>Equipment contributions keyed by the same source attribute types as battle effects.</summary>
    internal Dictionary<int, Dictionary<int, int>> bonuses
    { get; private set; } = new Dictionary<int, Dictionary<int, int>>();

    /// <summary>Original fixed or random battle classification.</summary>
    internal FightMode mode
    { get; private set; }

    /// <summary>Actual exploration event instance that owns this random attempt.</summary>
    internal string eventId
    { get; private set; }

    /// <summary>Original exploration event definition.</summary>
    internal int defId
    { get; private set; }

    /// <summary>Potential drops for every wave before deployment changes or combat losses.</summary>
    internal FightMaterialDrops materialDrops
    { get; private set; }

    /// <summary>Village tax percentage captured for this attempt.</summary>
    internal int taxRate
    { get; private set; }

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

    /// <summary>Original projectile paths frozen only for new generic battle reports.</summary>
    internal IReadOnlyDictionary<int, Config.FightProjectile> projectiles
    { get; private set; } = new Dictionary<int, Config.FightProjectile>();

    /// <summary>Original skill definitions frozen for generic resolution.</summary>
    internal IReadOnlyDictionary<int, Config.FightSkill> skills
    { get; private set; } = new Dictionary<int, Config.FightSkill>();

    /// <summary>Original ordered effect parameters frozen for generic resolution.</summary>
    internal IReadOnlyDictionary<int, Config.FightSkillEffect> skillEffects
    { get; private set; } = new Dictionary<int, Config.FightSkillEffect>();

    /// <summary>Original state trigger, stacking and finish definitions.</summary>
    internal IReadOnlyDictionary<int, Config.FightBuff> buffs
    { get; private set; } = new Dictionary<int, Config.FightBuff>();

    /// <summary>Actual learned skills and source monster skill lists.</summary>
    internal IReadOnlyDictionary<int, Config.FightModelSkill> modelSkills
    { get; private set; } = new Dictionary<int, Config.FightModelSkill>();

    /// <summary>Original state particle and attachment definitions.</summary>
    internal IReadOnlyDictionary<int, Config.FightBuffPlay> buffPlays
    { get; private set; } = new Dictionary<int, Config.FightBuffPlay>();

    /// <summary>Original state text and icon definitions.</summary>
    internal IReadOnlyDictionary<int, Config.FightBuffShow> buffShows
    { get; private set; } = new Dictionary<int, Config.FightBuffShow>();

    /// <summary>Original-unit owned attributes frozen at the same boundary as rules and playback.</summary>
    internal IReadOnlyDictionary<int, BlacksmithAttributes> attributes
    { get; private set; } = new Dictionary<int, BlacksmithAttributes>();

    /// <summary>Copies the current product configuration exactly once at match creation.</summary>
    /// <param name="stageId">Requested stage.</param>
    internal FightRuleSnapshot(int stageId) : this(stageId, (FightMode)Config.Excel.battleEntryConfig[stageId].Mode)
    {
    }

    /// <summary>Capture the same wave inputs for a dungeon or a manor encounter.</summary>
    /// <param name="stageId">Original battle identity.</param>
    /// <param name="classification">Owning settlement system.</param>
    /// <param name="party">Owned participants for a fixed lineup, if supplied.</param>
    private FightRuleSnapshot(int stageId, FightMode classification, BlacksmithAttributes[] party = null)
    {
        mode = classification;
        rule = Copy(Config.Excel.fightRuleConfig[stageId]);
        lanes = Copy(Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == stageId)
            .OrderBy(row => row.Lane).ToArray());
        waves = Copy(Config.Excel.fightWaveConfig.Values.Where(row => row.StageID == stageId)
            .OrderBy(row => row.Wave).ToArray());
        // Fixed stages can only rearrange the captured party against the three authored lineups.
        var roster = mode == FightMode.Fixed && party != null
            ? new HashSet<int>(waves.SelectMany(row => row.Monsters.Concat(row.MiddleMonsters)
                .Concat(row.LowerMonsters)).Concat(party.Select(hero => hero.heroId)))
            : null;
        models = Copy(Config.Excel.fightModelConfig.Where(pair => roster == null || roster.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value));
        plays = Copy(Config.Excel.fightPlayConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        if (rule.Version >= 4)
            FreezeMechanics();

        if (mode == FightMode.Random || mode == FightMode.MysticRealm)
            FreezeRandomWaves();
    }

    /// <summary>Freeze a realm battle without installing an ordinary dungeon entry.</summary>
    /// <param name="battle">Configured realm battle.</param>
    /// <param name="owned">Original hero attributes in deployment order.</param>
    internal FightRuleSnapshot(Config.MysticRealmBattle battle, BlacksmithAttributes[] owned)
        : this(battle.ID, FightMode.MysticRealm)
    {
        defId = battle.ID;
        attributes = Copy(owned.ToDictionary(row => row.heroId, row => row));
        FreezeLearnedSkills();
    }

    /// <summary>Freezes owned attribute inputs without retaining caller-owned arrays or equipment identities.</summary>
    /// <param name="stageId">Selected configured stage.</param>
    /// <param name="owned">Detached original-unit attribute inputs.</param>
    internal FightRuleSnapshot(int stageId, BlacksmithAttributes[] owned)
        : this(stageId, (FightMode)Config.Excel.battleEntryConfig[stageId].Mode, owned)
    {
        attributes = Copy(owned.ToDictionary(row => row.heroId, row => row));
        FreezeLearnedSkills();
    }

    /// <summary>Captures both sides of an immediate duel without loading stage waves or rewards.</summary>
    /// <param name="calculation">Shared numerical normalization and skill rules.</param>
    /// <param name="owned">Current player attributes in confirmed deployment order.</param>
    /// <param name="duelMode">Source roster owning the opposing side.</param>
    internal FightRuleSnapshot(Config.FightRule calculation, BlacksmithAttributes[] owned, FightMode duelMode)
    {
        mode = duelMode;
        rule = calculation;
        models = Config.Excel.fightModelConfig;
        plays = Config.Excel.fightPlayConfig;
        projectiles = Config.Excel.fightProjectileConfig;
        skills = Config.Excel.fightSkillConfig;
        skillEffects = Config.Excel.fightSkillEffectConfig;
        buffs = Config.Excel.fightBuffConfig;
        modelSkills = Config.Excel.fightModelSkillConfig;
        buffPlays = Config.Excel.fightBuffPlayConfig;
        buffShows = Config.Excel.fightBuffShowConfig;
        attributes = Copy(owned.ToDictionary(row => row.heroId, row => row));

        FreezeLearnedSkills();
    }

    /// <summary>Captures the existing v3 rule and original models for a single exploration encounter.</summary>
    /// <param name="definition">Actual original exploration event.</param>
    /// <param name="owned">The event owner's real original-unit attributes.</param>
    /// <param name="receiptId">Unique accepted dispatch event identity.</param>
    internal FightRuleSnapshot(Config.ExploreDispatchEvent definition, BlacksmithAttributes owned, string receiptId)
    {
        mode = FightMode.Hunting;
        eventId = receiptId;
        defId = definition.ID;
        rule = Copy(Config.Excel.fightRuleConfig[Config.Excel.exploreDispatchSettingConfig[1].HuntingRuleID]);
        lanes = Array.Empty<Config.FightLane>();
        waves = Array.Empty<Config.FightWave>();
        models = Copy(Config.Excel.fightModelConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        plays = Copy(Config.Excel.fightPlayConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        attributes = Copy(new Dictionary<int, BlacksmithAttributes> { { owned.heroId, owned } });
        FreezeLearnedSkills();
    }

    /// <summary>Captures the actual exploration event and village tax with the random encounter.</summary>
    /// <param name="stageId">Configured random battle.</param>
    /// <param name="owned">Actual equipment attribute inputs.</param>
    /// <param name="randomEvent">Actual detached discovery instance.</param>
    /// <param name="rate">Current village tax percentage.</param>
    internal FightRuleSnapshot(int stageId, BlacksmithAttributes[] owned, ExploreRandomEventSave randomEvent,
        int rate) : this(stageId, owned)
    {
        eventId = randomEvent.eventId;
        defId = randomEvent.defId;
        taxRate = rate;
        materialDrops = FightMaterialDrops.Freeze(this, Config.Excel.exploreRandomEventConfig[defId]);
    }

    /// <summary>Copies frozen inputs without reading subsequently installed configuration.</summary>
    /// <param name="original">Previously captured match inputs.</param>
    private FightRuleSnapshot(FightRuleSnapshot original)
    {
        mode = original.mode;
        bonuses = Copy(original.bonuses);
        eventId = original.eventId;
        defId = original.defId;
        taxRate = original.taxRate;
        materialDrops = Copy(original.materialDrops);
        rule = Copy(original.rule);
        lanes = Copy(original.lanes);
        waves = Copy(original.waves);
        models = Copy(original.models.ToDictionary(pair => pair.Key, pair => pair.Value));
        plays = Copy(original.plays.ToDictionary(pair => pair.Key, pair => pair.Value));
        projectiles = Copy(original.projectiles.ToDictionary(pair => pair.Key, pair => pair.Value));
        attributes = Copy(original.attributes.ToDictionary(pair => pair.Key, pair => pair.Value));
        skills = Copy(original.skills.ToDictionary(pair => pair.Key, pair => pair.Value));
        skillEffects = Copy(original.skillEffects.ToDictionary(pair => pair.Key, pair => pair.Value));
        buffs = Copy(original.buffs.ToDictionary(pair => pair.Key, pair => pair.Value));
        modelSkills = Copy(original.modelSkills.ToDictionary(pair => pair.Key, pair => pair.Value));
        buffPlays = Copy(original.buffPlays.ToDictionary(pair => pair.Key, pair => pair.Value));
        buffShows = Copy(original.buffShows.ToDictionary(pair => pair.Key, pair => pair.Value));

    }

    /// <summary>Creates independent calculation inputs for a new owner of the same attempt.</summary>
    /// <returns>A detached copy of the original configuration snapshot.</returns>
    internal FightRuleSnapshot Capture()
    {
        return new FightRuleSnapshot(this);
    }

    /// <summary>Checks whether the single-skill v3 model can represent an owner's learned set.</summary>
    /// <param name="heroId">Frozen owned identity.</param>
    /// <returns>True for a new skill or a replacement version.</returns>
    internal bool NeedsSkillEffects(int heroId)
    {
        var learned = attributes[heroId].skillIds;

        return bonuses.ContainsKey(heroId)
            || learned != null && (learned.Length != 1 || learned[0] != models[heroId].SkillID);
    }

    /// <summary>Keeps v3 single-skill inputs until a learned set needs the shared effect resolver.</summary>
    private void FreezeLearnedSkills()
    {
        foreach (var hero in attributes.Values)
        {
            var values = new Dictionary<int, int>();
            foreach (var pair in hero.modifiers)
            {
                // Base attributes and their percentages were already combined with star progression.
                if (pair.Value == 0 || pair.Key == 4100 || pair.Key == 4101 || pair.Key == 4107
                    || pair.Key == 4112 || pair.Key == 4113 || pair.Key == 4114)
                    continue;

                int type = Config.Excel.blacksmithAttributeConfig[pair.Key].TypeID;
                values.Add(type, pair.Value);
            }
            if (values.Count > 0)
                bonuses.Add(hero.heroId, values);
        }

        if (rule.Version == 3 && attributes.Keys.Any(NeedsSkillEffects))
            FreezeMechanics();

        // Arena mirrors can have different stars. Each instance carries its own learned set.
        if (mode == FightMode.Arena || mode == FightMode.Tower || mode == FightMode.ManorCampaign
            || modelSkills.Count == 0)
            return;

        foreach (var hero in attributes.Values)
        {
            if (hero.skillIds == null)
                continue;

            var learned = modelSkills[hero.heroId].SkillIDs;
            learned.Clear();
            learned.AddRange(hero.skillIds);
        }
    }

    /// <summary>Copies authored generic mechanics for encounters requiring the effect resolver.</summary>
    private void FreezeMechanics()
    {
        projectiles = Copy(Config.Excel.fightProjectileConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        skills = Copy(Config.Excel.fightSkillConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        skillEffects = Copy(Config.Excel.fightSkillEffectConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        buffs = Copy(Config.Excel.fightBuffConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        modelSkills = Copy(Config.Excel.fightModelSkillConfig.Where(pair => mode != FightMode.Fixed
            || models.ContainsKey(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value));
        buffPlays = Copy(Config.Excel.fightBuffPlayConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
        buffShows = Copy(Config.Excel.fightBuffShowConfig.ToDictionary(pair => pair.Key, pair => pair.Value));
    }

    /// <summary>Draws each original lane and wave once before any deployment editing or playback.</summary>
    private void FreezeRandomWaves()
    {
        var random = new Random(Guid.NewGuid().GetHashCode());
        for (int index = 0; index < waves.Length; index++)
        {
            var wave = waves[index];
            if (wave.MinCount <= 0 || wave.MaxCount < wave.MinCount
                || wave.WaveRule < 1 || wave.WaveRule > 3)
                throw new InvalidOperationException("Invalid random dungeon wave range or rule.");

            var value = JObject.FromObject(wave);
            string[] names = { nameof(wave.Monsters), nameof(wave.MiddleMonsters), nameof(wave.LowerMonsters) };
            foreach (string name in names)
            {
                int count = random.Next(wave.MinCount, checked(wave.MaxCount + 1));
                var lineup = new List<int>();
                for (int slot = 0; slot < count; slot++)
                {
                    bool elite = wave.WaveRule == 3 || wave.WaveRule == 2 && slot == 0;
                    lineup.Add(DrawMonster(elite ? wave.EliteMonsters : wave.NormalMonsters,
                        elite ? wave.EliteWeights : wave.NormalWeights, random));
                }
                value[name] = JArray.FromObject(lineup);
            }
            waves[index] = value.ToObject<Config.FightWave>();
        }
    }

    /// <summary>Uses original configured weights without altering any other product random stream.</summary>
    /// <param name="pool">Original monster identities in source order.</param>
    /// <param name="weights">Original nonnegative selection weights.</param>
    /// <param name="random">This encounter's local draw source.</param>
    /// <returns>One actual configured monster identity.</returns>
    private int DrawMonster(List<int> pool, List<int> weights, Random random)
    {
        if (pool.Count == 0 || pool.Count != weights.Count || weights.Any(weight => weight < 0)
            || weights.Sum() <= 0 || pool.Any(id => !models.ContainsKey(id)))
            throw new InvalidOperationException("Invalid original random dungeon monster pool.");

        int choice = random.Next(weights.Sum());
        for (int index = 0; index < pool.Count; index++)
        {
            choice -= weights[index];
            if (choice < 0)
                return pool[index];
        }

        throw new InvalidOperationException("Random dungeon monster selection did not resolve.");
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
