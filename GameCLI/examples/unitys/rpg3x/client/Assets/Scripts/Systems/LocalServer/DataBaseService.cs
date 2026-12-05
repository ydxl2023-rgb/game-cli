using System;
using System.Globalization;
using System.Linq;
using Oathx.Sql;

/// <summary>
/// Owns local account and hero storage, schema creation and relational data access.
/// </summary>
public sealed class DataBaseService : IDisposable
{
    /// <summary>
    /// Lazily opened connection owned by this service.
    /// </summary>
    private ISqlDatabase database;

    /// <summary>
    /// Persistent database location.
    /// </summary>
    private readonly string databasePath;

    /// <summary>
    /// Whether the service has been released.
    /// </summary>
    private bool disposed;

    /// <summary>
    /// Configure storage without opening it or creating gameplay data.
    /// </summary>
    /// <param name="path">Persistent SQLite file location.</param>
    public DataBaseService(string path)
    {
        databasePath = path;
    }

    /// <summary>
    /// Read the hero already committed during login.
    /// </summary>
    /// <returns>Independent authoritative progression.</returns>
    public ServerHeroData EnterHome()
    {
        EnsureStorage();

        return database.Transaction(Read);
    }

    /// <summary>
    /// Explicitly import an existing save only when no authoritative hero exists.
    /// </summary>
    /// <param name="path">Read-only legacy save location.</param>
    public void ImportLegacy(string path)
    {
        EnsureStorage();

        database.Transaction(session =>
        {
            if ((long)session.Scalar("SELECT count(*) FROM server_hero") != 0)
                return;

            var entity = HeroStore.Load(path, out var recovered);
            try
            {
                entity.Unlock();
                Insert(session, entity.Capture(), true, recovered);
            }
            finally
            {
                entity.Destroy();
            }
        });
    }

    /// <summary>
    /// Close the owned connection and reject further storage access.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        database?.Dispose();
        database = null;
    }

    /// <summary>
    /// Create or update login metadata for the only authorized local profile.
    /// </summary>
    /// <param name="accountId">Random application account GUID in the N format.</param>
    /// <param name="serverId">Latest selected server; it does not partition local progression.</param>
    /// <param name="createHero">Server initializer invoked only for a missing hero within the transaction.</param>
    /// <returns>Independent committed profile metadata.</returns>
    public LocalAccountData Login(string accountId, int serverId, Func<HeroData> createHero)
    {
        if (!Guid.TryParseExact(accountId, "N", out var identity))
            throw new ArgumentException("The local account identifier must use GUID N format.", nameof(accountId));

        if (serverId <= 0)
            throw new ArgumentOutOfRangeException(nameof(serverId));

        EnsureStorage();

        var normalized = identity.ToString("N");

        return database.Transaction(session =>
        {
            var rows = session.Query("SELECT account_id,tmcreate FROM local_account WHERE pid=1");
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long created;
            if (rows.Count == 0)
            {
                created = now;
                session.Execute("INSERT INTO local_account(pid,account_id,tmcreate,login_at,server_id)"
                    + " VALUES(1,?,?,?,?)", normalized, created, now, serverId);
            }
            else
            {
                var row = rows[0];
                if (!StringComparer.Ordinal.Equals(row.GetString("account_id"), normalized))
                    throw new InvalidOperationException("This database belongs to a different local account.");

                created = row.GetInt64("tmcreate");
                session.Execute("UPDATE local_account SET login_at=?,server_id=? WHERE pid=1", now, serverId);
            }

            if ((long)session.Scalar("SELECT count(*) FROM server_hero") == 0)
                Insert(session, createHero(), false, false);

            return new LocalAccountData {
                pid = 1,
                tmcreate = created,
                loginAt = now
            };
        });
    }

    /// <summary>
    /// Open and migrate storage lazily, releasing failed initialization for a later retry.
    /// </summary>
    private void EnsureStorage()
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(DataBaseService));
        if (database != null)
            return;

        database = SqlDatabase.Open(databasePath);
        try
        {
            if (database.schemaVersion > 2)
                throw new InvalidOperationException("Unsupported future local server schema.");

            database.Migrate(1, CreateSchema);
            database.Migrate(2, CreateAccountSchema);
        }
        catch
        {
            database.Dispose();
            database = null;
            throw;
        }
    }

    /// <summary>
    /// Create the single-profile login table within the migration transaction.
    /// </summary>
    /// <param name="session">Active schema migration transaction.</param>
    private static void CreateAccountSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE local_account(pid INTEGER PRIMARY KEY CHECK(pid=1),"
            + "account_id TEXT NOT NULL UNIQUE,tmcreate INTEGER NOT NULL,login_at INTEGER NOT NULL,"
            + "server_id INTEGER NOT NULL CHECK(server_id>0))");
    }

    /// <summary>
    /// Create the normalized single-profile schema.
    /// </summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE server_hero(slot INTEGER PRIMARY KEY CHECK(slot=1),"
            + "id INTEGER NOT NULL,config INTEGER NOT NULL,level INTEGER NOT NULL,experience INTEGER NOT NULL,"
            + "unlocked INTEGER NOT NULL,revision INTEGER NOT NULL,"
            + "imported INTEGER NOT NULL,recovered INTEGER NOT NULL)");
        session.Execute("CREATE TABLE hero_ranks(kind INTEGER NOT NULL,id INTEGER NOT NULL,level INTEGER NOT NULL,"
            + "PRIMARY KEY(kind,id))");
        session.Execute("CREATE TABLE hero_items(guid TEXT PRIMARY KEY,part INTEGER NOT NULL UNIQUE,"
            + "config INTEGER NOT NULL,number INTEGER NOT NULL,level INTEGER NOT NULL,quality INTEGER NOT NULL,"
            + "apparel INTEGER NOT NULL,reward_id INTEGER,reward_number INTEGER)");
        session.Execute("CREATE TABLE item_attributes(guid TEXT REFERENCES hero_items(guid),grp INTEGER NOT NULL,"
            + "ordinal INTEGER NOT NULL,attr INTEGER NOT NULL,operation INTEGER NOT NULL,value TEXT NOT NULL,"
            + "entry INTEGER,effect INTEGER,PRIMARY KEY(guid,grp,ordinal))");
        session.Execute("CREATE TABLE item_sockets(guid TEXT REFERENCES hero_items(guid),ordinal INTEGER NOT NULL,"
            + "type INTEGER NOT NULL,value INTEGER NOT NULL,PRIMARY KEY(guid,ordinal))");
        session.Execute("CREATE TABLE item_skills(guid TEXT REFERENCES hero_items(guid),ordinal INTEGER NOT NULL,"
            + "entry INTEGER NOT NULL,effect INTEGER NOT NULL,skill INTEGER NOT NULL,PRIMARY KEY(guid,ordinal))");
        session.Execute("CREATE TABLE item_extensions(guid TEXT REFERENCES hero_items(guid),name TEXT NOT NULL,"
            + "value TEXT NOT NULL,PRIMARY KEY(guid,name))");
    }

    /// <summary>
    /// Insert the complete initial graph in the caller transaction.
    /// </summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="hero">Validated progression.</param>
    /// <param name="imported">Whether a legacy save was used.</param>
    /// <param name="recovered">Whether its backup was recovered.</param>
    private static void Insert(ISqlSession session, HeroData hero, bool imported, bool recovered)
    {
        session.Execute("INSERT INTO server_hero VALUES(1,?,?,?,?,?,1,?,?)",
            hero.heroId, hero.configurationId, hero.level, hero.experience, hero.unlocked, imported, recovered);
        foreach (var pair in hero.skills)
            session.Execute("INSERT INTO hero_ranks VALUES(0,?,?)", pair.Key, pair.Value);
        foreach (var pair in hero.talents)
            session.Execute("INSERT INTO hero_ranks VALUES(1,?,?)", pair.Key, pair.Value);
        foreach (var pair in hero.equipment)
        {
            var item = ItemSchema.Read(pair.Value);
            session.Execute("INSERT INTO hero_items VALUES(?,?,?,?,?,?,?,?,?)", item.guid, pair.Key,
                item.propId, item.number, item.level, item.quality, item.apparel,
                item.resolvePrice?.resourceId, item.resolvePrice?.number);
            var groups = new[] { item.coreAttrs, item.mainAttrs, item.viceAttrs, item.backAttrs };
            for (var group = 0; group < groups.Length; group++)
            {
                for (var index = 0; index < groups[group].Length; index++)
                {
                    var value = groups[group][index];
                    session.Execute("INSERT INTO item_attributes VALUES(?,?,?,?,?,?,?,?)", item.guid, group, index,
                        value.attrId, (int)value.type, value.value.ToString(CultureInfo.InvariantCulture),
                        value.entryId, value.effectType);
                }
            }
            for (var index = 0; index < item.slotAttrs.Length; index++)
            {
                var value = item.slotAttrs[index];
                session.Execute("INSERT INTO item_sockets VALUES(?,?,?,?)", item.guid, index, value.type, value.value);
            }
            for (var index = 0; index < item.skillAttrs.Length; index++)
            {
                var value = item.skillAttrs[index];
                session.Execute("INSERT INTO item_skills VALUES(?,?,?,?,?)",
                    item.guid, index, value.entryId, value.effectType, value.skillId);
            }
            foreach (var field in item.legacyFields)
                session.Execute("INSERT INTO item_extensions VALUES(?,?,?)", item.guid, field.Key, field.Value);
        }
    }

    /// <summary>
    /// Read a detached relational graph.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <returns>Committed hero and import metadata.</returns>
    private static ServerHeroData Read(ISqlSession session)
    {
        var rows = session.Query("SELECT * FROM server_hero WHERE slot=1");
        if (rows.Count == 0)
            throw new InvalidOperationException("Login must initialize the player before entering Home.");

        var row = rows[0];

        var hero = new HeroData {
            heroId = Int(row, "id"),
            configurationId = Int(row, "config"),
            level = Int(row, "level"),
            experience = row.GetInt64("experience"),
            unlocked = row.GetInt64("unlocked") != 0
        };

        foreach (var rank in session.Query("SELECT * FROM hero_ranks ORDER BY kind,id"))
        {
            var target = rank.GetInt64("kind") == 0 ? hero.skills : hero.talents;
            target.Add(Int(rank, "id"), Int(rank, "level"));
        }
        foreach (var entry in session.Query("SELECT * FROM hero_items ORDER BY part"))
        {
            var item = ReadItem(session, entry);
            hero.equipment.Add(Int(entry, "part"), ItemSchema.Write(item));
        }

        return new ServerHeroData {
            hero = hero,
            revision = row.GetInt64("revision"),
            importedLegacy = row.GetInt64("imported") != 0,
            recoveredFromBackup = row.GetInt64("recovered") != 0
        };
    }

    /// <summary>
    /// Read typed equipment and every ordered child collection.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <param name="row">Equipment row.</param>
    /// <returns>Independent equipment data.</returns>
    private static ItemData ReadItem(ISqlSession session, SqlRow row)
    {
        var identity = row.GetString("guid");

        var item = new ItemData {
            guid = identity,
            propId = Int(row, "config"),
            number = Int(row, "number"),
            level = Int(row, "level"),
            quality = Int(row, "quality"),
            apparel = row.GetInt64("apparel") != 0,
            coreAttrs = ReadAttributes(session, identity, 0),
            mainAttrs = ReadAttributes(session, identity, 1),
            viceAttrs = ReadAttributes(session, identity, 2),
            backAttrs = ReadAttributes(session, identity, 3)
        };

        if (!row.IsNull("reward_id"))
            item.resolvePrice = new ItemResource {
                resourceId = Int(row, "reward_id"),
                number = Int(row, "reward_number")
            };
        item.slotAttrs = session.Query("SELECT * FROM item_sockets WHERE guid=? ORDER BY ordinal", identity)
            .Select(value => new ItemSocket { type = Int(value, "type"), value = Int(value, "value") }).ToArray();
        item.skillAttrs = session.Query("SELECT * FROM item_skills WHERE guid=? ORDER BY ordinal", identity)
            .Select(value => new ItemSkillAttribute {
                entryId = Int(value, "entry"),
                effectType = Int(value, "effect"),
                skillId = Int(value, "skill")
            }).ToArray();
        foreach (var field in session.Query("SELECT * FROM item_extensions WHERE guid=? ORDER BY name", identity))
            item.legacyFields.Add(field.GetString("name"), field.GetString("value"));

        return item;
    }

    /// <summary>
    /// Read modifiers preserving decimal text and nullable legacy metadata.
    /// </summary>
    /// <param name="session">Read transaction.</param>
    /// <param name="identity">Item GUID.</param>
    /// <param name="group">Modifier group.</param>
    /// <returns>Ordered detached modifiers.</returns>
    private static ItemAttribute[] ReadAttributes(ISqlSession session, string identity, int group)
    {
        return session.Query("SELECT * FROM item_attributes WHERE guid=? AND grp=? ORDER BY ordinal", identity, group)
            .Select(value => new ItemAttribute {
                attrId = Int(value, "attr"),
                type = (ItemAttributeOperation)Int(value, "operation"),
                value = decimal.Parse(value.GetString("value"), CultureInfo.InvariantCulture),
                entryId = value.IsNull("entry") ? (int?)null : Int(value, "entry"),
                effectType = value.IsNull("effect") ? (int?)null : Int(value, "effect")
            }).ToArray();
    }

    /// <summary>
    /// Read a checked application integer.
    /// </summary>
    /// <param name="row">Result row.</param>
    /// <param name="column">Column name.</param>
    /// <returns>The exact Int32 value.</returns>
    private static int Int(SqlRow row, string column)
    {
        return checked((int)row.GetInt64(column));
    }
}

/// <summary>
/// Detached committed local login metadata.
/// </summary>
public sealed class LocalAccountData
{
    /// <summary>
    /// Stable single-profile player identifier.
    /// </summary>
    public int pid
    { get; set; }

    /// <summary>
    /// Original account creation time in UTC Unix seconds.
    /// </summary>
    public long tmcreate
    { get; set; }

    /// <summary>
    /// Latest successful login time in UTC Unix seconds.
    /// </summary>
    public long loginAt
    { get; set; }
}
