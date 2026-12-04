# Local RPC acceptance

58 assertions PASS using actual XLocalRpc source, no Unity stubs. Run dotnet run --project Acceptance.csproj. Covers dedicated worker identity, FIFO/correlation, queue saturation, handler failures, cleanup thread, closed admission and 50 concurrent Call/Dispose races.

CallAsync never waits for queue capacity. Caller must provide a detached DTO and must not mutate it after admission. Handler is synchronous and must not wait for another queued request on this same channel. Dispose synchronously drains accepted calls and joins the worker; lifecycle shutdown may wait for active storage operations. Worker self-disposal is rejected. Cleanup exceptions are surfaced by Dispose. This transport is in-process RPC, not a network server.
