# Independent Login review

Reviewed LoginSystem, LoginEntity, UILogin and VMLogin without editing their implementation. Compared AUTHOR-STYLE.md and actual XNetRpc.TryCreateServer implementation.

No blocking behavioral regression found in the reviewed changes.

- One pendingRequestId is sufficient for the supported serial Host → Login flow: each outbound stage creates a new GUID, accepted responses clear the previous request, and old/repeated replies cannot match the next stage. OnDetive, timeout and failure clear it. This relies on protocol routing returning the correct response type; it is not protection against a server intentionally replying through a wrong protocol method using another request ID.
- TryUseLoginEndpoint rejects invalid URI/scheme and mismatched local server/session without ordinary exceptions. HTTP/S creation uses existing framework API. XNetRpc.TryCreateServer can still throw for missing factory or construction failure, so retaining an actual request boundary catch is justified. Remote transport was not exercised in this review.
- ApplyLogin validates before all mutations. Catch is narrowed to its InvalidOperationException; UI refresh and LoginSucceeded dispatch occur outside, so unrelated Home transition failures are no longer mislabeled as invalid login data.
- Entity retains selection lock, server validation and persistent account identity. Widget retains no-notify dropdown refresh, one listener and strongly typed UI requests. VM names/types/order remain intact.

Minor formatting observations sent to parent: UILogin.Bind override should precede public Invalidate under the member-order convention; LoginEntity.CopyServer multiline initializer still opens its brace on the declaration line.

This is independent static review, not an additional Unity execution. Runtime evidence is produced by the integrating parent agent.
