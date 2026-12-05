using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// Converts legacy item JSON at the storage boundary; entities never retain JSON tokens.
/// </summary>
public static class ItemSchema
{
    /// <summary>
    /// Known typed item fields, protected from opaque extension overrides.
    /// </summary>
    private static readonly HashSet<string> fields = new HashSet<string>(StringComparer.Ordinal)
    {
        "propId", "guid", "number", "level", "quality", "apparel", "coreAttrs", "mainAttrs", "viceAttrs",
        "backAttrs", "slotAttrs", "skillAttrs", "resolvePrice"
    };

    /// <summary>
    /// Decode strict scalar types and legacy rolled collections into typed data.
    /// </summary>
    /// <param name="schema">Required persisted item object.</param>
    /// <returns>Independent typed data for ItemEntity construction.</returns>
    public static ItemData Read(JObject schema)
    {
        if (schema == null)
            throw new ArgumentException("An item schema is required.", nameof(schema));
        if (schema["guid"]?.Type != JTokenType.String)
            throw new InvalidOperationException("Item GUID must be a string.");
        if (schema["apparel"] != null && schema["apparel"].Type != JTokenType.Boolean)
            throw new InvalidOperationException("Item apparel flag must be boolean.");

        var result = new ItemData
        {
            propId = Integer(schema["propId"]),
            guid = (string)schema["guid"],
            number = Integer(schema["number"]),
            level = Integer(schema["level"]),
            quality = Integer(schema["quality"]),
            apparel = (bool?)schema["apparel"] ?? false,
            coreAttrs = ReadAttributes(schema["coreAttrs"]),
            mainAttrs = ReadAttributes(schema["mainAttrs"]),
            viceAttrs = ReadAttributes(schema["viceAttrs"]),
            backAttrs = ReadAttributes(schema["backAttrs"]),
            slotAttrs = ReadArray(schema["slotAttrs"]).Select(ReadSocket).ToArray(),
            skillAttrs = ReadArray(schema["skillAttrs"]).Select(ReadSkill).ToArray(),
            resolvePrice = ReadResource(schema["resolvePrice"])
        };

        foreach (var field in schema.Properties())
        {
            if (!fields.Contains(field.Name))
                result.legacyFields.Add(field.Name, field.Value.ToString(Formatting.None));
        }

        return result;
    }

    /// <summary>
    /// Encode typed item data without dropping unknown legacy top-level fields.
    /// </summary>
    /// <param name="data">Typed snapshot from the entity.</param>
    /// <returns>A newly allocated legacy-compatible item object.</returns>
    public static JObject Write(ItemData data)
    {
        var result = new JObject
        {
            ["propId"] = data.propId,
            ["guid"] = data.guid,
            ["number"] = data.number,
            ["level"] = data.level,
            ["quality"] = data.quality,
            ["apparel"] = data.apparel,
            ["coreAttrs"] = WriteAttributes(data.coreAttrs),
            ["mainAttrs"] = WriteAttributes(data.mainAttrs),
            ["viceAttrs"] = WriteAttributes(data.viceAttrs),
            ["backAttrs"] = WriteAttributes(data.backAttrs),
            ["slotAttrs"] = new JArray(data.slotAttrs.Select(value => new JObject
            {
                ["type"] = value.type,
                ["value"] = value.value
            })),
            ["skillAttrs"] = new JArray(data.skillAttrs.Select(value => new JObject
            {
                ["effectType"] = value.effectType,
                ["entryId"] = value.entryId,
                ["skillId"] = value.skillId
            })),
            ["resolvePrice"] = data.resolvePrice == null ? new JArray()
                : new JArray(data.resolvePrice.resourceId, data.resolvePrice.number)
        };

        foreach (var field in data.legacyFields)
        {
            if (fields.Contains(field.Key))
                throw new InvalidOperationException("Opaque fields cannot override typed item members.");

            using (var reader = new JsonTextReader(new StringReader(field.Value)))
            {
                reader.FloatParseHandling = FloatParseHandling.Decimal;
                result.Add(field.Key, JToken.ReadFrom(reader));
            }
        }

        return result;
    }

    /// <summary>
    /// Copy generated configuration with private setters and mutable list fields.
    /// </summary>
    /// <param name="identity">Item configuration identifier.</param>
    /// <returns>An independent configuration row.</returns>
    public static Config.Item CopyConfiguration(int identity)
    {
        return JObject.FromObject(Config.Excel.itemConfig[identity]).ToObject<Config.Item>();
    }

    /// <summary>
    /// Read ordered legacy modifiers and validate operation names.
    /// </summary>
    /// <param name="token">Optional collection token.</param>
    /// <returns>Typed modifier records.</returns>
    private static ItemAttribute[] ReadAttributes(JToken token)
    {
        return ReadArray(token).Select(value =>
        {
            RequireFields(value, "attrId", "type", "value", "entryId", "effectType");

            return new ItemAttribute
            {
                attrId = Integer(value["attrId"]),
                type = ReadOperation(value["type"]),
                value = Decimal(value["value"]),
                entryId = value["entryId"] == null ? (int?)null : Integer(value["entryId"]),
                effectType = value["effectType"] == null ? (int?)null : Integer(value["effectType"])
            };
        }).ToArray();
    }

    /// <summary>
    /// Write typed modifiers using the original ADD, MUL and SET storage names.
    /// </summary>
    /// <param name="values">Typed modifier records.</param>
    /// <returns>Independent storage records.</returns>
    private static JArray WriteAttributes(ItemAttribute[] values)
    {
        return new JArray(values.Select(value =>
        {
            var result = new JObject
            {
                ["attrId"] = value.attrId,
                ["type"] = WriteOperation(value.type),
                ["value"] = value.value
            };

            if (value.entryId.HasValue)
                result["entryId"] = value.entryId.Value;
            if (value.effectType.HasValue)
                result["effectType"] = value.effectType.Value;

            return result;
        }));
    }

    /// <summary>
    /// Read one legacy socket record.
    /// </summary>
    /// <param name="value">Socket object.</param>
    /// <returns>A typed socket.</returns>
    private static ItemSocket ReadSocket(JToken value)
    {
        RequireFields(value, "type", "value");

        return new ItemSocket { type = Integer(value["type"]), value = Integer(value["value"]) };
    }

    /// <summary>
    /// Read one legacy item skill effect.
    /// </summary>
    /// <param name="value">Skill effect object.</param>
    /// <returns>A typed skill grant.</returns>
    private static ItemSkillAttribute ReadSkill(JToken value)
    {
        RequireFields(value, "effectType", "entryId", "skillId");

        return new ItemSkillAttribute
        {
            effectType = Integer(value["effectType"]),
            entryId = Integer(value["entryId"]),
            skillId = Integer(value["skillId"])
        };
    }

    /// <summary>
    /// Read the optional legacy resource-and-quantity tuple.
    /// </summary>
    /// <param name="token">Optional tuple token.</param>
    /// <returns>A typed reward, or null when absent.</returns>
    private static ItemResource ReadResource(JToken token)
    {
        var values = ReadArray(token);
        if (values.Length == 0)
            return null;
        if (values.Length != 2)
            throw new InvalidOperationException("Dismantling reward must contain a resource and quantity.");

        return new ItemResource { resourceId = Integer(values[0]), number = Integer(values[1]) };
    }

    /// <summary>
    /// Normalize missing and empty Lua collections without accepting malformed records.
    /// </summary>
    /// <param name="token">Optional collection token.</param>
    /// <returns>An independent ordered token array used only during decoding.</returns>
    private static JToken[] ReadArray(JToken token)
    {
        if (token == null || token.Type == JTokenType.Null || (token is JObject empty && !empty.HasValues))
            return Array.Empty<JToken>();
        if (!(token is JArray array))
            throw new InvalidOperationException("Item rolled collection must be an array.");

        return array.ToArray();
    }

    /// <summary>
    /// Fail explicitly instead of silently losing unsupported nested record fields.
    /// </summary>
    /// <param name="token">Required record object.</param>
    /// <param name="allowed">Recognized field names.</param>
    private static void RequireFields(JToken token, params string[] allowed)
    {
        if (!(token is JObject record) || record.Properties().Any(value => !allowed.Contains(value.Name)))
            throw new InvalidOperationException("Unsupported item rolled record structure.");
    }

    /// <summary>
    /// Read an exact integer without truncating fractional or string values.
    /// </summary>
    /// <param name="token">Required integer token.</param>
    /// <returns>The stored integer.</returns>
    private static int Integer(JToken token)
    {
        if (token == null || token.Type != JTokenType.Integer)
            throw new InvalidOperationException("Item field must be an integer.");

        return (int)token;
    }

    /// <summary>
    /// Read an exact rolled numerical value.
    /// </summary>
    /// <param name="token">Required numeric token.</param>
    /// <returns>The decimal value.</returns>
    private static decimal Decimal(JToken token)
    {
        if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float))
            throw new InvalidOperationException("Item modifier value must be numeric.");

        return (decimal)token;
    }

    /// <summary>
    /// Map persisted legacy operations to the typed domain enum.
    /// </summary>
    /// <param name="token">Optional operation token; missing means additive.</param>
    /// <returns>The supported operation.</returns>
    private static ItemAttributeOperation ReadOperation(JToken token)
    {
        if (token == null)
            return ItemAttributeOperation.Add;
        if (token.Type != JTokenType.String)
            throw new InvalidOperationException("Item modifier operation must be a legacy name.");

        switch ((string)token)
        {
            case "ADD":
                return ItemAttributeOperation.Add;
            case "MUL":
                return ItemAttributeOperation.Multiply;
            case "SET":
                return ItemAttributeOperation.Set;
            default:
                throw new InvalidOperationException("Unknown item modifier operation.");
        }
    }

    /// <summary>
    /// Map typed operations to legacy storage names.
    /// </summary>
    /// <param name="operation">Supported domain operation.</param>
    /// <returns>The persisted operation name.</returns>
    private static string WriteOperation(ItemAttributeOperation operation)
    {
        switch (operation)
        {
            case ItemAttributeOperation.Add:
                return "ADD";
            case ItemAttributeOperation.Multiply:
                return "MUL";
            case ItemAttributeOperation.Set:
                return "SET";
            default:
                throw new InvalidOperationException("Unknown item modifier operation.");
        }
    }
}
