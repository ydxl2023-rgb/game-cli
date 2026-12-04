# Direct local HTTP replies

Run `dotnet run --project HttpRuntimeTests.csproj`. Compiles actual product RPC runtime and parser sources; host supplies Unity/network stubs. Does not claim live HTTP server connectivity.

33 assertions: retains 27 callback/session/serialization checks and adds explicit callback rejection before body-only handler execution, deferred receive queue dispatch, detached response data, once-only consumption and shutdown clearing pending replies.

Body-only offline HTTP handlers post replies through CallLocal (product Rpc.Post forwards to it). Clients use registered RpcServerCallClient receivers and pass null as the generated HTTP completion argument. An explicit callback for a body-only handler is rejected before execution; original two-argument handlers retain callback support. No generator changes.
