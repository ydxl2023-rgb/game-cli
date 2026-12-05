# RPC receiver bool convention

All three handwritten RpcServerCallClient methods under Assets/Scripts are bool: LoginSystem.Host, LoginSystem.Login, HomeWorld.EnterHome. Existing rejected/ignored/failure branches return false; accepted handling returns true. Returns documentation describes each step. No added guards or exception wrappers.

XNetRpc, WidgetGenerator, outbound interface declarations, DTOs and LocalServer methods unchanged. Runtime already invokes receivers through MethodInfo.Invoke and ignores returned values; no network reply or broadcast short-circuit is introduced.

Manual inspection covered all three methods and branch meanings. Code/architecture checks cover 51 handwritten product files, zero errors. Unity runtime evidence is unity-result.txt, including protocol rejection, real Host/Login/Home dispatch and return to Login. Probe archived and removed after verification. Skills updated: rpc-protocol, development-rules, confirmed conventions.
