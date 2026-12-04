# XRpc generator acceptance

This executable loads the deployed `client/Assets/WidgetGenerator.dll` as a Roslyn analyzer. It compiles and executes the generated XRpc/XRpcRemote and legacy Rpc implementations. The generated entry points are not handwritten test doubles.

## Reproduce

Requires .NET SDK 9 or later with the .NET 9 target/runtime available. From this directory, run using PowerShell 7:

```powershell
dotnet run --project ./Acceptance.csproj -c Release --nologo
```

Compiler-generated sources are available under `obj/generated/`. Build outputs and intermediate sources are ignored by Git.

## Coverage

Twenty-seven assertions cover calls before initialization, local binding and callback forwarding, remote replacement without disposal, HTTP request and Action<int,T> callback forwarding, Local calls with and without arguments, explicit TCP hash forwarding, unsupported transport failure, Shutdown without disposal, calls after Shutdown, null initialization rejection, legacy IRpcInterface/Rpc naming compatibility, remote method protocol attributes (HTTP/Local session and explicit/default hash), attributes on every remote method, and absence of duplicate protocol registration attributes on static forwarding methods.

Transport methods are deterministic test doubles. This validates generated routing and lifetime semantics, not actual HTTP networking, Unity compilation, or LocalServer database persistence. Product integration is verified separately.

## Result

The archived `results.txt` records the run against the deployed analyzer. Validated deployed analyzer SHA256: `D03CC12179C2E811C8EADAEF38DB38E01941661E3A7253C07AEA59F472163A55`.
