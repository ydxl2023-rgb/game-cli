# Monster death dissolution

Status: self-tested (2026-12-10). Unity acceptance PASS ALL; Console errors 0.

Source: legacy XFightLogic.InstallDeadEvent, XUnitShape.Dissolve and Sources/Core/XEffect/XStaticEffect.cs. Non-hero death starts a six-second _Clip 0-to-2 Ease.InCubic material animation immediately, while Dead animation plays. No separate particle scatter exists in this source chain.

The original Character.Dissolve resource, CenterDissolve shader, noise09 texture and default texture are copied with their GUIDs into Assets/Data, retaining relative directories. Runtime copies inherit each opaque body/weapon material texture. Shared resources remain unchanged; private copies restore borrowed renderer slots and are destroyed on actor disposal or world exit. Player and building deaths are excluded.

HomeVirtualWorld schedules monster corpse removal for six fixed-point seconds after logical death. Removal occurs after the completed simulation update; Despawn is delivered on the next frame. DisplayWorld animates the dissolve independently and never determines logical removal. Pause freezes both worlds. Dead monsters remain excluded from saves and targets; removal releases navigation, AI bindings and effects.

Evidence: runs/20261210-dissolve. Source assets and hashes in assets.json. Original shader is preserved unless actual pipeline validation shows adaptation is required. No additional fragment/particle effect is claimed.

Actual five-profession runtime verification covered Dead flags, initial/cubic clip progression, pause/resume, retention before six seconds, actor/view/material removal, unaffected live neighbour, player/building exclusion and mid-effect world-exit cleanup. Screenshots at 0/2/3.5 seconds were visually inspected; original shader renders correctly in the current URP Editor. No Player build was run. The first probe attempt ran before configuration initialization during a queued editor reload; that diagnostic is retained in unity-first.txt. The final clean Play Mode run passed. Temporary probe removed through AssetDatabase.


## Warband emission textures (2026-12-14)

ActorDissolve uses the first assigned texture from _BaseMap, _MainTex and _EmissionMap, preserving tiling and offset. Warband stores its visible colors in emission. WarbandProbe verifies the source texture, UV settings, mid-effect clip and completion for all eight templates. Evidence in runs/20261214-warband-dissolve.
