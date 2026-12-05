using System;
using System.IO;
using Newtonsoft.Json;

/// <summary>
/// Persists one hero snapshot with atomic replacement and a last-good backup.
/// </summary>
public static class HeroStore
{
    /// <summary>
    /// Commit a validated snapshot; the caller supplies an account-scoped file path.
    /// </summary>
    /// <param name="path">Destination file owned by the caller.</param>
    /// <param name="hero">Hero to persist.</param>
    public static void Save(string path, HeroEntity hero)
    {
        var snapshot = hero.Capture();
        ValidateSnapshot(snapshot);
        var destination = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 1024, true))
                {
                    writer.Write(JsonConvert.SerializeObject(snapshot, Formatting.Indented));
                    writer.Flush();
                }

                stream.Flush(true);
            }

            if (File.Exists(destination))
            {
                var backup = destination + ".bak";
                try
                {
                    Read(destination);
                }
                catch (Exception error) when (IsInvalidSnapshot(error))
                {
                    // Preserve the last-good backup instead of replacing it with a corrupt primary.
                    backup = null;
                }

                File.Replace(temporary, destination, backup);
            }
            else
            {
                File.Move(temporary, destination);
            }
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    /// <summary>
    /// Load validated progression, recovering a backup only for missing or invalid primary data.
    /// </summary>
    /// <param name="path">Account-scoped snapshot path.</param>
    /// <param name="recovered">Whether the backup supplied the loaded state.</param>
    /// <returns>A new hero instance without runtime combat state.</returns>
    public static HeroEntity Load(string path, out bool recovered)
    {
        recovered = false;
        var source = Path.GetFullPath(path);
        try
        {
            return Read(source);
        }
        catch (Exception error) when (IsInvalidSnapshot(error) || error is FileNotFoundException)
        {
            if (!File.Exists(source + ".bak"))
                throw;

            var hero = Read(source + ".bak");
            recovered = true;

            return hero;
        }
    }

    /// <summary>
    /// Read a complete snapshot using a strict JSON contract.
    /// </summary>
    /// <param name="path">Existing snapshot file.</param>
    /// <returns>A validated hero.</returns>
    private static HeroEntity Read(string path)
    {
        var snapshot = JsonConvert.DeserializeObject<HeroData>(File.ReadAllText(path), new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            FloatParseHandling = FloatParseHandling.Decimal
        });

        return ValidateSnapshot(snapshot);
    }

    /// <summary>
    /// Build an isolated hero to apply all configuration and identity checks.
    /// </summary>
    /// <param name="snapshot">Untrusted saved progression.</param>
    /// <returns>A validated hero instance.</returns>
    private static HeroEntity ValidateSnapshot(HeroData snapshot)
    {
        if (snapshot == null)
            throw new InvalidDataException("Missing hero snapshot.");

        var hero = new HeroEntity(snapshot.heroId, snapshot.configurationId, snapshot.level);
        hero.Restore(snapshot);

        return hero;
    }

    /// <summary>
    /// Identify invalid saved data without swallowing access or disk errors.
    /// </summary>
    /// <param name="error">Failure raised by snapshot parsing or validation.</param>
    /// <returns>Whether a backup may replace invalid primary data.</returns>
    private static bool IsInvalidSnapshot(Exception error)
    {
        return error is JsonException || error is InvalidDataException || error is InvalidOperationException
            || error is ArgumentException || error is OverflowException || error is NullReferenceException
            || error is System.Collections.Generic.KeyNotFoundException;
    }
}
