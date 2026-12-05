# Shared UIJoystick acceptance

Production: move/rename HomeJoystick to Systems/Common/UI/UIJoystick.cs; HomeWorld/HomeRenderWorld use UIJoystick. Component has no world/actor/camera dependencies. Retained all input behavior and serialized fields. Shared prefab at Assets/Data/Widgets/Common/Micros/Joystick.prefab, textures in adjacent Joystick folder. HomeJoystickSetup remains a Home installer using the shared asset.

AssetDatabase preserved script GUID bd1164bb3e9d1ca47826067b061449fb and prefab GUID 5ea5e5c9789210045baf73aa88841376. Asset move records in migration.txt / migration-art.txt. No YAML/meta hand edits or runtime reference repair.

Initial input probe failed because imported runtime pad reference was unassigned after script rename, despite correct source fileID. Early size/layout hypotheses were disproved (260 pad, 100 handle, correct screen points). Force-reimport of prefab and Home scene restored original serialized references; reimport.txt verifies both. Failures retained for diagnosis. Final runtime log verifies actual refs, offset80, normalized axis1, no pointer theft, independent prefab instances, disable reset, Home movement/animation, outside release, one event per transition and unload cleanup: PASS ALL.

Code/architecture checks: 51 handwritten files, zero errors. Unity final compile/console results archived. Temporary Editor probes removed. No commit/push.
