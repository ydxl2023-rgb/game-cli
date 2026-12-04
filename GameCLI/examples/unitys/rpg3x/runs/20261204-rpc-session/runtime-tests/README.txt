Run with PowerShell 7:
pwsh.exe -NoProfile -File ./Run.ps1

Compiles actual XLocalSession, XNetSession, XNetPacket, XNetInternalParser,
INetParser, XNetUtility and XNetMessageQueue from the product checkout.
Uses the Unity checkout's Newtonsoft.Json DLL. No Unity process is started.

Scope: packet ownership, pooled reuse, 70KB DTO growth, exact decimal JSON,
boolean serialization, same-thread dispatch, handler errors, queue draining,
closed sessions and registered custom hash name resolution.

Stubs: UnityEngine.Debug; unused legacy LitJson methods (throw if called);
XNetRpc.GetProtocolNameByHash maps test hash 123456 to EnterHome.
The separate ../acceptance suite compiles real XNetRpc and covers generated
request/response routing, protocol maps, SQLite, shutdown and restart.

result.txt records the latest 13 passing runtime checks.
codeverify.json records all source findings; historical package findings
remain. XLocalSession has zero findings and all sources parse successfully.

Supersedes the previous global RegisterOffline/CallOffline experiment and
its runs/20261204-xrpc/offline-tests fixture; that API has been removed.
