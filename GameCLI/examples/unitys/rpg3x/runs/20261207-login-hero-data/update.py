from pathlib import Path
root = Path(__file__).resolve().parents[2] / 'client/Assets/Scripts/Systems'
def edit(path, fn):
    p = root / path
    p.write_text(fn(p.read_text(encoding='utf-8-sig')), encoding='utf-8')
def remove_section(s, start, end):
    a = s.index('    /// <summary>\n    /// ' + start)
    b = s.index('    /// <summary>\n    /// ' + end, a)
    return s[:a] + s[b:]
def hero(s):
    s = s.replace('ItemSchema.Write(item.Capture())', 'item.Capture()')
    s = s.replace('ItemSchema.Write(pair.Value.Capture())', 'pair.Value.Capture()')
    s = s.replace('new ItemEntity(ItemSchema.Read(pair.Value))', 'new ItemEntity(pair.Value)')
    s = s.replace('Dictionary<int, JObject>', 'Dictionary<int, ItemData>')
    s = s.replace('Install(Copy(snapshot));', 'Install(snapshot);')
    s = s.replace('        var schema = item.Capture();\n        if (equipment.TryGetValue(partType, out var current)\n            && JToken.DeepEquals(ItemSchema.Write(current.Capture()), schema))\n            return false;\n\n', '')
    s = s.replace('candidate.equipment[partType] = schema;', 'candidate.equipment[partType] = item.Capture();')
    s = remove_section(s, 'Import legacy equipment schemas', 'Remove a stored equipment slot')
    a = s.index('    /// <summary>\n    /// Deep-copy the complete persistence contract')
    b = s.index('\n}\n', a)
    s = s[:a] + s[b:]
    s = s.replace('opaque rolled equipment data', 'typed equipment, skills and talents')
    s = s.replace('Versioned progression snapshot; equipment schemas preserve all original rolled fields.', 'Complete progression snapshot with typed equipment, skills and talents.')
    s = s.replace('Equipment by part type; each schema is independently owned.', 'Equipment snapshots indexed by part type.')
    # Construct client entities directly from the server graph, without generating default equipment first.
    marker = '    /// <summary>\n    /// Export detached progression'
    at = s.index(marker)
    s = s[:at] + '''    /// <summary>
    /// Initialize an out-of-battle hero directly from authoritative data.
    /// </summary>
    /// <param name="snapshot">Complete server-owned progression snapshot.</param>
    public HeroEntity(HeroData snapshot) : base(snapshot.heroId, snapshot.configurationId)
    {
        heroId = snapshot.heroId;
        Install(snapshot);
    }

''' + s[at:]
    return s
edit('Hero/HeroEntity.cs', hero)
edit('Hero/ItemEntity.cs', lambda s: s.replace('Detached item data; JSON conversion belongs to ItemSchema.', 'Detached typed item data for protocol and storage boundaries.').replace('Read a detached configuration without sharing mutable lists.', 'Read the shared configuration for inspection without modifying its collections.').replace('An independent configuration row.', 'The shared item definition; callers must not mutate it.').replace('return ItemSchema.CopyConfiguration(configurationId);', 'return Config.Excel.itemConfig[configurationId];'))
def database(s):
    s = remove_section(s, 'Read the hero already committed during login.', 'Close the owned connection')
    s = s.replace('loginAt = now\n', 'loginAt = now,\n                data = Read(session)\n')
    s = s.replace('var item = ItemSchema.Read(pair.Value);', 'var item = pair.Value;')
    s = s.replace('ItemSchema.Write(item)', 'item')
    s = s.replace('Login must initialize the player before entering Home.', 'Login must initialize the player before reading its data.')
    idx = s.rindex('\n}')
    s = s[:idx] + '''

    /// <summary>
    /// Complete hero data read within the login transaction.
    /// </summary>
    public ServerHeroData data
    { get; set; }
''' + s[idx:]
    return s
edit('LocalServer/DataBaseService.cs', database)
def server(s):
    s = remove_section(s, 'Read the authorized hero', 'Create the first authoritative hero')
    s = s.replace('response.sessionToken = sessionToken;', 'response.sessionToken = sessionToken;\n                    response.data = account.data;')
    s = s.replace('            var item = new ItemEntity(equipment);\n            hero.equipment.Add(item.partType, ItemSchema.Write(item.Capture()));', '''            var item = new ItemData
            {
                propId = equipment,
                guid = Guid.NewGuid().ToString("N")
            };

            hero.equipment.Add(Config.Excel.itemConfig[equipment].PartType, item);''')
    return s
edit('LocalServer/LocalServer.cs', server)
def protocols(s):
    a = s.index('    /// <summary>\n    /// Send the first Home hero request')
    b = s.index('\n}', a)
    s = s[:a] + s[b:]
    a = s.index('/// <summary>\n/// Detached request shared by local and remote implementations.')
    b = s.index('/// <summary>\n/// HTTP host discovery', a)
    s = s[:a] + s[b:]
    a = s.index('public sealed class LoginResponse')
    b = s.index('\n}', a)
    s = s[:b] + '''

    /// <summary>
    /// Complete authoritative hero progression included on successful login.
    /// </summary>
    public ServerHeroData data
    { get; set; }
''' + s[b:]
    return s
edit('Protocols/Protocols.cs', protocols)
edit('Login/LoginSystem.cs', lambda s: s.replace('            entity.ApplyLogin(response);', '''            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            home.ApplyHero(response.data);
            entity.ApplyLogin(response);'''))
def home(s):
    a = s.index('            var candidate = new HeroEntity(')
    b = s.index('            hero = candidate;', a) + len('            hero = candidate;')
    s = s[:a] + '            hero = new HeroEntity(data.hero);' + s[b:]
    return s
edit('Home/HomeEntity.cs', home)
def world(s):
    s = s.replace('using Oathx.Rpc;\n', '')
    s = remove_section(s, 'Authoritative hero request awaited', 'Actor presentation transform.')
    s = remove_section(s, 'Wait for authoritative data before', 'Home enters interactive play')
    a = s.index('    /// <summary>\n    /// Subscribe to the server response')
    b = s.index('    /// <summary>\n    /// Release active resources', a)
    s = s[:a] + '''    /// <summary>
    /// Load the presentation using the hero initialized during login.
    /// </summary>
    protected override void BeginLoad()
    {
        LoadPresentation();
    }

''' + s[b:]
    s = s.replace('            loadingHero = null;\n            XNetRpc.UnregisterProtocol(this);\n', '')
    s = remove_section(s, 'Receive authoritative data through', 'Submit a world destination')
    s = s.replace('Begin presentation loading only after the server reply has been applied.', 'Begin presentation loading from the initialized out-of-battle hero.')
    return s
edit('World/Home/HomeWorld.cs', world)
