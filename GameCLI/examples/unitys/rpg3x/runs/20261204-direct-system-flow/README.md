
## 2026-12-04 Direct system flow

Removed Master homeRequested/homeCreated/closing/failed, HomeWorld heroRequestId/responseRegistered and PlayWorld started. Master now has no fields and dispatches system lifecycle events directly. Home response subscription ends when the response is consumed in Update. Actual input history and async resource lifetime remain owned by their existing components.

Validation: 28 PlayWorld lifecycle checks passed; real Unity login, rejection/retry, joystick movement/animation, normal return, cancellation during Load, injected running-world failure, and reentry passed. CodeVerify policy12 code and architecture checks: no errors. Console recorded one temporary test-marker sharing violation (HomePartitionProbe.Check), not a product exception; probe subsequently completed PASS ALL and has been removed. The injected failure is intentionally logged as a warning. No remote stale-response isolation is claimed.

Evidence: runs/20261204-direct-system-flow. This supersedes the prior systems-style review that justified Master's mirrored lifecycle fields.
