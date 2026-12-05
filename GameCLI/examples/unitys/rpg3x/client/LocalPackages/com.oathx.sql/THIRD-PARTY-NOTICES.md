# SQLite native dependency

This package redistributes the unmodified official SQLite **3.54.1 Windows x64** shared library at `Plugins/x86_64/sqlite3.dll`.

- Official download: https://www.sqlite.org/2026/sqlite-dll-win-x64-3540100.zip
- Download listing and published SHA3-256: https://www.sqlite.org/download.html
- SQLite copyright/public-domain declaration: https://www.sqlite.org/copyright.html

SQLite deliverable code and documentation are dedicated to the public domain. The official declaration permits redistribution of compiled binaries. No third-party managed SQLite wrapper is included by this notice.

The downloaded archive's SHA3-256 was verified against the official published value. The extracted library reported version 3.54.1 through sqlite3_libversion. Exact archive and binary hashes are recorded in native-provenance.json.

This native dependency is Windows x64 only. Other target platforms require their own verified native SQLite build and Unity plugin configuration. Unity import settings must enable this binary only for Windows x64 Editor/Standalone; metadata is managed by Unity, not hand-authored here.
