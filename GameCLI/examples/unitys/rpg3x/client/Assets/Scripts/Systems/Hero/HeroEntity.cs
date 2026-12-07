using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// Owns persistent hero progression independently of any fight or scene.
/// </summary>
public sealed class HeroEntity : UnitEntity
{
    /// <summary>
    /// Current persistent progression level.
    /// </summary>
    private int currentLevel;

    /// <summary>
    /// Unspent experience at the current level.
    /// </summary>
    private long currentExperience;

    /// <summary>
    /// Persistent roster unlock state.
    /// </summary>
    private bool isUnlocked;

    /// <summary>
    /// Owned item entities indexed by equipment part.
    /// </summary>
    private Dictionary<int, ItemEntity> equipment;

    /// <summary>
    /// Owned learned skills indexed by configuration identity.
    /// </summary>
    private Dictionary<int, SkillEntity> skills;

    /// <summary>
    /// Owned talents, including rank-zero entries, indexed by configuration identity.
    /// </summary>
    private Dictionary<int, TalentEntity> talents;

    /// <summary>
    /// Persistent identity supplied by the roster owner.
    /// </summary>
    public int heroId
    { get; private set; }

    /// <summary>
    /// Current progression level.
    /// </summary>
    public override int level
    {
        get
        {
            return currentLevel;
        }
    }

    /// <summary>
    /// Unspent experience within the current level.
    /// </summary>
    public long experience
    {
        get
        {
            return currentExperience;
        }
    }

    /// <summary>
    /// Whether the roster has unlocked this hero.
    /// </summary>
    public bool unlocked
    {
        get
        {
            return isUnlocked;
        }
    }

    /// <summary>
    /// Create configured defaults without granting ownership or starting a fight.
    /// </summary>
    /// <param name="identity">Positive persistent hero identity.</param>
    /// <param name="characterId">Configured hero type.</param>
    /// <param name="initialLevel">Existing character attribute level.</param>
    public HeroEntity(int identity, int characterId, int initialLevel = 1) : base(identity, characterId)
    {
        heroId = identity;
        var character = GetCharacter();
        if (character.Type != 1)
            throw new InvalidOperationException("Character configuration is not a hero.");

        var initial = new HeroData
        {
            heroId = identity,
            configurationId = characterId,
            level = initialLevel
        };

        foreach (var skillId in character.Skills)
            initial.skills.Add(skillId, 1);

        foreach (var itemId in character.Equips)
        {
            var item = new ItemEntity(itemId);
            initial.equipment.Add(item.partType, ItemSchema.Write(item.Capture()));
        }

        foreach (var talentId in GetTalentSlots().Values)
            initial.talents.Add(talentId, 0);

        Install(initial);
    }

    /// <summary>
    /// Export detached progression, including opaque rolled equipment data.
    /// </summary>
    /// <returns>A snapshot that may be edited without mutating this hero.</returns>
    public HeroData Capture()
    {
        return new HeroData
        {
            heroId = heroId,
            configurationId = configurationId,
            level = level,
            experience = experience,
            unlocked = unlocked,
            equipment = equipment.ToDictionary(pair => pair.Key, pair => ItemSchema.Write(pair.Value.Capture())),
            skills = skills.ToDictionary(pair => pair.Key, pair => pair.Value.level),
            talents = talents.ToDictionary(pair => pair.Key, pair => pair.Value.level)
        };
    }

    /// <summary>
    /// Resolve default parts, equipped replacements and hidden parts like the original unit entity.
    /// </summary>
    /// <returns>A detached appearance description without scene objects.</returns>
    public UnitAvatar GetAvatar()
    {
        var character = GetCharacter();

        var avatar = new UnitAvatar
        {
            skeleton = character.Skeleton,
            overrideController = character.OverrideController,
            scale = character.MissingFields.Split(',').Contains("Scale") ? 1 : character.Scale,
            shadow = character.Shadow
        };

        var parts = new SortedDictionary<int, Config.Item>();
        foreach (var id in character.Equips)
        {
            var item = Config.Excel.itemConfig[id];
            parts[item.PartType] = item;
        }

        foreach (var item in equipment.Values)
            parts[item.partType] = Config.Excel.itemConfig[item.configurationId];

        foreach (var item in equipment.Values)
        {
            foreach (var part in Config.Excel.itemConfig[item.configurationId].IgnoreParts)
                parts.Remove(part);
        }

        foreach (var item in parts.Values)
        {
            // Main hand precedes off hand, which selects the combined weapon stance.
            if ((item.PartType == UnitEquipmentParts.weapon || item.PartType == UnitEquipmentParts.assistant)
                && !string.IsNullOrEmpty(item.OverrideController))
            {
                avatar.overrideController = item.OverrideController;
                avatar.armed = true;
            }

            var elements = JsonConvert.DeserializeObject<string[]>(item.Elements);
            if (item.BoneNogPoint == 0)
            {
                avatar.elements.AddRange(elements);
            }
            else
            {
                if (!avatar.attachments.TryGetValue(item.BoneNogPoint, out var attachments))
                {
                    attachments = new List<string>();
                    avatar.attachments.Add(item.BoneNogPoint, attachments);
                }

                attachments.AddRange(elements);
            }
        }

        return avatar;
    }

    /// <summary>
    /// Restore a complete snapshot after validating it without partial mutation.
    /// </summary>
    /// <param name="snapshot">Same-identity progression snapshot.</param>
    public void Restore(HeroData snapshot)
    {
        Install(Copy(snapshot));
        dirty = true;
    }

    /// <summary>
    /// Read owned equipment as independently editable snapshots.
    /// </summary>
    /// <returns>Item copies ordered by equipment part.</returns>
    public ItemEntity[] GetEquipment()
    {
        return equipment.OrderBy(pair => pair.Key).Select(pair => pair.Value.Copy()).ToArray();
    }

    /// <summary>
    /// Read one equipped item without allowing mutations to bypass hero validation.
    /// </summary>
    /// <param name="partType">Equipment part to query.</param>
    /// <param name="item">Detached item, or null when the slot is empty.</param>
    /// <returns>Whether the slot contains an item.</returns>
    public bool TryGetEquipment(int partType, out ItemEntity item)
    {
        item = null;
        if (!equipment.TryGetValue(partType, out var owned))
            return false;

        item = owned.Copy();

        return true;
    }

    /// <summary>
    /// Read learned skills without exposing owned mutable entities.
    /// </summary>
    /// <returns>Skill copies ordered by configuration identity.</returns>
    public SkillEntity[] GetSkills()
    {
        return skills.OrderBy(pair => pair.Key).Select(pair => pair.Value.Copy()).ToArray();
    }

    /// <summary>
    /// Read one learned skill as an independent snapshot.
    /// </summary>
    /// <param name="skillId">Skill configuration identity.</param>
    /// <param name="skill">Detached skill, or null when it has not been learned.</param>
    /// <returns>Whether the hero owns the skill.</returns>
    public bool TryGetSkill(int skillId, out SkillEntity skill)
    {
        skill = null;
        if (!skills.TryGetValue(skillId, out var owned))
            return false;

        skill = owned.Copy();

        return true;
    }

    /// <summary>
    /// Read all configured talent progression, including unlearned talents.
    /// </summary>
    /// <returns>Talent copies ordered by configuration identity.</returns>
    public TalentEntity[] GetTalents()
    {
        return talents.OrderBy(pair => pair.Key).Select(pair => pair.Value.Copy()).ToArray();
    }

    /// <summary>
    /// Read one configured talent as an independent snapshot.
    /// </summary>
    /// <param name="talentId">Talent configuration identity.</param>
    /// <param name="talent">Detached talent, or null when unavailable to this hero.</param>
    /// <returns>Whether the talent belongs to the hero roster.</returns>
    public bool TryGetTalent(int talentId, out TalentEntity talent)
    {
        talent = null;
        if (!talents.TryGetValue(talentId, out var owned))
            return false;

        talent = owned.Copy();

        return true;
    }

    /// <summary>
    /// Read configured sparse talent slots without exposing the configuration object.
    /// </summary>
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

    /// <summary>
    /// Grant persistent ownership after the caller has authorized recruitment.
    /// </summary>
    /// <returns>Whether ownership changed.</returns>
    public bool Unlock()
    {
        if (unlocked)
            return false;

        isUnlocked = true;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Apply earned experience and configured level thresholds atomically.
    /// </summary>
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

    /// <summary>
    /// Apply an authorized level change and reset the experience remainder.
    /// </summary>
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

    /// <summary>
    /// Apply a learned skill level after external cost authorization.
    /// </summary>
    /// <param name="skillId">Character skill or configured talent-granted skill.</param>
    /// <param name="skillLevel">Existing skill attribute level.</param>
    /// <returns>Whether the stored level changed.</returns>
    public bool SetSkillLevel(int skillId, int skillLevel)
    {
        if (skills.TryGetValue(skillId, out var current) && current.level == skillLevel)
            return false;

        var candidate = Capture();
        candidate.skills[skillId] = skillLevel;
        Restore(candidate);

        return true;
    }

    /// <summary>
    /// Apply a talent level after external progression and cost authorization.
    /// </summary>
    /// <param name="talentId">Talent configured on this hero.</param>
    /// <param name="talentLevel">Zero or an existing configured talent rank.</param>
    /// <returns>Whether the stored rank changed.</returns>
    public bool SetTalentLevel(int talentId, int talentLevel)
    {
        if (talents.TryGetValue(talentId, out var current) && current.level == talentLevel)
            return false;

        var candidate = Capture();
        candidate.talents[talentId] = talentLevel;
        Restore(candidate);

        return true;
    }

    /// <summary>
    /// Equip a copy of an item after validating profession, slot and persistent identity.
    /// </summary>
    /// <param name="partType">Configured equipment slot.</param>
    /// <param name="item">Item snapshot; the caller retains ownership of its instance.</param>
    /// <returns>Whether equipment changed.</returns>
    public bool SetEquipment(int partType, ItemEntity item)
    {
        var schema = ItemSchema.Write(item.Capture());
        if (equipment.TryGetValue(partType, out var current)
            && JToken.DeepEquals(ItemSchema.Write(current.Capture()), schema))
            return false;

        var candidate = Capture();
        candidate.equipment[partType] = schema;
        Restore(candidate);

        return true;
    }

    /// <summary>
    /// Import legacy equipment schemas at the compatibility boundary.
    /// </summary>
    /// <param name="partType">Configured equipment slot.</param>
    /// <param name="schema">Complete legacy item schema.</param>
    /// <returns>Whether equipment changed.</returns>
    public bool SetEquipment(int partType, JObject schema)
    {
        return SetEquipment(partType, new ItemEntity(ItemSchema.Read(schema)));
    }

    /// <summary>
    /// Remove a stored equipment slot without modifying any inventory.
    /// </summary>
    /// <param name="partType">Equipment slot to clear.</param>
    /// <returns>Whether equipment was removed.</returns>
    public bool RemoveEquipment(int partType)
    {
        if (!equipment.ContainsKey(partType))
            return false;

        var candidate = Capture();
        candidate.equipment.Remove(partType);
        Restore(candidate);

        return true;
    }

    /// <summary>
    /// Prepare every child and property before atomically replacing the owned graph.
    /// </summary>
    /// <param name="candidate">Detached progression snapshot.</param>
    private void Install(HeroData candidate)
    {
        var nextEquipment = candidate.equipment.ToDictionary(
            pair => pair.Key, pair => new ItemEntity(ItemSchema.Read(pair.Value)));
        var nextSkills = candidate.skills.ToDictionary(pair => pair.Key, pair => new SkillEntity(pair.Key, pair.Value));
        var nextTalents = candidate.talents.ToDictionary(
            pair => pair.Key, pair => new TalentEntity(pair.Key, pair.Value));
        Validate(candidate, nextEquipment, nextSkills, nextTalents);
        var properties = CreateProperties(candidate.level, candidate.experience);

        currentLevel = candidate.level;
        currentExperience = candidate.experience;
        isUnlocked = candidate.unlocked;
        equipment = nextEquipment;
        skills = nextSkills;
        talents = nextTalents;
        attrs = properties;
    }

    /// <summary>
    /// Validate all progression before committing a replacement.
    /// </summary>
    /// <param name="candidate">Detached complete snapshot.</param>
    /// <param name="nextEquipment">Validated candidate item entities.</param>
    /// <param name="nextSkills">Validated candidate skill entities.</param>
    /// <param name="nextTalents">Validated candidate talent entities.</param>
    private void Validate(HeroData candidate, Dictionary<int, ItemEntity> nextEquipment,
        Dictionary<int, SkillEntity> nextSkills, Dictionary<int, TalentEntity> nextTalents)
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

        foreach (var talent in nextTalents.Values)
        {
            if (talent.level == 0)
                continue;

            var effects = JArray.Parse(talent.GetAttributes().Effects);
            foreach (var effect in effects)
            {
                if ((string)effect[0] == "AddSkill")
                    allowedSkills.Add((int)effect[1]);
            }
        }

        foreach (var skillId in nextSkills.Keys)
        {
            if (!allowedSkills.Contains(skillId))
                throw new InvalidOperationException("Incompatible hero skill.");
        }

        if (!character.Skills.All(candidate.skills.ContainsKey))
            throw new InvalidOperationException("Default hero skills cannot be omitted.");

        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in nextEquipment)
        {
            var item = pair.Value;
            if (item.partType != pair.Key || pair.Key <= 0 || item.number != 1 || !identities.Add(item.guid))
                throw new InvalidOperationException("Invalid equipped item identity or slot.");

            var definition = item.GetConfiguration();
            if (definition.ProfessionType.Count > 0 && !definition.ProfessionType.Contains(character.ProfessionType))
                throw new InvalidOperationException("Equipment profession mismatch.");

            foreach (var ignored in definition.IgnoreParts)
            {
                if (nextEquipment.ContainsKey(ignored))
                    throw new InvalidOperationException("Equipment slots conflict.");
            }
        }
    }

    /// <summary>
    /// Deep-copy the complete persistence contract including nested item tokens.
    /// </summary>
    /// <param name="source">Snapshot to copy.</param>
    /// <returns>Detached progression.</returns>
    private static HeroData Copy(HeroData source)
    {
        return JsonConvert.DeserializeObject<HeroData>(JsonConvert.SerializeObject(source), new JsonSerializerSettings
        {
            FloatParseHandling = FloatParseHandling.Decimal
        });
    }
}

/// <summary>
/// Versioned progression snapshot; equipment schemas preserve all original rolled fields.
/// </summary>
public sealed class HeroData
{
    /// <summary>
    /// Supported persistence schema.
    /// </summary>
    public const int currentVersion = 1;

    /// <summary>
    /// Snapshot schema version.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int version
    { get; set; } = currentVersion;

    /// <summary>
    /// Persistent roster identity.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int heroId
    { get; set; }

    /// <summary>
    /// Character configuration identity.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int configurationId
    { get; set; }

    /// <summary>
    /// Progression level.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int level
    { get; set; }

    /// <summary>
    /// Unspent experience at this level.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public long experience
    { get; set; }

    /// <summary>
    /// Persistent unlock state.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public bool unlocked
    { get; set; }

    /// <summary>
    /// Learned skill IDs and ranks, without runtime cooldowns.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> skills
    { get; set; } = new Dictionary<int, int>();

    /// <summary>
    /// Talent IDs and ranks; sparse display slots come from configuration.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> talents
    { get; set; } = new Dictionary<int, int>();

    /// <summary>
    /// Equipment by part type; each schema is independently owned.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, JObject> equipment
    { get; set; } = new Dictionary<int, JObject>();
}
