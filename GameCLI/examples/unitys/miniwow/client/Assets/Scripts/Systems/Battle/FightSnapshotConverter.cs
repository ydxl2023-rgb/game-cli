using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Omits only newly optional battle fields when old frozen configuration snapshots are saved again.</summary>
public sealed class FightSnapshotConverter : JsonConverter
{
    /// <summary>Original playback arrays and visibility fields added after legacy report capture.</summary>
    private static readonly string[] playFields =
    {
        "AnimationClips", "AnimationDurations", "CastParticleKeys", "CastDelays", "CastX", "CastY", "CastZ",
        "HideDelay", "HideDuration", "SoundKeys", "SoundVolumes", "SoundDelays"
    };

    /// <summary>Checks the four configuration types embedded at durable report and hunting boundaries.</summary>
    /// <param name="objectType">Actual embedded configuration type.</param>
    /// <returns>Whether this converter owns that snapshot boundary.</returns>
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(Config.FightPlay) || objectType == typeof(Config.FightProjectile)
            || objectType == typeof(Config.FightModel) || objectType == typeof(Config.FightRule);
    }

    /// <summary>Reads the recorded object directly without supplying current configuration or new defaults.</summary>
    /// <param name="reader">Recorded JSON source.</param>
    /// <param name="objectType">Declared snapshot type.</param>
    /// <param name="existingValue">Existing serializer value, unused for detached snapshots.</param>
    /// <param name="serializer">Current village serializer.</param>
    /// <returns>The detached recorded snapshot.</returns>
    public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
        JsonSerializer serializer)
    {
        return JToken.Load(reader).ToObject(objectType, serializer);
    }

    /// <summary>Writes all legacy fields exactly while omitting absent new mechanism fields.</summary>
    /// <param name="writer">Village or report output.</param>
    /// <param name="value">Recorded configuration object.</param>
    /// <param name="serializer">Current serializer, with no global configuration converter installed.</param>
    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();

            return;
        }

        var snapshot = JObject.FromObject(value, serializer);
        if (value is Config.FightPlay)
        {
            foreach (string field in playFields)
                RemoveAbsent(snapshot, field);
        }
        else if (value is Config.FightProjectile)
        {
            RemoveAbsent(snapshot, "EjectTime");
        }
        else if (value is Config.FightModel)
        {
            RemoveAbsent(snapshot, "Speed");
        }
        else if (value is Config.FightRule)
        {
            RemoveAbsent(snapshot, "OrderVersion");
        }

        snapshot.WriteTo(writer);
    }

    /// <summary>Suppresses only a missing new field, leaving every original field and nondefault value intact.</summary>
    /// <param name="snapshot">Serialized recorded configuration.</param>
    /// <param name="field">One explicitly new optional field.</param>
    private static void RemoveAbsent(JObject snapshot, string field)
    {
        var token = snapshot[field];
        if (token == null || token.Type == JTokenType.Null
            || (token.Type == JTokenType.Integer || token.Type == JTokenType.Float) && token.Value<double>() == 0
            || token is JArray array && array.Count == 0)
            snapshot.Remove(field);
    }
}
