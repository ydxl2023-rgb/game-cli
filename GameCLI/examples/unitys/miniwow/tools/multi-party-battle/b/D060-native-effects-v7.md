# 060 native effect increment v7

This increment leaves frozen v6 artifacts intact. Apply MW-060-native-effects-v7.patch after v6 code; updated nine-file hashes are candidate-060-v7-files.json.

Actual original `BattleCharacterEntity.PlayParticle` sets the newly created particle's world rotation to Quaternion.identity after setting parent/local offset, then direction scale. v6 preserved prefab root rotation. That was observably different for e_skill_fs_aoshu_mingzhong_1 (source -90°X) and e_skill_qxz_shanxiandaji_shifa_1 (source composite quaternion). The one-line consumer correction is confined to SpawnSourceEffect; source prefab transforms and asset identity remain original. Exact actual method hash and recovered CAB/PathID identities are source-effect-rotation-evidence-v7.json. NormalBullet's later source-directed rotation still overrides the bullet explicitly as the original does.

The source map is now a separate battle-input-v7/bindings.json with19 plays, adding only original wolf attack30030 for the explicit four-member101001 extension. Original first-stage single-member reports still bypass the new source map entirely, preserving signed-off legacy presentation. Other eighteen plays, models, heads, reward art and24 image import mappings are unchanged; new battle-input-v7/imports.json is byte-identical to v6 imports.

M must apply source-table-request-060-play30030-v7.json after or merge it into the v6 FightPlay source sheet/export. It adds only original source cast/hit/bullet metadata to existing30030; existing Clip/Duration/HitTimes and local v2 calculation remain unchanged. No new language row or hardcoded skill-name NumID is added.

One additional original FX is required: ef_pre_gw_zhua_hit_01. effect-recovery-selection-03.json records the exact106 manifest selection, MD5/length/little-endian CRC and the existing collector materials/models/textures dependency set. M alone recovers and collects to Library and writes tools/multi-party-battle/extra-effects-03-source.json/imports.json. The installer now reads all three explicit collected source files and creates the exact original prefabs. New root actual CAB externals must be checked after recovery; the selection document does not falsely claim they were already read before download.

The new installer source/import JSON paths point to battle-input-v7. Existing resources are reused by the established installer with destination/hash/GUID checks; no same-name substitute or generic HitSpark/Bullet is permitted for the new multiplayer wolf path.
