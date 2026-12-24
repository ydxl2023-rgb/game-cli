using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>
/// Owns typed persistent item data independently of its storage representation.
/// </summary>
public sealed class ItemEntity : XEntity
{
    /// <summary>
    /// Core equipment modifiers.
    /// </summary>
    private ItemAttribute[] coreAttrs;

    /// <summary>
    /// Primary rolled modifiers.
    /// </summary>
    private ItemAttribute[] mainAttrs;

    /// <summary>
    /// Secondary rolled modifiers.
    /// </summary>
    private ItemAttribute[] viceAttrs;

    /// <summary>
    /// Additional suffix modifiers.
    /// </summary>
    private ItemAttribute[] backAttrs;

    /// <summary>
    /// Rolled sockets and their inserted item identities.
    /// </summary>
    private ItemSocket[] slotAttrs;

    /// <summary>
    /// Rolled skill grants, without battle execution state.
    /// </summary>
    private ItemSkillAttribute[] skillAttrs;

    /// <summary>
    /// Optional dismantling reward.
    /// </summary>
    private ItemResource resolvePrice;

    /// <summary>
    /// Opaque unknown save fields retained only for storage compatibility.
    /// </summary>
    private Dictionary<string, string> legacyFields;

    /// <summary>Current durability in percent, independent of enhancement level.</summary>
    public int durability { get; internal set; }

    /// <summary>
    /// Stable persistent item identity.
    /// </summary>
    public string guid
    { get; private set; }

    /// <summary>
    /// Item template identifier.
    /// </summary>
    public int configurationId
    { get; private set; }

    /// <summary>
    /// Positive stack quantity.
    /// </summary>
    public int number
    { get; private set; }

    /// <summary>
    /// Persistent enhancement level.
    /// </summary>
    public int level
    { get; private set; }

    /// <summary>
    /// Rolled quality; zero is the unrolled default.
    /// </summary>
    public int quality
    { get; private set; }

    /// <summary>
    /// Legacy apparel flag; the owning hero slot determines actual equipment ownership.
    /// </summary>
    public bool apparel
    { get; private set; }

    /// <summary>
    /// Configured equipment part, or zero for a non-equipment item.
    /// </summary>
    public int partType
    {
        get
        {
            return Config.Excel.itemConfig[configurationId].PartType;
        }
    }

    /// <summary>
    /// Create an unrolled item from a configured definition.
    /// </summary>
    /// <param name="characterId">Item configuration identifier.</param>
    /// <param name="quantity">Positive initial quantity.</param>
    /// <param name="identity">Existing persistent GUID, or null to create one.</param>
    public ItemEntity(int characterId, int quantity = 1, string identity = null) : base(characterId)
    {
        var initial = new ItemData
        {
            propId = characterId,
            guid = identity ?? Guid.NewGuid().ToString("N"),
            number = quantity
        };

        Install(initial);
    }

    /// <summary>
    /// Create an item from typed data, copying every mutable collection.
    /// </summary>
    /// <param name="snapshot">Complete typed item data.</param>
    public ItemEntity(ItemData snapshot) : base(snapshot.propId)
    {
        Install(snapshot);
    }

    /// <summary>
    /// Honor the Entity clone contract without serializing domain state.
    /// </summary>
    /// <returns>An independent item entity.</returns>
    public override XNumerical Clone()
    {
        return Copy();
    }

    /// <summary>
    /// Copy all typed members into an independent storage snapshot.
    /// </summary>
    /// <returns>Detached typed item data for protocol and storage boundaries.</returns>
    public ItemData Capture()
    {
        return new ItemData
        {
            propId = configurationId,
            durability = durability,
            guid = guid,
            number = number,
            level = level,
            quality = quality,
            apparel = apparel,
            coreAttrs = CopyAttributes(coreAttrs),
            mainAttrs = CopyAttributes(mainAttrs),
            viceAttrs = CopyAttributes(viceAttrs),
            backAttrs = CopyAttributes(backAttrs),
            slotAttrs = GetSockets(),
            skillAttrs = GetSkillAttributes(),
            resolvePrice = GetResolvePrice(),
            legacyFields = new Dictionary<string, string>(legacyFields, StringComparer.Ordinal)
        };
    }

    /// <summary>
    /// Copy item state while preserving its persistent identity.
    /// </summary>
    /// <returns>An independently editable entity.</returns>
    public ItemEntity Copy()
    {
        return new ItemEntity(Capture());
    }

    /// <summary>
    /// Read the shared configuration for inspection without modifying its collections.
    /// </summary>
    /// <returns>The shared item definition; callers must not mutate it.</returns>
    public Config.Item GetConfiguration()
    {
        return Config.Excel.itemConfig[configurationId];
    }

    /// <summary>
    /// Read detached core attribute modifiers.
    /// </summary>
    /// <returns>Independent modifier records.</returns>
    public ItemAttribute[] GetCoreAttributes()
    {
        return CopyAttributes(coreAttrs);
    }

    /// <summary>
    /// Read detached main attribute modifiers.
    /// </summary>
    /// <returns>Independent modifier records.</returns>
    public ItemAttribute[] GetMainAttributes()
    {
        return CopyAttributes(mainAttrs);
    }

    /// <summary>
    /// Read detached vice attribute modifiers.
    /// </summary>
    /// <returns>Independent modifier records.</returns>
    public ItemAttribute[] GetViceAttributes()
    {
        return CopyAttributes(viceAttrs);
    }

    /// <summary>
    /// Read detached back attribute modifiers.
    /// </summary>
    /// <returns>Independent modifier records.</returns>
    public ItemAttribute[] GetBackAttributes()
    {
        return CopyAttributes(backAttrs);
    }

    /// <summary>
    /// Read detached socket records.
    /// </summary>
    /// <returns>Independent socket records in rolled order.</returns>
    public ItemSocket[] GetSockets()
    {
        return slotAttrs.Select(value => new ItemSocket { type = value.type, value = value.value }).ToArray();
    }

    /// <summary>
    /// Read detached skill-grant records.
    /// </summary>
    /// <returns>Independent configured skill grants.</returns>
    public ItemSkillAttribute[] GetSkillAttributes()
    {
        return skillAttrs.Select(value => new ItemSkillAttribute
        {
            entryId = value.entryId,
            effectType = value.effectType,
            skillId = value.skillId
        }).ToArray();
    }

    /// <summary>
    /// Read the optional dismantling reward.
    /// </summary>
    /// <returns>An independent reward, or null when none has been rolled.</returns>
    public ItemResource GetResolvePrice()
    {
        if (resolvePrice == null)
            return null;

        return new ItemResource { resourceId = resolvePrice.resourceId, number = resolvePrice.number };
    }

    /// <summary>
    /// Apply an authorized enhancement level change.
    /// </summary>
    /// <param name="nextLevel">Replacement value, at least 0.</param>
    /// <returns>Whether the value changed.</returns>
    public bool SetLevel(int nextLevel)
    {
        if (nextLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(nextLevel));
        if (level == nextLevel)
            return false;

        level = nextLevel;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Apply an authorized quality change.
    /// </summary>
    /// <param name="nextQuality">Replacement value, at least 0.</param>
    /// <returns>Whether the value changed.</returns>
    public bool SetQuality(int nextQuality)
    {
        if (nextQuality < 0)
            throw new ArgumentOutOfRangeException(nameof(nextQuality));
        if (quality == nextQuality)
            return false;

        quality = nextQuality;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Apply an authorized stack quantity change.
    /// </summary>
    /// <param name="quantity">Replacement value, at least 1.</param>
    /// <returns>Whether the value changed.</returns>
    public bool SetNumber(int quantity)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (number == quantity)
            return false;

        number = quantity;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Set the persistent legacy apparel flag.
    /// </summary>
    /// <param name="enabled">Replacement flag.</param>
    /// <returns>Whether the flag changed.</returns>
    public bool SetApparel(bool enabled)
    {
        if (apparel == enabled)
            return false;

        apparel = enabled;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Validate and copy typed item state during construction.
    /// </summary>
    /// <param name="snapshot">Required typed snapshot.</param>
    private void Install(ItemData snapshot)
    {
        if (!Config.Excel.itemConfig.ContainsKey(snapshot.propId))
            throw new InvalidOperationException("Unknown item configuration.");
        if (string.IsNullOrWhiteSpace(snapshot.guid))
            throw new InvalidOperationException("Item GUID must be nonempty.");
        if (snapshot.number <= 0 || snapshot.level < 0 || snapshot.quality < 0)
            throw new InvalidOperationException("Invalid item quantity or progression.");

        coreAttrs = CopyAttributes(snapshot.coreAttrs);
        mainAttrs = CopyAttributes(snapshot.mainAttrs);
        viceAttrs = CopyAttributes(snapshot.viceAttrs);
        backAttrs = CopyAttributes(snapshot.backAttrs);
        slotAttrs = snapshot.slotAttrs.Select(value => new ItemSocket
        {
            type = value.type,
            value = value.value
        }).ToArray();
        skillAttrs = snapshot.skillAttrs.Select(value => new ItemSkillAttribute
        {
            entryId = value.entryId,
            effectType = value.effectType,
            skillId = value.skillId
        }).ToArray();
        if (slotAttrs.Any(value => value.type <= 0 || value.value < 0))
            throw new InvalidOperationException("Invalid socket type or item identity.");
        if (skillAttrs.Any(value => value.effectType != 1 || value.entryId < 0 || value.skillId <= 0))
            throw new InvalidOperationException("Invalid item skill grant.");
        if (snapshot.resolvePrice != null)
        {
            if (snapshot.resolvePrice.resourceId <= 0 || snapshot.resolvePrice.number < 0)
                throw new InvalidOperationException("Invalid dismantling reward.");

            resolvePrice = new ItemResource
            {
                resourceId = snapshot.resolvePrice.resourceId,
                number = snapshot.resolvePrice.number
            };
        }

        legacyFields = new Dictionary<string, string>(snapshot.legacyFields, StringComparer.Ordinal);
        configurationId = snapshot.propId;
        durability = snapshot.durability;
        guid = snapshot.guid;
        number = snapshot.number;
        level = snapshot.level;
        quality = snapshot.quality;
        apparel = snapshot.apparel;
    }

    /// <summary>
    /// Copy and validate typed modifier records without numeric coercion.
    /// </summary>
    /// <param name="source">Required modifier collection.</param>
    /// <returns>An independent validated array.</returns>
    private static ItemAttribute[] CopyAttributes(ItemAttribute[] source)
    {
        var result = source.Select(value => new ItemAttribute
        {
            attrId = value.attrId,
            type = value.type,
            value = value.value,
            entryId = value.entryId,
            effectType = value.effectType
        }).ToArray();

        if (result.Any(value => value.attrId <= 0 || !Enum.IsDefined(typeof(ItemAttributeOperation), value.type)
            || value.entryId < 0 || (value.effectType.HasValue && value.effectType != 0)))
            throw new InvalidOperationException("Invalid item attribute modifier.");

        return result;
    }
}
