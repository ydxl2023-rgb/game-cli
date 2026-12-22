using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;

/// <summary>Keep campaign receipts in the village transaction that owns their rewards.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Old profiles have no clears or outstanding confirmations.</summary>
    public CampaignSave campaign { get; set; } = new CampaignSave();
}

/// <summary>Local captain, challenge and reward ledger.</summary>
public sealed class CampaignSave
{
    /// <summary>Serial for stale command rejection and unique challenge identity.</summary>
    public long revision { get; set; }

    /// <summary>Stable identity until the captain leaves.</summary>
    public long team { get; set; }

    /// <summary>Explicit deployment independent of the town roster.</summary>
    public int[] heroes { get; set; } = new int[0];

    /// <summary>Server-equivalent UTC deadline for the local confirmation.</summary>
    public long deadline { get; set; }

    /// <summary>Resolved battle awaiting playback completion.</summary>
    public long pending { get; set; }

    /// <summary>Playback preference.</summary>
    public bool speedup { get; set; }

    /// <summary>First victorious attempt for each cleared stage, independent of video expiry.</summary>
    public Dictionary<int, string> victories { get; set; } = new Dictionary<int, string>();

    /// <summary>Stage reward receipt identities.</summary>
    public HashSet<int> claimed { get; set; } = new HashSet<int>();

    /// <summary>Most recent reports first.</summary>
    public List<CampaignRecord> records { get; set; } = new List<CampaignRecord>();
}

/// <summary>Immutable playback payload and lightweight list metadata.</summary>
public sealed class CampaignRecord
{
    /// <summary>Revision of the challenge confirmation.</summary>
    public long id { get; set; }

    /// <summary>Original stage identity.</summary>
    public int stageId { get; set; }

    /// <summary>Authoritative local outcome.</summary>
    public bool won { get; set; }

    /// <summary>Defeated enemies across waves.</summary>
    public int kills { get; set; }

    /// <summary>Compressed immutable report, omitted from activity views.</summary>
    [JsonProperty]
    internal byte[] archive;

    /// <summary>Immutable SQLite archive reference, omitted from legacy exports.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    internal long reportId;

    /// <summary>Reuse frozen bytes while committing unrelated gameplay.</summary>
    /// <param name="original">Record with the same receipt identity.</param>
    internal void RetainArchive(CampaignRecord original)
    {
        archive = original.archive;
        reportId = original.reportId;
    }

    /// <summary>Freeze before passing any presentation state to a widget.</summary>
    /// <param name="report">Resolved actions and combatants.</param>
    internal void Freeze(FightReport report)
    {
        using var buffer = new MemoryStream();
        using (var stream = new GZipStream(buffer, CompressionLevel.Fastest))
        using (var writer = new StreamWriter(stream))
            writer.Write(JsonConvert.SerializeObject(report));

        archive = buffer.ToArray();
    }

    /// <summary>Decode a fresh instance, never a reference to the live simulation.</summary>
    /// <returns>Detached playback data.</returns>
    internal FightReport Read()
    {
        using var buffer = new MemoryStream(archive ?? MiniwowStore.Archive(reportId));
        using var stream = new GZipStream(buffer, CompressionMode.Decompress);
        using var reader = new StreamReader(stream);

        return JsonConvert.DeserializeObject<FightReport>(reader.ReadToEnd());
    }
}
