# bool event callbacks

Only rpg3x LocalPackages/com.oathx.core/Runtime/XEventModule.cs gains a Func<T, bool> Subscribe overload. It adapts to the existing void registration path; results are ignored by dispatch, preserving IDs, ordering and cleanup. Existing void signatures and dispatcher remain unchanged.

LoginSystem.OnEnterGame now returns false for rejected entry or send failure, true after Host submission. No new timeout, tracking state or business forwarding method.

Six actual-source event tests pass (events-result.txt): mixed method-group compatibility, false continues, subscription identity/removal, bulk removal, deferred registration and next-dispatch callback. Unity checks in unity-result.txt cover protocol rejection then real Host/Login to Home and return to Login. Code and architecture checks cover 51 handwritten product files; framework legacy code was not mass-formatted. Core/development Skills record semantics.
