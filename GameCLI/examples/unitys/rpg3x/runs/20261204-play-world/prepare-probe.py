from pathlib import Path
p=Path('GameCLI/examples/unitys/rpg3x/runs/20261204-world-render/HomePartitionProbe.cs.txt')
s=p.read_text(encoding='utf-8-sig').replace('20261204-world-render','20261204-play-world').replace('HomeWorld','HomeLogicWorld').replace('HomeSceneHost','HomeWorld')
a=s.index('    static HomeLogicWorld Logic('); b=s.index('    const string output',a)
s=s[:a]+'''    static HomeLogicWorld Logic(HomeWorld host) { return (HomeLogicWorld)host.logicWorld; }
    static HomeWorld FindWorld()
    {
        try
        {
            var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
            return (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        }
        catch (System.Collections.Generic.KeyNotFoundException) { return null; }
    }
'''+s[b:]
s=s.replace('UnityEngine.Object.FindObjectOfType<HomeWorld>()','FindWorld()')
s=s.replace('!FindWorld()', '(FindWorld() == null)')
s=s.replace('|| FindWorld()', '|| FindWorld() != null')
s=s.replace('world && world.runtime != null','world != null && world.logicWorld != null')
s=s.replace('restored && restored.runtime != null','restored != null && restored.logicWorld != null')
s=s.replace('world.runtime','Logic(world).runtime')
s=s.replace('GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host)', 'GetField("logic", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host)')
# Run cancellation while the login remains untouched.
s=s.replace('        ClickLogin();\n        deadline = Time.realtimeSinceStartup + 25;', '''        var cancelled = new HomeWorld();
        cancelled.Start();
        cancelled.Close();
        cancelled.Close();
        Require(cancelled.state == PlayWorldState.Closing, "close requested before loading does not claim completion");
        while (cancelled.state != PlayWorldState.Closed) yield return null;
        Require(!SceneManager.GetSceneByPath(Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path).isLoaded,
            "cancelled world owns no leftover scene");
        var pendingWorld = new HomeWorld();
        pendingWorld.Start();
        var loadField = typeof(HomeWorld).GetField("loading", BindingFlags.Instance | BindingFlags.NonPublic);
        while (loadField.GetValue(pendingWorld) == null) yield return null;
        var load = (AsyncOperation)loadField.GetValue(pendingWorld);
        Require(!load.isDone, "observed actual unfinished scene load");
        load.allowSceneActivation = false;
        pendingWorld.Close();
        Require(pendingWorld.state == PlayWorldState.Closing, "pending load retained while closing");
        load.allowSceneActivation = true;
        while (pendingWorld.state != PlayWorldState.Closed) yield return null;
        Require(!SceneManager.GetSceneByPath(Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path).isLoaded,
            "closing drains load and unloads owned scene");
        ClickLogin();
        deadline = Time.realtimeSinceStartup + 25;''',1)
# Existing scene ownership must survive a rejected second owner.
s=s.replace('        Require(world != null && world.logicWorld != null, "actual Login -> Home");','''        Require(world != null && world.logicWorld != null, "actual Login -> Home");
        var duplicate = new HomeWorld();
        bool failure = false;
        duplicate.failed += error => failure = true;
        duplicate.Start();
        while (duplicate.state != PlayWorldState.Closed) yield return null;
        Require(failure && world.state == PlayWorldState.Running, "duplicate load fails without closing current world");''')
Path('GameCLI/examples/unitys/rpg3x/client/Assets/Editor/HomePartitionProbe.cs').write_text(s,encoding='utf-8')
