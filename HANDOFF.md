# Timed Research — Session Handoff

_Last updated: 2026-08-23. Tracked in the repo as a living doc — update it as the milestone progresses,
or delete it once the release ships._

## 1. What this project is

**Timed Research** — a small, **Harmony-free** RimWorld mod (1.5 + 1.6). It adds a right-click order
that makes a colonist research with a **definite stop condition** instead of the open-ended vanilla
research job.

- **Already published on Steam Workshop:** ID `3784626221`, `About/PublishedFileId.txt`.
- **`packageId` is locked:** `archdukejim.TimedResearch`. Subscribers exist → do **not** rename it
  (a full "Force Research" rename is off the table; issue #3 is resolved as "keep the name").
- **Repo name mismatch is accepted as cosmetic:** GitHub repo is `archdukejim/rimworld-force-research`,
  everything internal is "Timed Research". Leave it.
- No Harmony: behavior comes from a JobDef + JobDriver and an auto-collected `FloatMenuOptionProvider`.

## 2. Git state (READ THIS FIRST)

Three **stacked** branches, **nothing pushed**, `main` untouched at the published baseline:

```
main (74d7fca, = origin/main)
 └─ release-prep-localization-docs (f15fbea)   ← localization (#6), README (#4), steam-description (#5)
     └─ feature-research-stop-modes (40329f7)   ← the 3 configurable stop modes  ← HEAD
```

Each branch is **one clean squashed commit**. The feature branch contains everything on the
release-prep branch plus the feature. To ship, both need to reach `main` (see §6).

## 3. What was done this session

1. **Localization (#6):** all user-facing strings moved to `Languages/English/Keyed/TimedResearch.xml`
   and called via `.Translate()`. JobDef `reportString`s live in
   `Languages/English/DefInjected/JobDef/Jobs_TimedResearch.xml` (Def fields localize via DefInjected,
   not Keyed).
2. **README (#4)** and **`About/steam-description.txt` (#5)** written; `About/About.xml` `<description>`
   kept in sync.
3. **Feature — configurable stop modes** (the big one): the right-click order is now a
   **"Research here (forced)…"** submenu with three modes, all served by the one `JobDriver`
   (mode chosen from `job.def`):
   - **For \<duration\>** — the original timed order.
   - **Until this project is done** — grind until the project finishes; only quits early when
     *forced* off (defaults: urgently hungry / very tired; mental break & draft always interrupt).
   - **Until a need or the schedule calls** — polite: stops at the *first* sign (hungry / tired /
     recreation low / timetable turns to recreation/sleep/meditate), then resumes normal routine.
   - **All thresholds are exposed in Mod Settings** with sensible defaults that reproduce the
     original behavior. Each need rule has a **Never** option; the polite order has a "respect the
     schedule" toggle.

## 4. Key files

| File | Role |
|------|------|
| `Source/FloatMenuOptionProvider_ForcedResearchTimed.cs` | The right-click submenu; `ModeOption()` issues each order. |
| `Source/JobDriver_ForcedResearchTimed.cs` | One driver, three modes. `Mode` reads `job.def`; `ShouldEnd()` + `NeedStops()`/`HungerReached()`/`RestReached()`/`JoyReached()` do the stop logic; `ProgressFraction()` the bar. |
| `Source/TimedResearchSettings.cs` | Settings fields + the `HungerStop`/`RestStop`/`JoyStop` enums (each has `Never`) + `ExposeData`. |
| `Source/TimedResearchMod.cs` | `DoSettingsWindowContents` — sections, duration slider, generic `EnumDropdown<T>` (opens a FloatMenu), `ThresholdLabel`. |
| `Source/TimedResearchJobDefOf.cs` | `[DefOf]` handles: `ForcedResearchTimed`, `ForcedResearchUntilProjectDone`, `ForcedResearchUntilNeed`. |
| `Defs/JobDefs/Jobs_TimedResearch.xml` | The 3 JobDefs (shared `driverClass`, distinct `reportString`). |
| `Languages/English/Keyed/TimedResearch.xml` | All UI strings incl. `TimedResearch.Threshold.*` (enum value → key by name). |

**Save-compat note:** the original `ForcedResearchTimed` defName is unchanged, so existing saves with
an active timed order still resolve. The two new defNames are new-only.

## 5. Build & validate

```bash
dotnet build Source/TimedResearch.csproj
```

- Outputs `Assemblies/TimedResearch.dll` (committed). Currently **builds clean, 0 warnings**.
- Language is **C# 7.3 / net472** — no C# 8+ syntax. `.Translate()` returns `TaggedString`; use
  `.Resolve()` when a `string` is required in a ternary (bit us once).
- XML well-formedness check (all files pass):
  ```bash
  powershell -NoProfile -Command "[xml](Get-Content -Raw 'PATH.xml') | Out-Null"
  ```
- The RimWorld managed DLLs are referenced from the default Steam path via `RimWorldPath` in the csproj.

## 6. Remaining work → the milestone release

All 6 GitHub issues are still **open**. Status:

| # | Issue | State |
|---|-------|-------|
| 6 | Localize strings | **Done** on the feature branch — close on merge. |
| 4 | Add README | **Done** — close on merge. |
| 5 | Steam assets | `steam-description.txt` + `PublishedFileId.txt` **done**. **`About/Preview.png` still missing** — the only remaining asset. |
| 3 | Name mismatch | **Resolved** (keep "Timed Research") — close as accepted. |
| 1 | Playtest in-game (1.6) | **Needs the game.** Also now covers the 3 new modes + the settings dropdowns. |
| 2 | Verify 1.5 build/compat | **Needs a 1.5 install.** |

**Also newly needed (no issue yet):** the new modes/settings are a **feature beyond the original
6 issues** — consider filing an issue to track them for the milestone record, and note them in a
changelog for the release.

### Suggested next steps
1. **Land the branches to `main`** — the `feature-complete` skill does merge + prune + close issues +
   rebase siblings. Or merge `release-prep…` then `feature-…` manually.
2. **Playtest (#1)** — see §7 for the game tools.
3. **Make `About/Preview.png` (#5)** — see §7 (`make_workshop_image` / workshop preview tools).
4. **Ship** with the `ship-it` skill once tested (see §7).

## 7. New tools & skills available (use these)

**Skills (invoke via the Skill tool / `/name`):**
- **`ship-it`** — the canonical release→(test)→publish flow. **release** commits every artifact + tags
  + merges to main + deploys locally (repo only, no external destinations); **publish** then updates
  imgur / the live wiki / the Steam Workshop page. Use this to cut the milestone once tested. Don't
  hand-roll the release.
- **`feature-complete`** — land this feature branch into its base: merge, prune, close its issues,
  rebase siblings. Good first move for §6 step 1.
- **`work-bugs`** / **`work-next-milestone`** — start a patch or next feature milestone (branch
  triage + issue grooming + cut release branch).
- **`steam-comment-triage`** — turn Steam Workshop comments into GitHub issues + author replies.

**`rimworld-claude-dev-tools` MCP (deferred — load via ToolSearch first):**
- **RimWorld C# API search** — `search_game_api`, `query_api_graph`. _Used heavily this session to
  verify `Need_Food.CurCategory`/`HungerCategory`, `Need_Rest`/`RestCategory`, `Need_Joy`/`JoyCategory`,
  `Pawn_TimetableTracker.CurrentAssignment`/`TimeAssignmentDefOf`, `ResearchProjectDef.ProgressPercent`._
  Prefer these over guessing API shapes.
- **Def/modding lookups** — `search_defs`, `query_modding_docs`, `validate_mod_defs`.
- **Build/deploy/run** — `deploy_rimworld_mods`, `launch_rimworld`, `launch_quicktest`,
  `run_rimworld_tests`, `read_rimworld_log`; screen-capture tools for verifying the UI/gizmo.
- **Steam Workshop / images** — `make_workshop_image`, `render_workshop_preview`,
  `compose_workshop_bbcode`, `imgur_upload`, `capture_workshop_image` (for #5 Preview.png + publish).
- **GitHub** — `create_issue`, `search_issues`, `add_issue_comment`, project-board tools.

**Gotcha — the Bash tool is POSIX sh, not PowerShell.** A here-string commit (`git commit -m @'…'@`)
gets mangled (a literal `@` ends up in the message). **Commit with a message file instead:**
`git commit -F <path>` (write the message with the Write tool first). CRLF warnings on commit are
normal on Windows and harmless.

## 8. Open design questions for the user (surfaced, not yet decided)

- Whether the **polite** order should also yield to ordinary *work* (it currently holds against work,
  yielding only to needs/schedule/emergencies/draft/mental-break). User's intent read as
  needs+schedule; confirm if they want the softer hold.
- Default dropdown values are a judgment call — now trivially changeable in-menu, so validate by
  *feel* during playtest rather than in code.
