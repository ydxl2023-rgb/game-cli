from pathlib import Path
p=Path('GameCLI/examples/unitys/rpg3x/client/Assets/Scripts/Systems/Home/HomeWorld.cs')
s=p.read_text(encoding='utf-8-sig')
a=s.index('    /// <summary>Submit a world destination')
b=s.index('    /// <summary>Start asynchronous loading',a)
block=s[a:b]; s=s[:a]+s[b:]; a=s.index('    /// <summary>Create the default configured hero'); s=s[:a]+block+s[a:]
a=s.index('    /// <summary>Sample Unity input and advance fixed simulation steps.')
b=s.index('    /// <summary>Discard gestures',a)
block=s[a:b].replace('    protected override void Advance(float deltaTime)','    /// <param name="deltaTime">Application frame duration.</param>\n    protected override void Advance(float deltaTime)')
s=s[:a]+s[b:]; a=s.index('    /// <summary>Load Home while keeping App'); s=s[:a]+block+s[a:]
a=s.index('        try\n        {\n            logic?.Dispose();',s.index('private void ReleaseSceneState'))
b=s.index('    /// <summary>Discard gestures',a)
s=s[:a]+'''        try
        {
            logic?.Dispose();
        }
        finally
        {
            try
            {
                renderWorld?.Dispose();
            }
            finally
            {
                try
                {
                    if (hero != null)
                        hero.Destroy();
                }
                finally
                {
                    joystick = null;
                    joystickRoot = null;
                    logic = null;
                    previousInput = null;
                    renderWorld = null;
                    logicWorld = null;
                    hero = null;
                    actorView = null;
                    cameraController = null;
                    cameraView = null;
                    accumulated = 0;
                    keyboardMoving = false;
                    pointerPressed = false;
                }
            }
        }
    }

'''+s[b:]
p.write_text(s,encoding='utf-8')
