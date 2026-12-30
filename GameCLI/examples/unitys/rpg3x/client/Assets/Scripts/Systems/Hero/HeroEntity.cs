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
    /// <summary>Committed appetite before the next simulation step.</summary>
    internal HeroNutrition nutrition
    { get; set; }

    /// <summary>Growth row for the current specialization and level.</summary>
    public Config.HeroGrowth growth
    {
        get
        {
            return HeroGrowth.Get(configurationId, level);
        }
    }

    /// <summary>Maximum satiety in whole points.</summary>
    public int satietyMax
    {
        get
        {
            return growth.Capacity;
        }
    }

    /// <summary>Percentage used by the town report for off-duty heroes.</summary>
    public int satietyPercent
    {
        get
        {
            return nutrition == null ? TownProducts.current.initial : nutrition.Percent();
        }
    }

    /// <summary>Satiety in whole points, including heroes still awaiting deployment.</summary>
    public int satiety
    {
        get
        {
            if (nutrition == null)
                return (satietyMax * TownProducts.current.initial) / 100;

            return (int)((long)nutrition.units * satietyMax / nutrition.capacity);
        }
    }

    /// <summary>Permanent rating independent of temporary combat modifiers.</summary>
    public int combatPower
    { get; private set; }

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

    /// <summary>Task that granted this individual hero.</summary>
    public int recruitTaskId
    { get; private set; }

    /// <summary>Whether this hero still needs treatment.</summary>
    public bool injured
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
            initial.equipment.Add(item.partType, item.Capture());
        }

        foreach (var talentId in GetTalentSlots().Values)
            initial.talents.Add(talentId, 0);

        Install(initial);
    }

    /// <summary>
    /// Initialize an out-of-battle hero directly from authoritative data.
    /// </summary>
    /// <param name="snapshot">Complete server-owned progression snapshot.</param>
    public HeroEntity(HeroData snapshot) : base(snapshot.heroId, snapshot.configurationId)
    {
        heroId = snapshot.heroId;
        Install(snapshot);
    }

    /// <summary>
    /// Export detached progression, including typed equipment, skills and talents.
    /// </summary>
    /// <returns>A snapshot that may be edited without mutating this hero.</returns>
    public HeroData Capture()
    {
        return new HeroData
        {
            heroId = heroId,
            recruitTaskId = recruitTaskId,
            injured = injured,
            configurationId = configurationId,
            level = level,
            experience = experience,
            unlocked = unlocked,
            equipment = equipment.ToDictionary(pair => pair.Key, pair => pair.Value.Capture()),
            skills = skills.ToDictionary(pair => pair.Key, pair => pair.Value.level),
            talents = talents.ToDictionary(pair => pair.Key, pair => pair.Value.level)
        };
    }

    /// <summary>
    /// Resolve default parts, equipped replacements and hidden parts like the original unit entity.
    /// </summary>
    /// <param name="weaponIds">Temporary hand equipment; null retains equipment and empty removes both hands.</param>
    /// <returns>A detached appearance description without scene objects.</returns>
    public UnitAvatar GetAvatar(IReadOnlyList<int> weaponIds = null)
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

        if (weaponIds != null)
        {
            parts.Remove(UnitEquipmentParts.weapon);
            parts.Remove(UnitEquipmentParts.assistant);
            foreach (int id in weaponIds)
            {
                var item = Config.Excel.itemConfig[id];
                parts[item.PartType] = item;
            }
        }

        var replacements = weaponIds == null
            ? equipment.Values.Select(item => Config.Excel.itemConfig[item.configurationId]).ToArray()
            : parts.Values.ToArray();
        foreach (var item in replacements)
        {
            foreach (var part in item.IgnoreParts)
                parts.Remove(part);
        }

        avatar.canBlock = parts.Values.Any(item => item.PartSubType == UnitEquipmentParts.shield);

        foreach (var item in parts.Values)
        {
            // Main hand precedes off hand, which selects the combined weapon stance.
            if ((item.PartType == UnitEquipmentParts.weapon || item.PartType == UnitEquipmentParts.assistant)
                && !string.IsNullOrEmpty(item.OverrideController))
            {
                avatar.overrideController = item.OverrideController;
                avatar.armed = true;
            }

            if (string.IsNullOrEmpty(item.Elements))
                continue;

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
        Install(snapshot);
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

        var candidate = Capture();
        if (AdvanceLevel(candidate, amount) == 0)
            return false;

        Restore(candidate);

        return true;
    }

    /// <summary>Apply a committed level without rebuilding equipment, talents or skill entities.</summary>
    /// <param name="progress">Server totals for this hero.</param>
    public void ApplyProgress(HeroProgress progress)
    {
        if (progress.level != level)
        {
            var properties = CreateProperties(progress.level, progress.experience);
            combatPower = ApplyStoredAttributes(properties, equipment, talents);
            attrs = properties;
            currentLevel = progress.level;
        }
        else
            SetProperty(attrs, UnitProperty.Experience, progress.experience);

        currentExperience = progress.experience;
    }

    /// <summary>Use the same class curve for local previews and authoritative SQL settlement.</summary>
    /// <param name="hero">Detached level and unspent experience.</param>
    /// <param name="amount">Experience allocated to this individual.</param>
    /// <returns>Experience consumed before reaching the configured level cap.</returns>
    public static long AdvanceLevel(HeroData hero, long amount)
    {
        int template = Config.Excel.characterConfig[hero.configurationId].Attr;
        long remaining = amount;
        while (remaining > 0 && Config.Excel.attrConfig.ContainsKey(template + hero.level + 1))
        {
            int cost = Config.Excel.attrConfig[template + hero.level].MaxExp;
            if (cost <= hero.experience)
                throw new InvalidOperationException("Invalid experience threshold or remainder.");

            long addition = Math.Min(remaining, cost - hero.experience);
            remaining -= addition;
            hero.experience += addition;

            if (hero.experience == cost)
            {
                hero.level++;
                hero.experience = 0;
            }
        }

        return amount - remaining;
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
    /// <returns>True after the supplied equipment snapshot has been installed.</returns>
    public bool SetEquipment(int partType, ItemEntity item)
    {
        var candidate = Capture();
        candidate.equipment[partType] = item.Capture();
        Restore(candidate);

        return true;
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

    /// <summary>Apply the server's confirmed wear to the same item instances.</summary>
    /// <param name="changes">Remaining durability by item GUID.</param>
    internal void ApplyDurability(IReadOnlyDictionary<string, int> changes)
    {
        foreach (var item in equipment.Values)
        {
            if (changes.TryGetValue(item.guid, out int percent))
                item.durability = percent;
        }
    }

    /// <summary>Decode a candidate property using the legacy final-value rounding.</summary>
    /// <param name="values">Candidate container.</param>
    /// <param name="identity">Property identity.</param>
    /// <returns>Unscaled rounded final value.</returns>
    internal static decimal ReadStoredValue(Oathx.Entity.Property[] values, UnitProperty identity)
    {
        var property = values[(int)identity];
        decimal value = (property.baseValue + property.addValue) * (1 + property.mulValue / 100m)
            / GetPropertyScale(identity);

        return Math.Floor(value * 100m + 0.5m) / 100m;
    }

    /// <summary>
    /// Prepare every child and property before atomically replacing the owned graph.
    /// </summary>
    /// <param name="candidate">Detached progression snapshot.</param>
    private void Install(HeroData candidate)
    {
        var nextEquipment = candidate.equipment.ToDictionary(
            pair => pair.Key, pair => new ItemEntity(pair.Value));
        var nextSkills = candidate.skills.ToDictionary(pair => pair.Key, pair => new SkillEntity(pair.Key, pair.Value));
        var nextTalents = candidate.talents.ToDictionary(
            pair => pair.Key, pair => new TalentEntity(pair.Key, pair.Value));
        Validate(candidate, nextEquipment, nextSkills, nextTalents);
        var properties = CreateProperties(candidate.level, candidate.experience);
        combatPower = ApplyStoredAttributes(properties, nextEquipment, nextTalents);

        currentLevel = candidate.level;
        currentExperience = candidate.experience;
        isUnlocked = candidate.unlocked;
        recruitTaskId = candidate.recruitTaskId;
        injured = candidate.injured;
        equipment = nextEquipment;
        skills = nextSkills;
        talents = nextTalents;
        attrs = properties;
    }

    /// <summary>Restore persisted equipment and learned talent attribute contributions.</summary>
    /// <param name="properties">Fresh base property container.</param>
    /// <param name="items">Owned stored equipment.</param>
    /// <param name="learned">Owned talent ranks.</param>
    /// <returns>Permanent score before derived properties are refreshed.</returns>
    private int ApplyStoredAttributes(Oathx.Entity.Property[] properties,
        Dictionary<int, ItemEntity> items, Dictionary<int, TalentEntity> learned)
    {
        var original = properties.ToArray();
        foreach (var pair in items.OrderBy(value => value.Key))
        {
            var item = pair.Value;
            foreach (var modifier in item.GetMainAttributes().Concat(item.GetCoreAttributes())
                .Concat(item.GetViceAttributes()))
                ApplyStoredModifier(properties, modifier.attrId, modifier.type, modifier.value);
        }

        foreach (var pair in learned.OrderBy(value => value.Key))
        {
            if (pair.Value.level == 0)
                continue;

            foreach (var effect in JArray.Parse(pair.Value.GetAttributes().Effects))
            {
                if ((string)effect[0] != "Attr")
                    continue;

                foreach (var modifier in effect[1])
                {
                    string name = (string)modifier[0];
                    var operation = name == "MUL" ? ItemAttributeOperation.Multiply
                        : name == "SET" ? ItemAttributeOperation.Set : ItemAttributeOperation.Add;
                    ApplyStoredModifier(properties, (int)modifier[1], operation, (decimal)modifier[2]);
                }
            }
        }

        int rank = original[(int)UnitProperty.Level].baseValue;
        int baseline = HeroGrowth.Get(configurationId, rank).BasePower;
        int rating = EquipmentPower.Calculate(original, properties, items.Values, baseline);

        RefreshDerivedAttribute(properties, original, UnitProperty.Strength, UnitProperty.Attack,
            Config.Excel.CONST_STRENGTH);
        RefreshDerivedAttribute(properties, original, UnitProperty.Agility, UnitProperty.Defense,
            Config.Excel.CONST_AGILITY);
        RefreshDerivedAttribute(properties, original, UnitProperty.Stamina, UnitProperty.MaxHp,
            Config.Excel.CONST_STAMINA);
        RefreshDerivedAttribute(properties, original, UnitProperty.Wit, UnitProperty.MaxMp, Config.Excel.CONST_WIT);
        RefreshDerivedAttribute(properties, original, UnitProperty.Spirit, UnitProperty.HpRecover,
            Config.Excel.CONST_SPIRT);
        RefreshDerivedAttribute(properties, original, UnitProperty.Spirit, UnitProperty.MpRecover,
            Config.Excel.CONST_SPIRT);
        var elements = new[] { UnitProperty.Light, UnitProperty.Fire, UnitProperty.Ice, UnitProperty.Dark };
        decimal elementalChange = elements.Sum(value =>
            ReadStoredValue(properties, value) - ReadStoredValue(original, value));
        var externalDamage = properties[(int)UnitProperty.Damage];
        externalDamage.baseValue += checked((int)(elementalChange * GetPropertyScale(UnitProperty.Damage)));
        properties[(int)UnitProperty.Damage] = externalDamage;
        properties[(int)UnitProperty.Hp] = new Oathx.Entity.Property(
            (int)(ReadStoredValue(properties, UnitProperty.MaxHp) * GetPropertyScale(UnitProperty.Hp)));
        properties[(int)UnitProperty.Mp] = new Oathx.Entity.Property(
            (int)(ReadStoredValue(properties, UnitProperty.MaxMp) * GetPropertyScale(UnitProperty.Mp)));

        return rating;
    }

    /// <summary>Apply one persisted modifier using the entity's encoded property units.</summary>
    /// <param name="values">Candidate property container.</param>
    /// <param name="identity">Legacy property identifier.</param>
    /// <param name="operation">Stored add, percentage or base operation.</param>
    /// <param name="value">Unscaled authored value.</param>
    private static void ApplyStoredModifier(Oathx.Entity.Property[] values, int identity,
        ItemAttributeOperation operation, decimal value)
    {
        var property = values[identity];
        int encoded = checked((int)Math.Floor(value * GetPropertyScale((UnitProperty)identity) + 0.5m));
        if (operation == ItemAttributeOperation.Multiply)
            property.mulValue += checked((int)value);
        else if (operation == ItemAttributeOperation.Set)
            property.baseValue = encoded;
        else
            property.addValue += encoded;

        values[identity] = property;
    }

    /// <summary>Recompute a dependent base after equipment or talents change a primary property.</summary>
    /// <param name="values">Modified candidate container.</param>
    /// <param name="original">Initial base container.</param>
    /// <param name="primary">Dependency identity.</param>
    /// <param name="derived">Dependent property identity.</param>
    /// <param name="constant">Configured conversion coefficient.</param>
    private static void RefreshDerivedAttribute(Oathx.Entity.Property[] values, Oathx.Entity.Property[] original,
        UnitProperty primary, UnitProperty derived, int constant)
    {
        decimal difference = ReadStoredValue(values, primary) - ReadStoredValue(original, primary);
        decimal coefficient = JToken.Parse(Config.Excel.constConfig[constant].Value).Value<decimal>();
        var property = values[(int)derived];
        property.baseValue += checked((int)Math.Floor(difference * coefficient * GetPropertyScale(derived) + 0.5m));
        values[(int)derived] = property;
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


}
