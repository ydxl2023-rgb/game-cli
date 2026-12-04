# Original RPC generator acceptance

The rpg3x generator source was restored to the development source after confirming that the previous rpg3x HEAD and development content matched, and every working-tree difference belonged to the two withdrawn RPC generator changes. No unrelated generator changes were discarded. Development was read-only.

The original generator produces `RpcInterface : IRpcInterface` and `Rpc`, with a default transport sender. It does not generate Initialize, Shutdown, XRpcRemote, or a replaceable interface handle. The product can inherit `Rpc` in its own `XRpc` class.

## Reproduce acceptance

Requires .NET SDK/runtime 9. In this directory, use PowerShell 7:

```powershell
dotnet build ./Acceptance.csproj -c Release -t:Rebuild --nologo
dotnet run --project ./Acceptance.csproj -c Release --no-build
```

The project loads `../../../client/Assets/WidgetGenerator.dll` as its analyzer. Generated classes are real compiler output under `obj/generated`, not handwritten replacements. `bin/obj` are ignored. Shared compilation is disabled to avoid retaining an older analyzer in a compiler server.

Eleven assertions verify `Rpc.EnterHome(ReqEnterHome)` sends through `CallTcpHash` with the original calculated FNV-1a hash and identical request, explicit hash forwarding through an inherited static entry, generated interface implementation, absence of generated lifecycle/remote-handle types, and TCP protocol metadata retention. The transport is a recording test double; this is not a socket, local session, database, or Unity runtime test.

## Generator build and deployment

The original project targets netstandard2.0 with Microsoft.CodeAnalysis.CSharp and Microsoft.CodeAnalysis.Workspaces.Common 3.8.0. Its AfterBuild copy target also rewrites the Unity `.meta` file, so this check built an isolated temporary copy of that project with only this deployment target removed. The generator source itself was unchanged. It ran `dotnet build -c Release -t:Rebuild -p:UseSharedCompilation=false`, then copied only the resulting `WidgetGenerator.dll` to `client/Assets/WidgetGenerator.dll`. The existing asset `.meta` was preserved.

An initial incremental build retained the previous DLL because restoring the original source also restored its older modification time. An explicit generator Rebuild corrected this; final acceptance was rebuilt and passed against the deployed restored DLL. Use Rebuild when restoring earlier source snapshots.

Final build: zero warnings and errors. Final executable result: `PASS 11 original generator assertions`.

Restored source SHA256: 805E4FD1EFD92451BCEA4784A5FD57D31CA05BC835AE635F398F0DA3352B6D1C

Deployed analyzer SHA256: 72790AB3E90D5AB5AB4FFAD016EB88A27EFC4BCC779756DAF8173373BE03702C
