# HomeEntity independent acceptance

Run dotnet run --project Acceptance.csproj from this directory.

Actual production HomeEntity, Hero/Unit/Item/Skill/Talent entities, ItemSchema, generated configs and XNumerical are compiled. XEntity lifecycle and Initialize attribute plus Unity Debug are host stubs; real manager registration and HomeWorld scene bridge require separate Unity validation.

Includes prior 3328 regressions and Home ownership tests: no eager hero creation, first creation/unlock/save, same normalized path retains same hero and unsaved progress, wrong identity/path atomic rejection, save/no-op, recreate/load, backup recovery, initialization IO failure, save IO failure retains dirty state and retry succeeds, old locked save unlocked persistently, Destroy drops reference without saving.

See results.txt for exact counts. Production code and Unity were not modified by this acceptance task.
