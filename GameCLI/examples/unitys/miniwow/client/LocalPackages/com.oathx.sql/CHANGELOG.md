# Changelog

## 0.2.0

- Add Android IL2CPP support for ARMv7 and ARM64 with native dependency validation and reproducible builds.
- Use a static SQLite authorizer compatible with the Android player AOT backend.
- Retain the original Windows binaries. Run standalone host checks on .NET 10.

## 0.1.0

- Add pure C# SQLite facade with explicit parameter types and detached rows.
- Add atomic serialized transactions and consecutive schema migrations.
- Guard automatic rollback, unsupported transaction control and disposed connections.
- Bundle verified official Windows x64 SQLite and reject unsupported Player targets.
