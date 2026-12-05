from pathlib import Path
import re
root=Path('GameCLI/examples/unitys/rpg3x/client')
s=Path('GameCLI/examples/unitys/rpg3x/runs/20261204-play-world/Host-before.cs.txt').read_text(encoding='utf-8-sig')
s=s.replace('using System;', 'using System;\nusing System.Collections;\nusing System.Collections.Generic;\nusing Oathx.Core;\nusing UnityEngine.SceneManagement;',1)
s=s.replace('public sealed class HomeSceneHost : MonoBehaviour','public sealed class HomeWorld : PlayWorld')
s=s.replace('private HomeWorld world;', 'private HomeLogicWorld logic;')
s=s.replace('world.', 'logic.').replace('world?', 'logic?').replace('world ==', 'logic ==').replace('world !=', 'logic !=').replace('world =', 'logic =')
s=s.replace('new HomeWorld(', 'new HomeLogicWorld(')
for name in ['actorPrefab','navigationAsset','joystickPrefab','fightRenderer','visualRoot']:
    s=re.sub(r'    /// <summary>[^\n]*</summary>\n(?:    \[SerializeField\]\n)?    (?:\[SerializeField\] )?private [^\n]*\b'+name+r'[^\n]*;\n\n','',s)
s=s.replace('public IFightRuntime runtime','private IFightRuntime runtime')
s=s.replace('public void Initialize(HomeCamera controller)', 'internal void InstallSceneResources(GameObject actorPrefab, GridMapAsset navigationAsset,\n        GameObject joystickPrefab, Transform sceneParent, HomeCamera controller)')
s=s.replace('    /// <param name="controller">Loaded Home camera.</param>', '''    /// <param name="actorPrefab">Actor template.</param>
    /// <param name="navigationAsset">Baked navigation.</param>
    /// <param name="joystickPrefab">Joystick template.</param>
    /// <param name="sceneParent">Scene resource parent.</param>
    /// <param name="controller">Loaded Home camera.</param>''')
a=s.index('            visualRoot = new GameObject(')
b=s.index('            cameraController = controller;',a)
s=s[:a]+'''            logicWorld = logic;
            renderWorld = new HomeRenderWorld(runtime.fightId, sceneParent, actorPrefab);
            logic.frameProduced += renderWorld.Apply;
            logic.Start();
            renderWorld.TryGetView(setting.actorId, out actorView);
'''+s[b:]
s=s.replace('Instantiate(joystickPrefab, transform)', 'UnityEngine.Object.Instantiate(joystickPrefab, sceneParent)')
s=s.replace('            Shutdown();\n            throw;', '            ReleaseSceneState();\n            throw;')
s=s.replace('if (logic == null)\n            return false;', 'if (state != PlayWorldState.Running || logic == null)\n            return false;')
a=s.index('    /// <summary>Release the actor, input, navigation')
b=s.index('    /// <summary>Release presentation and host references',a)
s=s[:a]+s[b:]
s=s.replace('if (logic != null && fightRenderer != null)\n            logic.frameProduced -= fightRenderer.Apply;\n        fightRenderer?.Dispose();\n        if (visualRoot)\n            Destroy(visualRoot);', '''if (logic != null && renderWorld != null)
            logic.frameProduced -= renderWorld.Apply;
        try
        {
            logic?.Dispose();
        }
        finally
        {
            renderWorld?.Dispose();
        }''')
s=s.replace('Destroy(joystickRoot);', 'UnityEngine.Object.Destroy(joystickRoot);')
s=s.replace('        fightRenderer = null;', '        renderWorld = null;\n        logicWorld = null;')
s=s.replace('        visualRoot = null;\n','')
s=s.replace('private void Update()', 'protected override void Advance(float deltaTime)')
s=s.replace('Time.deltaTime','deltaTime').replace('fightRenderer.Update(', 'renderWorld.Update(')
s=s.replace('                Shutdown();','                Close();')
s=s.replace('                Oathx.Core.XPluginUtility.FireEvent(new HomeLoadFailed());','                Fail(error);')
# Delegate failure handling to PlayWorld.Update so notification precedes closing.
a=s.index('        catch (Exception error)',s.index('protected override void Advance'))
b=s.index('    /// <summary>Discard gestures',a)
s=s[:a]+'''        catch (Exception error)
        {
            Fail(error);
        }
    }

'''+s[b:]
# Poll focus at the single application tick entry; UI components remain presentation-only.
s=s.replace('            ReadPointer();', '''            if (focused != Application.isFocused)
            {
                focused = Application.isFocused;
                OnApplicationFocus(focused);
            }
            ReadPointer();''')
a=s.index('    /// <summary>Release owned runtime state if the scene is destroyed externally.')
b=s.index('    /// <summary>Quantize host coordinates',a)
s=s[:a]+s[b:]
# State/scene ownership previously owned by HomeSystem.
insert='''    /// <summary>Owned asynchronous scene request.</summary>
    private AsyncOperation loading;

    /// <summary>Owned loaded scene.</summary>
    private Scene scene;

    /// <summary>Configured scene identity.</summary>
    private string scenePath;

    /// <summary>Entry cameras restored when Home closes.</summary>
    private readonly List<Camera> entryCameras = new List<Camera>();

    /// <summary>Entry listeners restored when Home closes.</summary>
    private readonly List<AudioListener> entryListeners = new List<AudioListener>();

    /// <summary>Last observed application focus.</summary>
    private bool focused = Application.isFocused;

'''
pos=s.index('    /// <summary>Pure logic owner')
s=s[:pos]+insert+s[pos:]
sys=Path('GameCLI/examples/unitys/rpg3x/runs/20261204-play-world/System-before.cs.txt').read_text(encoding='utf-8-sig')
a=sys.index('    /// <summary>Load Home while keeping App')
b=sys.index('    /// <summary>Report a recoverable failure',a)
methods=sys[a:b]
methods=methods.replace('!IsActive()', 'state != PlayWorldState.Loading')
methods=methods.replace('Fail(error ?? "Unity rejected the Home scene load.");','Fail(new InvalidOperationException(error ?? "Unity rejected the Home scene load."));')
methods=methods.replace('Fail("Home camera is missing.");','Fail(new InvalidOperationException("Home camera is missing."));')
methods=methods.replace('            foreach (GameObject root in scene.GetRootGameObjects())\n            {\n                world = root.GetComponentInChildren<HomeSceneHost>(true);\n                if (world)\n                    break;\n            }\n            if (!world)\n                throw new InvalidOperationException("Home runtime bindings are missing.");\n\n            world.Initialize(controller);', '''            HomeSceneBindings bindings = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                bindings = root.GetComponentInChildren<HomeSceneBindings>(true);
                if (bindings)
                    break;
            }
            if (!bindings)
                throw new InvalidOperationException("Home scene bindings are missing.");
            bindings.Bind(this, controller);''')
methods=methods.replace('            Fail(error);','            Fail(new InvalidOperationException(error));')
methods=methods.replace('        XPluginUtility.FireEvent(new HomeReady());','        CompleteLoad();')
methods=methods.replace('        world = null;\n        XPluginUtility.FireEvent(new HomeClosed());','        loading = null;\n        CompleteClose();')
lifecycle='''    /// <summary>Start asynchronous loading owned by this world.</summary>
    protected override void BeginLoad()
    {
        XCoroutine.Run(LoadScene());
    }

    /// <summary>Release active resources and drain an unfinished scene load.</summary>
    protected override void BeginClose()
    {
        if (cameraController)
        {
            cameraController.Follow(null);
            cameraController.SetPointerBlocker(null);
        }
        try
        {
            ReleaseSceneState();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            XCoroutine.Run(CloseScene());
        }
    }

'''
pos=s.index('    /// <summary>Release presentation and host references')
s=s[:pos]+lifecycle+methods+s[pos:]
(root/'Assets/Scripts/Systems/Home/HomeWorld.cs').write_text(s,encoding='utf-8')
for rel in ['Assets/Editor/HomeAssetsSetup.cs','Assets/Editor/HomeJoystickSetup.cs']:
    p=root/rel
    p.write_text(p.read_text(encoding='utf-8-sig').replace('HomeSceneHost','HomeSceneBindings'),encoding='utf-8')
