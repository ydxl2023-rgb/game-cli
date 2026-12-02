from pathlib import Path
p=Path('GameCLI/examples/unitys/rpg3x/client/Assets/Scripts/Systems/Login/LoginSystem.cs')
s=p.read_text(encoding='utf-8-sig')
a=s.index('        Subscribe<ReqLoginEnterGame>');b=s.index('\n\n        return InstallLogin();',a)
s=s[:a]+'''        Subscribe<ReqLoginEnterGame>(OnEnterGame);
        Subscribe<ReqLoginSelectServer>(OnSelectServer);'''+s[b:]
s=s.replace('            typeof(UIServerSelect),\n','')
a=s.index('    /// <summary>Open the selector owned by Login.</summary>');b=s.index('    /// <summary>Persist a valid selected server',a)
s=s[:a]+s[b:]
s=s.replace('            CloseServers();','')
a=s.index('    /// <summary>Report an unconnected product feature.');b=s.index('    /// <summary>Display a pending operation',a)
s=s[:a]+s[b:]
a=s.index('    /// <summary>Close only the server selector.');s=s[:a]+'}\n'
s=s.replace('Coordinates Login and its server selector without authentication side effects.','Coordinates the legacy login controls without authentication side effects.')
p.write_text(s,encoding='utf8')
