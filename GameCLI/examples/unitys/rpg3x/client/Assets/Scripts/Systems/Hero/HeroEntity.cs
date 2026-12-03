using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;

/// <summary>Owns persistent hero progression independently of any fight or scene.</summary>
public sealed class HeroEntity : XEntity
{
    /// <summary>Owned progression; never returned directly.</summary>
    private HeroData state;

    /// <summary>Persistent identity supplied by the roster owner.</summary>
    public int heroId
    { get; private set; }

    /// <summary>Character configuration identity.</summary>
    public int configurationId
    { get; private set; }

    /// <summary>Current progression level.</summary>
    public int level
    {
        get { return state.level; }
    }

    /// <summary>Unspent experience within the current level.</summary>
    public long experience
    {
        get { return state.experience; }
    }

    /// <summary>Whether the roster has unlocked this hero.</summary>
    public bool unlocked
    {
        get { return state.unlocked; }
    }

    /// <summary>Create configured defaults without granting ownership or starting a fight.</summary>
    /// <param name="identity">Positive persistent hero identity.</param>
    /// <param name="characterId">Configured hero type.</param>
    /// <param name="initialLevel">Existing character attribute level.</param>
    public HeroEntity(int identity, int characterId, int initialLevel = 1) : base(identity)
    {
        if (identity <= 0)
            throw new ArgumentOutOfRangeException(nameof(identity));

        heroId = identity;
        configurationId = characterId;
        var character = GetCharacter();
        RequireLevel(initialLevel);
        state = new HeroData {
            heroId = identity,
            configurationId = characterId,
            level = initialLevel
        };
        foreach (var skillId in character.Skills)
            state.skills.Add(skillId, 1);

        foreach (var itemId in character.Equips)
        {
            var item = Config.Excel.itemConfig[itemId];
            state.equipment.Add(item.PartType, new JObject {
                ["propId"] = itemId,
                ["guid"] = Guid.NewGuid().ToString("N"),
                ["number"] = 1,
                ["level"] = 0,
                ["quality"] = 0
            });
        }

        foreach (var talentId in GetTalentSlots().Values)
            state.talents.Add(talentId, 0);

        Validate(state);
    }

    /// <summary>Export detached progression, including opaque rolled equipment data.</summary>
    /// <returns>A snapshot that may be edited without mutating this hero.</returns>
    public HeroData Capture()
    {
        return Copy(state);
    }

    /// <summary>Restore a complete snapshot after validating it without partial mutation.</summary>
    /// <param name="snapshot">Same-identity progression snapshot.</param>
    public void Restore(HeroData snapshot)
    {
        var candidate = Copy(snapshot);
        Validate(candidate);
        state = candidate;
        dirty = true;
    }

    /// <summary>Read the detached level template before equipment, talents or combat effects.</summary>
    /// <returns>Configured base attributes, not final combat properties.</returns>
    public Config.Attr GetBaseAttributes()
    {
        return JsonConvert.DeserializeObject<Config.Attr>(JsonConvert.SerializeObject(RequireLevel(level)));
    }

    /// <summary>Read configured sparse talent slots without exposing the configuration object.</summary>
    /// <returns>Slot to talent identifier mapping.</returns>
    public Dictionary<int, int> GetTalentSlots()
    {
        var slots = JToken.Parse(GetCharacter().Talents);
        if (slots is JArray array)
        {
            var result = new Dictionary<int, int>();
            for (var index = 0; index < array.Count; index++)
                result.Add(index + 1, (int)array[index]);

            return result;
        }

        return slots.ToObject<Dictionary<int, int>>();
    }

    /// <summary>Grant persistent ownership after the caller has authorized recruitment.</summary>
    /// <returns>Whether ownership changed.</returns>
    public bool Unlock()
    {
        if (unlocked)
            return false;

        state.unlocked = true;
        dirty = true;

        return true;
    }

    /// <summary>Apply earned experience and configured level thresholds atomically.</summary>
    /// <param name="amount">Nonnegative experience awarded by business settlement.</param>
    /// <returns>Whether progression changed.</returns>
    public bool AddExperience(long amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0)
            return false;

        var character = GetCharacter();
        if (!Config.Excel.attrConfig.ContainsKey(checked(character.Attr + level + 1)))
            return false;

        var candidate = Capture();
        candidate.experience = checked(candidate.experience + amount);
        while (true)
        {
            var cost = RequireLevel(candidate.level).MaxExp;
            if (cost <= 0)
                throw new InvalidOperationException("Experience threshold must be positive.");
            if (!Config.Excel.attrConfig.ContainsKey(checked(character.Attr + candidate.level + 1)))
            {
                candidate.experience = 0;
                break;
            }
            if (candidate.experience < cost)
                break;

            candidate.experience -= cost;
            candidate.level++;
        }

        if (candidate.level == level && candidate.experience == experience)
            return false;

        Restore(candidate);

        return true;
    }

    /// <summary>Apply an authorized level change and reset the experience remainder.</summary>
    /// <param name="nextLevel">Existing configured level.</param>
    /// <returns>Whether the level changed.</returns>
    public bool SetLevel(int nextLevel)
    {
        RequireLevel(nextLevel);
        if (nextLevel == level)
            return false;

        var candidate = Capture();
        candidate.level = nextLevel;
        candidate.experience = 0;
        Restore(candidate);

        return true;
    }

    /// <summary>Apply a learned skill level after external cost authorization.</summary>
    /// <param name="skillId">Character skill or configured talent-granted skill.</param>
    /// <param name="skillLevel">Existing skill attribute level.</param>
    /// <returns>Whether the stored level changed.</returns>
    public bool SetSkillLevel(int skillId, int skillLevel)
    {
        if (state.skills.TryGetValue(skillId, out var current) && current == skillLevel)
            return false;

        var candidate = Capture();
        candidate.skills[skillId] = skillLevel;
        Restore(candidate);

        return true;
    }

    /// <summary>Apply a talent level after external progression and cost authorization.</summary>
    /// <param name="talentId">Talent configured on this hero.</param>
    /// <param name="talentLevel">Zero or an existing configured talent rank.</param>
    /// <returns>Whether the stored rank changed.</returns>
    public bool SetTalentLevel(int talentId, int talentLevel)
    {
        if (state.talents.TryGetValue(talentId, out var current) && current == talentLevel)
            return false;

        var candidate = Capture();
        candidate.talents[talentId] = talentLevel;
        Restore(candidate);

        return true;
    }

    /// <summary>Equip a detached item schema without taking ownership from a backpack.</summary>
    /// <param name="partType">Configured equipment slot.</param>
    /// <param name="schema">Item identity and rolled data, preserved without executing effects.</param>
    /// <returns>Whether equipment changed.</returns>
    public bool SetEquipment(int partType, JObject schema)
    {
        if (state.equipment.TryGetValue(partType, out var current) && JToken.DeepEquals(current, schema))
            return false;

        var candidate = Capture();
        candidate.equipment[partType] = (JObject)schema.DeepClone();
        Restore(candidate);

        return true;
    }

    /// <summary>Remove a stored equipment slot without modifying any inventory.</summary>
    /// <param name="partType">Equipment slot to clear.</param>
    /// <returns>Whether equipment was removed.</returns>
    public bool RemoveEquipment(int partType)
    {
        if (!state.equipment.ContainsKey(partType))
            return false;

        state.equipment.Remove(partType);
        dirty = true;

        return true;
    }

    /// <summary>Require the configured playable character.</summary>
    /// <returns>Shared read-only configuration row.</returns>
    private Config.Character GetCharacter()
    {
        if (!Config.Excel.characterConfig.TryGetValue(configurationId, out var character) || character.Type != 1)
            throw new InvalidOperationException("Unknown hero character configuration.");

        return character;
    }

    /// <summary>Require a configured level without falling back to sample values.</summary>
    /// <param name="value">Requested positive level.</param>
    /// <returns>Shared attribute template.</returns>
    private Config.Attr RequireLevel(int value)
    {
        if (value <= 0 || !Config.Excel.attrConfig.TryGetValue(checked(GetCharacter().Attr + value), out var attr)
            || attr.Level != value)
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown hero level.");

        return attr;
    }

    /// <summary>Validate all progression before committing a replacement.</summary>
    /// <param name="candidate">Detached complete snapshot.</param>
    private void Validate(HeroData candidate)
    {
        if (candidate.version != HeroData.currentVersion || candidate.heroId != heroId
            || candidate.configurationId != configurationId)
            throw new InvalidOperationException("Hero snapshot version or identity mismatch.");

        var attr = RequireLevel(candidate.level);
        if (candidate.experience < 0 || attr.MaxExp <= 0 || candidate.experience >= attr.MaxExp)
            throw new InvalidOperationException("Invalid hero experience remainder.");

        var character = GetCharacter();
        if (!Config.Excel.attrConfig.ContainsKey(checked(character.Attr + candidate.level + 1))
            && candidate.experience != 0)
            throw new InvalidOperationException("Maximum-level experience must be zero.");

        var allowedSkills = new HashSet<int>(character.Skills.Concat(character.SkillList));
        var talents = new HashSet<int>(GetTalentSlots().Values);
        if (!talents.SetEquals(candidate.talents.Keys))
            throw new InvalidOperationException("Hero talent roster mismatch.");

        foreach (var pair in candidate.talents)
        {
            var talent = Config.Excel.talentConfig[pair.Key];
            if (pair.Value < 0 || pair.Value >= 100 || (pair.Value > 0
                && !Config.Excel.talentAttrConfig.ContainsKey(checked(talent.AttrId * 100 + pair.Value))))
                throw new InvalidOperationException("Unknown talent rank.");

            if (pair.Value > 0)
            {
                var effects = JArray.Parse(Config.Excel.talentAttrConfig[talent.AttrId * 100 + pair.Value].Effects);
                foreach (var effect in effects)
                {
                    if ((string)effect[0] == "AddSkill")
                        allowedSkills.Add((int)effect[1]);
                }
            }
        }

        foreach (var pair in candidate.skills)
        {
            if (!allowedSkills.Contains(pair.Key) || pair.Value <= 0 || pair.Value >= 100
                || !Config.Excel.skillConfig.TryGetValue(pair.Key, out var skill)
                || !Config.Excel.skillAttrConfig.ContainsKey(checked(skill.Attr * 100 + pair.Value)))
                throw new InvalidOperationException("Unknown or incompatible hero skill level.");
        }

        if (!character.Skills.All(candidate.skills.ContainsKey))
            throw new InvalidOperationException("Default hero skills cannot be omitted.");

        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in candidate.equipment)
        {
            var itemId = ReadItemInteger(pair.Value, "propId");
            var identity = (string)pair.Value["guid"];
            if (!Config.Excel.itemConfig.TryGetValue(itemId, out var item) || item.PartType != pair.Key
                || pair.Key <= 0 || string.IsNullOrWhiteSpace(identity) || !identities.Add(identity)
                || ReadItemInteger(pair.Value, "number") != 1 || ReadItemInteger(pair.Value, "level") < 0
                || ReadItemInteger(pair.Value, "quality") < 0)
                throw new InvalidOperationException("Invalid equipped item identity or slot.");

            if (item.ProfessionType.Count > 0 && !item.ProfessionType.Contains(character.ProfessionType))
                throw new InvalidOperationException("Equipment profession mismatch.");

            foreach (var ignored in item.IgnoreParts)
            {
                if (candidate.equipment.ContainsKey(ignored))
                    throw new InvalidOperationException("Equipment slots conflict.");
            }
        }
    }

    /// <summary>Reject lossy conversions in item identity and progression fields.</summary>
    /// <param name="schema">Detached item schema.</param>
    /// <param name="field">Required integer field.</param>
    /// <returns>The exact stored integer.</returns>
    private static int ReadItemInteger(JObject schema, string field)
    {
        var token = schema[field];
        if (token == null || token.Type != JTokenType.Integer)
            throw new InvalidOperationException("Item field must be an integer: " + field);

        return (int)token;
    }

    /// <summary>Deep-copy the complete persistence contract including nested item tokens.</summary>
    /// <param name="source">Snapshot to copy.</param>
    /// <returns>Detached progression.</returns>
    private static HeroData Copy(HeroData source)
    {
        return JsonConvert.DeserializeObject<HeroData>(JsonConvert.SerializeObject(source), new JsonSerializerSettings {
            FloatParseHandling = FloatParseHandling.Decimal
        });
    }
}

/// <summary>Versioned progression snapshot; equipment schemas preserve all original rolled fields.</summary>
public sealed class HeroData
{
    /// <summary>Supported persistence schema.</summary>
    public const int currentVersion = 1;

    /// <summary>Snapshot schema version.</summary>
    [JsonProperty(Required = Required.Always)]
    public int version
    { get; set; } = currentVersion;

    /// <summary>Persistent roster identity.</summary>
    [JsonProperty(Required = Required.Always)]
    public int heroId
    { get; set; }

    /// <summary>Character configuration identity.</summary>
    [JsonProperty(Required = Required.Always)]
    public int configurationId
    { get; set; }

    /// <summary>Progression level.</summary>
    [JsonProperty(Required = Required.Always)]
    public int level
    { get; set; }

    /// <summary>Unspent experience at this level.</summary>
    [JsonProperty(Required = Required.Always)]
    public long experience
    { get; set; }

    /// <summary>Persistent unlock state.</summary>
    [JsonProperty(Required = Required.Always)]
    public bool unlocked
    { get; set; }

    /// <summary>Learned skill IDs and ranks, without runtime cooldowns.</summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> skills
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Talent IDs and ranks; sparse display slots come from configuration.</summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> talents
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Equipment by part type; each schema is independently owned.</summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, JObject> equipment
    { get; set; } = new Dictionary<int, JObject>();
}
