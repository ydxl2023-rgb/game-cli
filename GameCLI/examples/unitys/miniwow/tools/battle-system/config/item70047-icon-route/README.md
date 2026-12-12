# Exact two-icon native import-only queue

This changes only MiniwowBattleSettlementSetup.cs after author93a78eb403fb84c68482c808e64aba8d826c9f1962d6e31c6adaabd7584e47d8. Helper07 is independent and unchanged. All earlier sealed author/config/fix payloads remain frozen. Wait for A's current R lease to end; B did not operate Unity or the main product.

Copy the frozen author and the byte-exact item70047-commonicon-native-request.json into their manifest paths, then compile through A's normal stopped queue. The existing request/result files are reused:

1. Write Library/GameCLI/BattleSystem/settlement-ui.request.json with {"operation":"item70047-preview"}; preserve settlement-ui.result.json. Preview validates exact request SHA db7582f10b4d5ddc2849715c8def66cead99c0ba5c453a4f85da1f5384e2eafa, both source/metadata/prepared hashes and PNG original dimensions, formal paths, existing fixed Reward and destination conflict policy. It creates/imports no asset; native fields are null because no import is claimed.
2. Write the same request file with {"operation":"item70047-import"}; preserve the result. Only the exact Common/Icons/big_key.png and small_key.png destinations may import. Inputs are the existing prepared154×157 and48×48 PNGs. Different existing pixels are rejected before either import; matching existing assets retain their native GUIDs.

The route calls the existing Import(JToken) algorithm unchanged, then uses the actual established ReadTextureSettings/SetTextureSettings overload to add FullRect mesh, centered pivot/alignment, zero border and max2048. It requires both LoadAssetAtPath<Sprite> results, exact dimensions, all declared Sprite importer parameters and mutually distinct nonempty native GUIDs different from the fixed Reward GUID. Actual values are returned. Source/prepared pixels are not regenerated, and no asset/meta/YAML is authored by hand.

The route neither calls Author.Build nor regenerates eight pages, changes item config, invokes validation fixtures, enters Play, saves a scene or globally calls SaveAssets. It verifies that fixed Reward PNG/meta/GUID, UIFight prefab bytes and formal item table bytes remain unchanged. Its stopped native guard and explicit request polling follow the existing author. Reference mechanisms actually read: Import, MiniwowBattleBossHealthSetup's FullRect settings, and MiniwowOpeningEffectsSetup's pivot/alignment settings. Source drift remains stale and was not refreshed.

Actual-assembly497-source/151-reference compile and CodeVerify pass; Native preview/import must still be run by A. The prepared PNG hashes/request contract are in the manifest. This is resource closure for an already referenced formal item; current14 Rules grant70047 in0 cases and the existing fixed Reward sprite was already valid.
