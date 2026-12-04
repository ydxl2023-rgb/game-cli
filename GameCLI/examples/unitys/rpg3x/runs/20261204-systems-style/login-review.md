# Login review

Read original rts3x LoginSystem.Active, ReqServerHost, ReqLogin and TryParseRedirect; checked target XNetRpc.TryCreateServer (throws for absent factory; not a blanket exception-to-false API).

- LoginSystem: one pending request identity for sequential Host/Login, preserving fresh identity for each request, timeout and stale reply rejection. Endpoint parsing/unsupported scheme/local binding rejection use Try/bool rather than exceptions. Malformed successful login catch narrowed to ApplyLogin; exceptions in UI/event consumers no longer reported as authentication errors. Removed redundant nested selection branch. Retained explicit CloseWidget type array required by OX013.
- LoginEntity: preserved account identity, atomic catalog update, detached snapshots, persisted selection and authorization invariants. Unified XML and separated persistence from assignments.
- UILogin: reviewed dropdown index mapping and listener ownership; unchanged binding order and VM names. Unified XML comments.
- VMLogin: retained field names, order and Sync types; unified comments.

Product differences: explicit button and server selection; local one-argument RPC handlers post replies to tagged methods, so the original callback chain is not copied literally. Real request correlation and timeout remain to support late replies and retry. Current framework UI guards retained as required by development-rules.
