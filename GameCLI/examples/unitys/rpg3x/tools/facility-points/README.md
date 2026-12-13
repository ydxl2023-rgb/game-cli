# Facility point synchronization

Run from the Unity editor using a hidden `dotnet` process:

```
dotnet run --project <rpg3x>/tools/facility-points/facility-points.csproj -- --project <rpg3x> --input <points.json>
```

Input is an array of `{ "id": 3, "x": 1, "y": 0, "z": 14, "yaw": 0, "radius": 2.5 }`.
The command writes only Facility X/Y/Z/Yaw/Radius cells, exports isolated configuration copies with the existing e2cs tool, then publishes the source workbook and three Facility runtime outputs. Existing output files are required. All output files are opened exclusively before publication; exceptions during writes restore original bytes. Abrupt process termination or hardware failure is outside this in-process rollback guarantee.

Validated with a temporary project copy: successful ID3 edit/export, unknown ID rejection and locked output rejection; failure cases retained all four output hashes. Actual project configuration was not modified during command tests.

Publication compares the exclusively locked source with the pre-export snapshot; concurrent Excel saves abort without replacing user edits. Exported name IDs must match current Facility IDs and exist in the current language catalog; otherwise a full configuration export is required. Temporary-fixture regression covered concurrent edits (exit1, changed source preserved) and absent language references (rejected).
