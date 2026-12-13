from pathlib import Path
root=Path(__file__).resolve().parents[2]/'client/Assets/Scripts/Systems'
def edit(p,fn):
    p=root/p
    p.write_text(fn(p.read_text(encoding='utf-8-sig')),encoding='utf-8')
def protocols(s):
    s=s.replace('ServerHeroData','MasterData').replace('Complete authoritative hero progression included on successful login.', 'Complete authoritative player data included on successful login.')
    s=s.replace('Committed server-owned hero response data.', 'Player data root matching the original master entity ownership.')
    s=s.replace('    /// Independent progression snapshot.\n    /// </summary>\n    public HeroData hero\n    { get; set; }', '''    /// Persistent player identity.
    /// </summary>
    public int pid
    { get; set; }

    /// <summary>
    /// Current player VIP level.
    /// </summary>
    public int vip
    { get; set; }

    /// <summary>
    /// Persistent hero identity selected for manual control in Home.
    /// </summary>
    public int mainHeroId
    { get; set; }

    /// <summary>
    /// Complete hero roster including locked entries.
    /// </summary>
    public List<HeroData> heros
    { get; set; } = new List<HeroData>();

    /// <summary>
    /// Player resource quantities indexed by configuration identity.
    /// </summary>
    public Dictionary<int, long> resources
    { get; set; } = new Dictionary<int, long>();

    /// <summary>
    /// Chapter progress indexed by chapter configuration identity.
    /// </summary>
    public Dictionary<int, ChapterData> chapters
    { get; set; } = new Dictionary<int, ChapterData>();''')
    s+='''
/// <summary>
/// Chapter progress using the original server chapter fields.
/// </summary>
public sealed class ChapterData
{
    /// <summary>
    /// Chapter configuration identity.
    /// </summary>
    public int chapterId
    { get; set; }

    /// <summary>
    /// Current layer in this chapter.
    /// </summary>
    public int curLayer
    { get; set; } = 1;

    /// <summary>
    /// Highest reached layer.
    /// </summary>
    public int maxLayer
    { get; set; } = 1;

    /// <summary>
    /// Current level within the layer.
    /// </summary>
    public int curLevel
    { get; set; } = 1;
}
'''
    return s
edit('Protocols/Protocols.cs',protocols)
def server(s):
    s=s.replace('using System.IO;', 'using System.IO;\nusing System.Linq;')
    s=s.replace('CreateInitialHero);','CreateInitialMaster);')
    a=s.index('    /// <summary>\n    /// Create the first authoritative hero')
    b=s.index('        foreach (var skill in character.Skills)',a)
    s=s[:a]+'''    /// <summary>
    /// Initialize the complete locked roster and chapter list, unlocking the configured starter.
    /// </summary>
    /// <returns>Detached initial player data for the login transaction.</returns>
    private static MasterData CreateInitialMaster()
    {
        var starter = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_ID).Value,
            System.Globalization.CultureInfo.InvariantCulture);
        var level = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_LEVEL).Value,
            System.Globalization.CultureInfo.InvariantCulture);

        var data = new MasterData
        {
            pid = 1,
            revision = 1
        };

        foreach (var character in Config.Excel.characterConfig.Values.Where(value => value.Type == 1)
            .OrderBy(value => value.ID))
        {
            var hero = CreateHero(data.heros.Count + 1, character.ID, character.ID == starter ? level : 1);
            hero.unlocked = character.ID == starter;
            data.heros.Add(hero);
            if (hero.unlocked)
                data.mainHeroId = hero.heroId;
        }

        if (data.mainHeroId == 0)
            throw new InvalidOperationException("The configured starter is not in the hero roster.");

        foreach (var chapter in Config.Excel.chapterConfig.Values.OrderBy(value => value.ID))
            data.chapters.Add(chapter.ID, new ChapterData { chapterId = chapter.ID });

        return data;
    }

    /// <summary>
    /// Create detached hero defaults without constructing client entities.
    /// </summary>
    /// <param name="identity">Persistent roster identity.</param>
    /// <param name="configurationId">Character configuration identity.</param>
    /// <param name="level">Initial progression level.</param>
    /// <returns>Typed hero progression and equipment.</returns>
    private static HeroData CreateHero(int identity, int configurationId, int level)
    {
        var character = Config.Excel.characterConfig[configurationId];

        var hero = new HeroData
        {
            heroId = identity,
            configurationId = configurationId,
            level = level
        };

'''+s[b:]
    return s
edit('LocalServer/LocalServer.cs',server)
edit('Login/LoginSystem.cs',lambda s:s.replace('response.data.hero == null','response.data.pid != response.pid').replace('complete hero data','complete player data').replace('var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();','var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();').replace('home.ApplyHero(response.data)','master.ApplyData(response.data)').replace('obsolete hero revision','obsolete player revision'))
edit('World/Home/HomeWorld.cs',lambda s:s.replace('Application-owned Home data; this world does not own its persistent hero.', 'Borrowed main hero owned by the application master entity.').replace('private HomeEntity home;', 'private HeroEntity hero;').replace('home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();', 'var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();\n        hero = master.GetHero(master.mainHeroId);').replace('home = null;', 'hero = null;').replace('home.hero.', 'hero.'))
