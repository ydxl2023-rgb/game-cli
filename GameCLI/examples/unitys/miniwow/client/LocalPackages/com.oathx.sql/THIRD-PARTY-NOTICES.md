# SQLite native dependency

This package redistributes the unmodified official SQLite **3.54.1 Windows x64** shared library at `Plugins/x86_64/sqlite3.dll`.

- Official download: https://www.sqlite.org/2026/sqlite-dll-win-x64-3540100.zip
- Download listing and published SHA3-256: https://www.sqlite.org/download.html
- SQLite copyright/public-domain declaration: https://www.sqlite.org/copyright.html

SQLite deliverable code and documentation are dedicated to the public domain. The official declaration permits redistribution of compiled binaries. No third-party managed SQLite wrapper is included by this notice.

The downloaded archive's SHA3-256 was verified against the official published value. The extracted library reported version 3.54.1 through sqlite3_libversion. Exact archive and binary hashes are recorded in native-provenance.json.

Android ARMv7 and ARM64 libraries are compiled from unmodified public-domain SQLite 3.54.1 amalgamation source fetched from https://www.sqlite.org/2026/sqlite-amalgamation-3540100.zip . The Android archive and file hashes in native-provenance.json were measured locally. They pin reproducible inputs and outputs. The Android libraries dynamically link only the Android NDK system interfaces libc, libm and libdl. Windows and Android binaries have separate deployment paths. See Native~/build.py for NDK version, exact options and checks.
