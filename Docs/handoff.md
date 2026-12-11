# Polar's Hold Crouch handoff

Version: 1.2.3 (GitHub main has 1.2.3, commit c25ba9b; PluginHub still ships 1.2.1, commit 0f4fe70, until the PR merges)
Type: Pulsar plugin
Repo: https://github.com/Po11arr/PolarsHoldCrouch
Plugin Id: 4672C1EB-783C-49D5-942F-C20F386A8665 (never change)
Accent colour: #4ddc7a

## Owning agent scope
One Claude Code agent owns all work on this plugin: bugs from player logs, builds for both launchers, local installs, docs, PluginHub listing and releases.
- Rules: `C:\Local AI\Claude Workflow\CLAUDE.md` (shared), this file (plugin state). One fact in one file.
- Skills: se-dev-plugin, se-dev-game-code (verify every game API against `C:\SEDecompiled\<build in CURRENT.txt>\`).
- Ask Polar before: commit, push, PluginHub PR, deleting files, adding a dependency, any new feature.
- Bug intake: Polar pastes a SpaceEngineers.log or Pulsar log. Find the `[PolarsHoldCrouch]` lines, find the root cause in source (game decompile or SpaceGT/Pulsar), record cause and fix under Design decisions, add a regression case to the test list.
- Every delivery bumps the version. Never reuse one (1.2.2 is burned).
- Before stopping: update this file (version, decisions, open questions, test list, Pending verify).

## Repo setup on this PC
Done 2026-12-11 (git init, origin fetched, reset to origin/main, status matched). Listed in repos.md.

## Goal
Hold the Crouch key to crouch, release to stand. Hybrid mode (default): a tap under 0.25 s toggles, a longer press holds. Toggle mode = vanilla.

## Features
- Modes Hold, Toggle, Hybrid; Settings button in Pulsar; saved in Storage/PolarsHoldCrouch.cfg.
- No Harmony patches. Client-side only. Legacy (net48) and Interim (net10.0).

## Design decisions
- 2026-12-11, bug: from PluginHub, 1.2.1 Init failed and the plugin fell back to vanilla crouch. Log: TypeInitializationException in Config..cctor, FileLoadException 0x80131047 from XmlSerializer..ctor -> TempAssembly.LoadGeneratedAssembly -> Assembly.LoadWithPartialName.
  Cause: Pulsar names a hub build `<CleanFileName(FriendlyName)>-<hash>_<random>` (Shared/Data/GitHubPlugin.cs InitPaths and line 110), so the assembly is "Polar's Hold Crouch-...". On .NET Framework, XmlSerializer(Type) builds the name "<assembly>.XmlSerializers" to look for a pre-generated serializer, and the apostrophe makes that an invalid assembly name. Local builds are named PolarsHoldCrouch, which is why local testing never showed it.
  Fix (1.2.3): Config uses XmlDocument / XmlWriter (System.Xml, already in Pulsar's reference closure through the game DLLs). No XmlSerializer anywhere. Same file format, so existing configs load. Config.Load now catches every exception and falls back to defaults, so settings can never disable the plugin again.
  Chose System.Xml over System.Xml.Linq: Pulsar Legacy only references the game DLLs, a fixed list and their dependency closure (Legacy/References.cs), and System.Xml.Linq being in that closure is not confirmed.
- 1.2.2 was reported but never released; its changes (Runtimes tag, Legacy/Interim lines) are folded into 1.2.3. 1.2.2 is skipped.
- Interim installs: Interim uses the Legacy data folder unless %AppData%\Pulsar\Interim exists, and refuses net48 local DLLs. Do not create an Interim folder (splits profiles). Prefer the hub version once 1.2.3 merges.

## Patch targets and API calls
| Target | Status | Source |
|---|---|---|
| MyGuiScreenGamePlay crouch input (NEW_PRESSED -> Crouch) | verified | game 1.210.014, earlier session |
| MyCharacter.Crouch(), WantsCrouch (private) | verified | game 1.210.014, earlier session |
| MyControllerHelper.IsControl(ctx, CROUCH, PRESSED) | verified | earlier session |
| MyFileSystem.IsInitialized / UserDataPath | verified | earlier session |
| Pulsar hub assembly naming | verified | SpaceGT/Pulsar 54198e8, Shared/Data/GitHubPlugin.cs |

Game build may have changed since 1.210.014: check CURRENT.txt against the decompile before shipping.

## Open questions
- Same bug (seen in SpaceEngineers.log 2026-12-11, hub builds with FriendlyName "Polar's ..."): PolarsThrustPreview ConfigStorage.Load and PolarsADSLean ConfigStorage.Load. No source on this PC. Fix both with XmlDocument, or the XmlSerializer(Type, XmlRootAttribute) overload.
- PolarsVegetationLOD (ConfigStorage.cs:26,39) uses XmlSerializer(Type) and will hit it on release as "Polar's ...". Fix before release.
- PolarsADSImprovements uses the (Type, XmlRootAttribute) overload and loaded fine on the apostrophe-free local name only: confirm on a hub build. Its log line "There is an error in XML" is a bad cfg, not this bug. PolarsModProfiles has no XmlSerializer.
- Candidate for technical-learnings: "Never use XmlSerializer(Type) in a Pulsar plugin whose FriendlyName has an apostrophe." Move it across once 1.2.3 is confirmed from a hub build.
- Reproducing hub naming locally works: build net48 with `-p:AssemblyName="Polar's Hold Crouch-test"`, copy plugin.dll + plugin.xml into `%AppData%\Pulsar\Legacy\Local\Polar's Hold Crouch-test`. The Local entry with the same Id replaced the cached hub copy.

## Test list
- Build net48 and net10.0: zero errors, zero new warnings.
- net48 build with AssemblyName "Polar's Hold Crouch-test" installed locally: no Init failure in SpaceEngineers.log, hold/tap/Toggle work.
- Existing Storage/PolarsHoldCrouch.cfg (Mode=Hold, written by 1.2.1) loads as Hold.
- Settings button changes mode and the file updates.
- Interim: same, from the hub build after merge.

## Pending verify
Claude Code, 2026-12-11. Verify done: net48 and net10.0 Release build, 0 warnings 0 errors. Game APIs checked against decompile 1.211.019 (CURRENT.txt matches Pulsar GameVersion 1.211.19): MyCharacter.WantsCrouch (private bool, Crouch flag), Crouch() (no-op when dead, no CanCrouch, jetpack, falling, no headroom), IsFalling/IsOnLadder/IsDead, MyControllerHelper.IsControl(ctx, id, type), MyGuiScreenGamePlay crouch read. All match; no UNVERIFIED tags.
Reproduced: real hub 1.2.1 logs show the FileLoadException. Confirmed: net48 test build "Polar's Hold Crouch-test" (1.2.3) loaded in game, no Init failure, "Reading crouch intent from MyCharacter.WantsCrouch", "Loaded, crouch mode: Hybrid" (Mode=Hybrid cfg from 1.2.1 loaded).
Not yet tested in a world: hold, tap, Hold/Toggle switching, Settings button writing the file. Test build is still installed at `%AppData%\Pulsar\Legacy\Local\Polar's Hold Crouch-test`: remove it when done (ask Polar).
Files changed (uncommitted): ClientPlugin/Config.cs, ClientPlugin/Plugin.cs, Version.Build.props (1.2.3), PolarsHoldCrouch.xml (Runtimes, description; Commit still 0f4fe70), README.md.
Ship (only when Polar asks): commit, push, set `<Commit>`, PluginHub branch update-polars-hold-crouch-1.2.3, test.py Plugins/ passes, PR from the desktop app's browser.

Final sweep 2026-12-11 (source and logs; no world test): compile both targets clean; no Harmony patches; Update per frame is justified (input polling) and allocation-free; every entry point wrapped, Update failure disables the feature; config load/save cannot throw out; Dispose has nothing to release. No code issues found. Open: in-world test, Interim in-game test, `<Commit>` after push, README/XML claim "tested on a dedicated server" is unverifiable from this PC.

Polar's in-game test 2026-12-11: hold, tap and Toggle reported working on Legacy and Interim. Logs 22:19 and 22:31 show clean Init, no errors. Settings-button file write not seen in logs (cfg unchanged since Nov 9).

Pushed 2026-12-11: c25ba9b, manifest Commit set to it. Test install removed. Next: PluginHub PR update-polars-hold-crouch-1.2.3 (only when Polar asks).
