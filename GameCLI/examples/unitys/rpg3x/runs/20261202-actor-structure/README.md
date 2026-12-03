# Actor structure verification

- UnityCLI compile --wait completed; final Console query returned zero errors. See compile.json and console.json.
- `dotnet run --project ActorStructure.csproj` compiled the actual Battle sources and passed 24 behavioral checks. See results.json. This is a standalone logic test, not a Unity scene/gameplay test.
- `pwsh.exe -File legacy-runtime-verify.ps1 -Project <rpg3x/client>` tested the Unity-built oathx.battle.dll and passed the existing four runtime regression groups. See runtime-results.json.
- GameCLI's local CodeVerify engine was invoked directly through `dotnet GameCLI/clis/code-verify/bin/Release/net8.0/CodeVerify.dll` using JSON source input on stdin. A gamecli command was not available on PATH. Reports preserve the engine policy and rule hash.
- code-report.json covers the Battle root C# files: zero errors, three OX020 review findings on existing public-boundary null validation. These checks retain explicit null failures for creation/submission contracts.
- project-code-report.json includes Assets/Scripts handwritten sources, excluding generated Config. All 4,578 errors are under existing Maths/fp third-party sources; there are no errors outside that directory. Upstream style exemptions remain as documented in IMPORT.md. This full-project result is not a clean pass.
- architecture-report.json reports three existing OXA_CONDITIONAL findings in Fixed32, Fixed64 and FixedUtil because the scanner does not evaluate all transpiler branches. No system-dependency issue was reported. Unity compilation covers active C# branches only; no claim is made for alternate target symbols.
- Development source drift check: current, 559 files, no changes.
- Independent read-only review by actor_structure_review: no blocking issue within structure scope. Suggested exception cleanup, Apply conflict atomicity and remove/re-register/destruction cases are included in the executed tests. The remaining actor-position/target-distance gap is documented in the module README.

No damage, cast execution, AI decision algorithm, formula-library integration, Player build or visual combat acceptance is included. No commit or push was performed.
