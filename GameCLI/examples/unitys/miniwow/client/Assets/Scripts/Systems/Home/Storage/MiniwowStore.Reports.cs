using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Sql;

/// <summary>Immutable action streams have a separate lifetime from the current settlement.</summary>
public static partial class MiniwowStore
{
    /// <summary>Read a single original compressed record.</summary>
    /// <param name="id">Archive identity.</param>
    /// <returns>Detached bytes.</returns>
    internal static byte[] Archive(long id)
    {
        return Bytes(Open(), id, 2);
    }

    /// <summary>Read a paid assembly on demand.</summary>
    /// <param name="id">Frozen report identity.</param>
    /// <returns>Detached report.</returns>
    internal static FightReport Report(long id)
    {
        return id == 0 ? null : Decode(Open(), id);
    }

    /// <summary>Hydrate an explicit diagnostic snapshot.</summary>
    /// <param name="copy">Detached active fields.</param>
    internal static void RestoreReports(HomeVillageSave copy)
    {
        RestoreReports(Open(), copy);
    }

    /// <summary>Collect live, retired and receipt-owned random encounters.</summary>
    /// <param name="save">Current exploration state.</param>
    /// <returns>Encounters carrying frozen formations.</returns>
    private static IEnumerable<ExploreRandomEventSave> Encounters(ExploreSave save)
    {
        if (save.randomEvents != null)
        {
            foreach (var row in save.randomEvents.Values)
                yield return row;
        }

        if (save.search == null)
            yield break;

        foreach (var row in save.search.retired.Values)
            yield return row;

        foreach (var receipt in save.search.purchases.Values)
        {
            foreach (var row in receipt.discoveries)
                yield return row;
        }

        foreach (var receipt in save.search.automatic.Values)
        {
            foreach (var row in receipt.discoveries)
                yield return row;
        }
    }

    /// <summary>Deduplicate exact bytes, preserving distinct paid and settled versions of an attempt.</summary>
    /// <param name="sql">Current transaction.</param>
    /// <param name="format">One for UTF-8 JSON or two for original compressed archives.</param>
    /// <param name="payload">Original actions.</param>
    /// <returns>Immutable identity.</returns>
    private static long StoreReport(ISqlSession sql, int format, byte[] payload)
    {
        using var hash = System.Security.Cryptography.SHA256.Create();
        byte[] digest = hash.ComputeHash(payload);

        sql.Execute("INSERT OR IGNORE INTO reports(format,digest,payload) VALUES(?,?,?)", format, digest, payload);

        return (long)sql.Scalar("SELECT id FROM reports WHERE format=? AND digest=? AND payload=?",
            format, digest, payload);
    }

    /// <summary>Detach newly frozen histories from the unpublished candidate.</summary>
    /// <param name="sql">Current transaction.</param>
    /// <param name="previous">Last committed domains, absent during import.</param>
    /// <param name="next">Candidate.</param>
    private static void Freeze(ISqlSession sql, HomeVillageSave previous, HomeVillageSave next)
    {
        if (next.lastFight != null)
        {
            next.reportId = StoreReport(sql, 1, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(next.lastFight)));
            sql.Execute("UPDATE profile SET attempt=?", next.lastFight.attemptId);
            next.lastFight = null;
        }

        if (!ReferenceEquals(previous?.explore.randomEvents, next.explore.randomEvents)
            || !ReferenceEquals(previous?.explore.search, next.explore.search))
        {
            foreach (var row in Encounters(next.explore))
            {
                if (row.assembly == null)
                    continue;

                row.reportId = StoreReport(sql, 1, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(row.assembly)));
                row.assembly = null;
            }
        }

        if (next.arena != null && !ReferenceEquals(previous?.arena, next.arena))
        {
            foreach (var row in next.arena.records)
            {
                if (row.archive == null)
                    continue;

                row.UseArchive(StoreReport(sql, 2, row.archive));
            }
        }

        if (ReferenceEquals(previous?.campaign, next.campaign))
            return;

        foreach (var row in next.campaign.records)
        {
            if (row.archive == null)
                continue;

            row.reportId = StoreReport(sql, 2, row.archive);
            row.archive = null;
        }
    }

    /// <summary>Fetch only the requested archive.</summary>
    /// <param name="sql">Current connection.</param>
    /// <param name="id">Stored identity.</param>
    /// <param name="format">Expected encoding.</param>
    /// <returns>Detached action stream.</returns>
    private static byte[] Bytes(ISqlSession sql, long id, int format)
    {
        return (byte[])sql.Scalar("SELECT payload FROM reports WHERE id=? AND format=?", id, format)
            ?? throw new InvalidDataException("Missing battle archive " + id);
    }

    /// <summary>Decode an original action stream.</summary>
    /// <param name="sql">Connection.</param>
    /// <param name="id">Report identity.</param>
    /// <returns>Detached result.</returns>
    private static FightReport Decode(ISqlSession sql, long id)
    {
        return JsonConvert.DeserializeObject<FightReport>(Encoding.UTF8.GetString(Bytes(sql, id, 1)));
    }

    /// <summary>Reconstruct a portable archive without database-local identifiers.</summary>
    /// <param name="sql">Connection or staging transaction.</param>
    /// <param name="copy">Detached active fields.</param>
    private static void RestoreReports(ISqlSession sql, HomeVillageSave copy)
    {
        if (copy.reportId != 0)
        {
            copy.lastFight = Decode(sql, copy.reportId);
            copy.reportId = 0;
        }

        foreach (var row in Encounters(copy.explore))
        {
            if (row.reportId == 0)
                continue;

            row.assembly = Decode(sql, row.reportId);
            row.reportId = 0;
        }

        if (copy.arena != null)
        {
            foreach (var row in copy.arena.records)
            {
                if (row.reportId == 0)
                    continue;

                row.archive = Bytes(sql, row.reportId, 2);
                row.reportId = 0;
            }
        }

        foreach (var row in copy.campaign.records)
        {
            if (row.reportId == 0)
                continue;

            row.archive = Bytes(sql, row.reportId, 2);
            row.reportId = 0;
        }
    }
}
