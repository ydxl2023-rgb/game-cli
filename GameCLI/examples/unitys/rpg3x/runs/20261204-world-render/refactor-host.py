from pathlib import Path
import re
root=Path('GameCLI/examples/unitys/rpg3x/client')
s=Path('GameCLI/examples/unitys/rpg3x/runs/20261204-world-render/HomeWorld-before.cs.txt').read_text(encoding='utf-8-sig')
a=s.index('/// <summary>Presentation parameter')
b=s.index('/// <summary>Owns the local Home')
s=s[:a]+s[b:]
s=s.replace('using Oathx.Render;', 'using Oathx.Battle.Render;').replace('public sealed class HomeWorld : MonoBehaviour','public sealed class HomeSceneHost : MonoBehaviour')
s=s.replace('/// <summary>Owns the local Home fight, navigation, manual input, and scene presentation.</summary>','/// <summary>Connects Unity resources and input to the logical Home world and its frame renderer.</summary>')
for name in ['battles','controlledActor','navigation','animator','position','previousViewPosition','currentViewPosition','targetViewRotation','turnSpeed','locomotionGrace','locomotionSpeed','movementGoal','actorId']:
    s=re.sub(r'    /// <summary>[^\n]*</summary>\n    private [^\n]*\b'+name+r'[^\n]*;\n\n','',s)
s=s.replace('public IFightRuntime runtime\n    { get; private set; }','public IFightRuntime runtime\n    { get { return world?.runtime; } }')
pos=s.index('    /// <summary>Independent original hero visual.')
s=s[:pos]+'    /// <summary>Pure logic owner for the loaded Home scene.</summary>\n    private HomeWorld world;\n\n'+s[pos:]
a=s.index('            var map = navigationAsset.CreateMap();')
b=s.index('            cameraController = controller;',a)
s=s[:a]+'''            var spawn = F64Vector3D.FromRaw(ToFixed(setting.spawnX).Raw, 0, ToFixed(setting.spawnZ).Raw);
            world = new HomeWorld(navigationAsset.CreateMap(), setting.fightId, setting.actorId,
                setting.campId, spawn, ToFixed(hero.GetBaseAttributes().Speed), f64.Ratio(1, setting.tickRate));
            previousInput = world.actor.input;
            visualRoot = new GameObject("HomeActors");
            visualRoot.transform.SetParent(transform, false);
            fightRenderer = new XFightRenderer(runtime.fightId, visualRoot.transform, actorPrefab);
            world.frameProduced += fightRenderer.Apply;
            world.Start();
            fightRenderer.TryGetView(setting.actorId, out actorView);
'''+s[b:]
def body(signature,new):
    global s
    a=s.index(signature)
    start=s.index('{',a)
    depth=1
    end=start+1
    while depth:
        if s[end]=='{': depth+=1
        elif s[end]=='}': depth-=1
        end+=1
    s=s[:start]+'{\n'+new+'    }'+s[end:]
body('public bool RequestMove(Vector3 worldPosition)', '''        if (world == null)
            return false;
        var target = F64Vector3D.FromRaw(ToFixed(worldPosition.x).Raw, 0, ToFixed(worldPosition.z).Raw);

        return world.RequestMove(target);
''')
body('public void StopMove()', '''        world?.StopMove();
''')
s=s.replace('                battles.DestroyFight(runtime, out var frame);','                world.Dispose();')
body('private void ReleaseSceneState()', '''        if (joystick)
        {
            joystick.pressedChanged -= OnJoystickPressedChanged;
            joystick.Cancel();
        }
        if (joystickRoot)
            Destroy(joystickRoot);
        if (world != null && fightRenderer != null)
            world.frameProduced -= fightRenderer.Apply;
        fightRenderer?.Dispose();
        if (visualRoot)
            Destroy(visualRoot);
        if (hero != null)
            hero.Destroy();
        joystick = null;
        joystickRoot = null;
        world = null;
        previousInput = null;
        fightRenderer = null;
        hero = null;
        visualRoot = null;
        actorView = null;
        cameraController = null;
        cameraView = null;
        accumulated = 0;
        keyboardMoving = false;
        pointerPressed = false;
''')
a=s.index('            actorView.localPosition = Vector3.Lerp(')
b=s.index('\n        }\n        catch',a)
s=s[:a]+'            fightRenderer.Update(Time.deltaTime, (float)(accumulated / step));'+s[b:]
s=s.replace('controlledActor.input','world.actor.input')
s=s.replace('            navigation.StopAgentImmediately(actorId);\n            movementGoal = null;\n','')
body('private void Step()', '''        world.Update(world.deltaTime);
''')
a=s.index('    /// <summary>Accept an input destination')
b=s.index('    /// <summary>Stop obsolete routes',a)
s=s[:a]+s[b:]
s=s.replace('new Vector3(0f, position.Y.Float, 0f)', 'new Vector3(0f, world.position.Y.Float, 0f)')
s=s.replace('        manual.SetMoveDirection(F64Vector3D.FromRaw(', '        world.SetMoveDirection(F64Vector3D.FromRaw(')
(root/'Assets/Scripts/Systems/Home/HomeSceneHost.cs').write_text(s,encoding='utf-8')
for rel in ['Assets/Scripts/Systems/Home/HomeSystem.cs','Assets/Editor/HomeAssetsSetup.cs','Assets/Editor/HomeJoystickSetup.cs']:
    p=root/rel
    p.write_text(p.read_text(encoding='utf-8-sig').replace('HomeWorld','HomeSceneHost'),encoding='utf-8')
