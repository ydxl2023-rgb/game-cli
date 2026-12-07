from pathlib import Path
p=Path(__file__).resolve().parents[2]/'client/Assets/Scripts/Systems/LocalServer/DataBaseService.cs'
s=p.read_text(encoding='utf-8-sig')
s=s.replace('Func<HeroData> createHero','Func<MasterData> createMaster').replace('name="createHero"','name="createMaster"')
s=s.replace('EnsureStorage();','EnsureStorage(createMaster);').replace('private void EnsureStorage()', 'private void EnsureStorage(Func<MasterData> createMaster)')
s=s.replace('if ((long)session.Scalar("SELECT count(*) FROM server_hero") == 0)\n                Insert(session, createHero(), false, false);', 'if ((long)session.Scalar("SELECT count(*) FROM master_player") == 0)\n                InsertMaster(session, createMaster());')
s=s.replace('database.schemaVersion > 2','database.schemaVersion > 3').replace('database.Migrate(2, CreateAccountSchema);','database.Migrate(2, CreateAccountSchema);\n            database.Migrate(3, session => UpgradeMaster(session, createMaster));')
s=s.replace('    /// Open and migrate storage lazily, releasing failed initialization for a later retry.\n    /// </summary>', '    /// Open and migrate storage lazily, releasing failed initialization for a later retry.\n    /// </summary>\n    /// <param name="createMaster">Defaults used to complete a migrated roster.</param>')
# Reuse the unchanged nested item table schema for both schema versions.
a=s.index('        session.Execute("CREATE TABLE item_attributes')
b=s.index('\n    }',a)
nested=s[a:b]
s=s[:a]+'        CreateItemTables(session);'+s[b:]
at=s.index('    /// <summary>\n    /// Insert the complete initial graph')
s=s[:at]+'''    /// <summary>
    /// Create ordered item child tables shared by both storage versions.
    /// </summary>
    /// <param name="session">Schema migration transaction.</param>
    private static void CreateItemTables(ISqlSession session)
    {
'''+nested+'''
    }

    /// <summary>
    /// Upgrade the single hero schema while preserving identities and every item child row.
    /// </summary>
    /// <param name="session">Atomic schema migration transaction.</param>
    /// <param name="createMaster">Defaults for missing locked roster entries and chapters.</param>
    private static void UpgradeMaster(ISqlSession session, Func<MasterData> createMaster)
    {
        var children = new[] { "item_attributes", "item_sockets", "item_skills", "item_extensions" };
        foreach (var table in children)
            session.Execute("ALTER TABLE " + table + " RENAME TO legacy_" + table);

        session.Execute("ALTER TABLE hero_items RENAME TO legacy_items");
        session.Execute("ALTER TABLE hero_ranks RENAME TO legacy_ranks");
        session.Execute("ALTER TABLE server_hero RENAME TO legacy_hero");
        session.Execute("CREATE TABLE master_player(pid INTEGER PRIMARY KEY,vip INTEGER NOT NULL,"
            + "main_hero_id INTEGER NOT NULL,revision INTEGER NOT NULL,imported INTEGER NOT NULL,"
            + "recovered INTEGER NOT NULL)");
        session.Execute("CREATE TABLE master_resources(prop_id INTEGER PRIMARY KEY,number INTEGER NOT NULL)");
        session.Execute("CREATE TABLE master_chapters(chapter_id INTEGER PRIMARY KEY,cur_layer INTEGER NOT NULL,"
            + "max_layer INTEGER NOT NULL,cur_level INTEGER NOT NULL)");
        session.Execute("CREATE TABLE server_hero(id INTEGER PRIMARY KEY,config INTEGER NOT NULL,"
            + "level INTEGER NOT NULL,experience INTEGER NOT NULL,unlocked INTEGER NOT NULL)");
        session.Execute("CREATE TABLE hero_ranks(hero_id INTEGER NOT NULL REFERENCES server_hero(id),"
            + "kind INTEGER NOT NULL,id INTEGER NOT NULL,level INTEGER NOT NULL,PRIMARY KEY(hero_id,kind,id))");
        session.Execute("CREATE TABLE hero_items(guid TEXT PRIMARY KEY,"
            + "hero_id INTEGER NOT NULL REFERENCES server_hero(id),part INTEGER NOT NULL,"
            + "config INTEGER NOT NULL,number INTEGER NOT NULL,level INTEGER NOT NULL,quality INTEGER NOT NULL,"
            + "apparel INTEGER NOT NULL,reward_id INTEGER,reward_number INTEGER,UNIQUE(hero_id,part))");
        CreateItemTables(session);
        session.Execute("INSERT INTO master_player SELECT 1,0,id,revision,imported,recovered FROM legacy_hero");
        session.Execute("INSERT INTO server_hero SELECT id,config,level,experience,unlocked FROM legacy_hero");
        session.Execute("INSERT INTO hero_ranks SELECT hero.id,ranks.kind,ranks.id,ranks.level "
            + "FROM legacy_ranks ranks CROSS JOIN legacy_hero hero");
        session.Execute("INSERT INTO hero_items SELECT item.guid,hero.id,item.part,item.config,item.number,"
            + "item.level,item.quality,item.apparel,item.reward_id,item.reward_number "
            + "FROM legacy_items item CROSS JOIN legacy_hero hero");
        foreach (var table in children)
        {
            session.Execute("INSERT INTO " + table + " SELECT * FROM legacy_" + table);
            session.Execute("DROP TABLE legacy_" + table);
        }

        session.Execute("DROP TABLE legacy_items");
        session.Execute("DROP TABLE legacy_ranks");
        session.Execute("DROP TABLE legacy_hero");
        var existing = session.Query("SELECT id,config FROM server_hero");
        if (existing.Count > 0)
        {
            var defaults = createMaster();
            var identity = existing.Max(row => Int(row, "id"));
            var configurations = existing.Select(row => Int(row, "config")).ToHashSet();
            foreach (var hero in defaults.heros)
            {
                if (configurations.Contains(hero.configurationId))
                    continue;

                hero.heroId = checked(++identity);
                hero.unlocked = false;
                InsertHero(session, hero);
            }

            InsertChapters(session, defaults);
        }
    }

    /// <summary>
    /// Insert the initial player root and all owned progression collections.
    /// </summary>
    /// <param name="session">Login transaction.</param>
    /// <param name="data">Initial complete player data.</param>
    private static void InsertMaster(ISqlSession session, MasterData data)
    {
        session.Execute("INSERT INTO master_player VALUES(?,?,?,?,?,?)", data.pid, data.vip,
            data.mainHeroId, data.revision, data.importedLegacy, data.recoveredFromBackup);
        foreach (var hero in data.heros)
            InsertHero(session, hero);

        foreach (var resource in data.resources)
            session.Execute("INSERT INTO master_resources VALUES(?,?)", resource.Key, resource.Value);

        InsertChapters(session, data);
    }

    /// <summary>
    /// Store the original chapter progression fields.
    /// </summary>
    /// <param name="session">Initialization transaction.</param>
    /// <param name="data">Player chapter defaults.</param>
    private static void InsertChapters(ISqlSession session, MasterData data)
    {
        foreach (var chapter in data.chapters.Values)
            session.Execute("INSERT INTO master_chapters VALUES(?,?,?,?)", chapter.chapterId,
                chapter.curLayer, chapter.maxLayer, chapter.curLevel);
    }

'''+s[at:]
s=s.replace('    /// <param name="imported">Whether a legacy save was used.</param>\n    /// <param name="recovered">Whether its backup was recovered.</param>\n','')
s=s.replace('private static void Insert(ISqlSession session, HeroData hero, bool imported, bool recovered)', 'private static void InsertHero(ISqlSession session, HeroData hero)')
s=s.replace('session.Execute("INSERT INTO server_hero VALUES(1,?,?,?,?,?,1,?,?)",\n            hero.heroId, hero.configurationId, hero.level, hero.experience, hero.unlocked, imported, recovered);', 'session.Execute("INSERT INTO server_hero VALUES(?,?,?,?,?)",\n            hero.heroId, hero.configurationId, hero.level, hero.experience, hero.unlocked);')
s=s.replace('"INSERT INTO hero_ranks VALUES(0,?,?)", pair.Key, pair.Value','"INSERT INTO hero_ranks VALUES(?,0,?,?)", hero.heroId, pair.Key, pair.Value').replace('"INSERT INTO hero_ranks VALUES(1,?,?)", pair.Key, pair.Value','"INSERT INTO hero_ranks VALUES(?,1,?,?)", hero.heroId, pair.Key, pair.Value')
s=s.replace('"INSERT INTO hero_items VALUES(?,?,?,?,?,?,?,?,?)", item.guid, pair.Key,','"INSERT INTO hero_items VALUES(?,?,?,?,?,?,?,?,?,?)", item.guid, hero.heroId, pair.Key,')
a=s.index('    /// <summary>\n    /// Read a detached relational graph.')
b=s.index('    /// <summary>\n    /// Read typed equipment',a)
s=s[:a]+'''    /// <summary>
    /// Read the complete player graph from one consistent login transaction.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <returns>Detached player, roster, resource and chapter data.</returns>
    private static MasterData Read(ISqlSession session)
    {
        var row = session.Query("SELECT * FROM master_player WHERE pid=1")[0];

        var data = new MasterData
        {
            pid = Int(row, "pid"),
            vip = Int(row, "vip"),
            mainHeroId = Int(row, "main_hero_id"),
            revision = row.GetInt64("revision"),
            importedLegacy = row.GetInt64("imported") != 0,
            recoveredFromBackup = row.GetInt64("recovered") != 0
        };

        foreach (var entry in session.Query("SELECT * FROM server_hero ORDER BY id"))
            data.heros.Add(ReadHero(session, entry));

        foreach (var entry in session.Query("SELECT * FROM master_resources ORDER BY prop_id"))
            data.resources.Add(Int(entry, "prop_id"), entry.GetInt64("number"));

        foreach (var entry in session.Query("SELECT * FROM master_chapters ORDER BY chapter_id"))
        {
            var chapter = new ChapterData
            {
                chapterId = Int(entry, "chapter_id"),
                curLayer = Int(entry, "cur_layer"),
                maxLayer = Int(entry, "max_layer"),
                curLevel = Int(entry, "cur_level")
            };

            data.chapters.Add(chapter.chapterId, chapter);
        }

        return data;
    }

    /// <summary>
    /// Read one hero's equipment, skills and talents using its persistent identity.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <param name="row">Hero progression row.</param>
    /// <returns>Independent complete hero progression.</returns>
    private static HeroData ReadHero(ISqlSession session, SqlRow row)
    {
        var hero = new HeroData
        {
            heroId = Int(row, "id"),
            configurationId = Int(row, "config"),
            level = Int(row, "level"),
            experience = row.GetInt64("experience"),
            unlocked = row.GetInt64("unlocked") != 0
        };

        foreach (var rank in session.Query("SELECT * FROM hero_ranks WHERE hero_id=? ORDER BY kind,id", hero.heroId))
        {
            var target = rank.GetInt64("kind") == 0 ? hero.skills : hero.talents;
            target.Add(Int(rank, "id"), Int(rank, "level"));
        }

        foreach (var entry in session.Query("SELECT * FROM hero_items WHERE hero_id=? ORDER BY part", hero.heroId))
            hero.equipment.Add(Int(entry, "part"), ReadItem(session, entry));

        return hero;
    }

'''+s[b:]
s=s.replace('public ServerHeroData data','public MasterData data').replace('Complete hero data read within the login transaction.', 'Complete player data read within the login transaction.')
p.write_text(s,encoding='utf-8')
