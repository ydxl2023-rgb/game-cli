# Old player source audit

Read-only sources:
- programmer/code/Scripts/Game/Entity/XMasterEntity.lua: Init, InitHeros, AddHero, GetHero, SyncPlayer, SyncFight.
- server/project/server/app/entity/player.js: player fields, getSchema/display, resource and hero lookup.
- server/project/server/app/entity/fight.js: constructor, getSchema, over.
- server/project/server/app/entity/chapter.js: initial progression.

XMasterEntity owns pid/vip/resources/heros/chapters. InitHeros builds all Type=Hero entries sorted by configuration ID, locked at level 1; GetHero looks up configuration ID even though entity ID is a sequence. Server heros is keyed by hero configuration ID, heroMap is runtime-only. Do not migrate old SQL hero identities to Lua sequence identities.

Player schema additionally has name/loginAt/leaveAt/activeAt/everLogin/speedUp. Runtime transport resend state and modules must not be serialized into the new player DTO.

Server resource representation is pairs [id,number], while Lua Grab/Cost uses named fields; new DTO should use one typed shape. Cost also has a suspicious positive insertion when missing; do not copy blindly.

Fight initializes Endless, Challenge and GameCopy chapter groups. Each chapter starts chapterId plus curLayer=1, maxLayer=1, curLevel=1. Win increments curLayer, loss decreases with floor 1, maxLayer is historical maximum. Main controlled hero ID is a current product addition, not a field verified in these old sources.

Planned acceptance: v2 single hero migration preserving values and item GUID/children; complete configured hero roster with per-hero rank/equipment ownership; master resources/chapter/selection full round trip; generated Login RPC serialization; MasterEntity detached initialization; repeated login and DB reopen; existing selected hero retained.
