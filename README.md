# Timed Research

A small, Harmony-free RimWorld mod that lets you order a colonist to research for a **fixed
stretch of time** instead of the open-ended vanilla research job.

- **Steam Workshop:** https://steamcommunity.com/sharedfiles/filedetails/?id=3784626221
- **Supported versions:** RimWorld 1.5 and 1.6
- **Package ID:** `archdukejim.TimedResearch`

## What it does

Vanilla research is an open-ended job: a colonist keeps researching until the project finishes or
something interrupts them. This mod adds a right-click order that runs research for a **fixed amount
of actual research work** and then stops, returning the pawn to its normal work priorities.

It does **not** change research speed — the current project advances at exactly the normal rate. The
only thing the order controls is *how long* the pawn stays at the bench.

## How to use it

1. Select a colonist.
2. Right-click a research bench.
3. Choose **"Research here (forced)…"** and pick a stop condition:
   - **For 1 hour** — the fixed-time order (duration reflects your setting).
   - **Until this project is done** — *grind* on the current project until it finishes. The pawn only
     quits early when genuinely forced off: urgent hunger, must-sleep tiredness, a mental break, or you
     draft them.
   - **Until a need or the schedule calls** — research *politely*. The pawn stops the moment it would
     normally do something else — it gets hungry or tired, its recreation runs low, or its timetable
     turns to recreation / sleep / meditate — then goes back to its normal routine.

The pawn walks to the bench and advances the current research project until the chosen stop
condition is met, then returns to normal priorities. The progress bar shows time elapsed (timed
mode) or the current project's completion (the two open-ended modes).

If the order is greyed out, the label says why — no research project selected, the pawn can't do
research, the bench can't research the current project, or the bench is unreachable/unreservable.

## Settings

**Mod Settings → Timed Research.** Every stop threshold is configurable; the defaults reproduce the
behavior described above.

- **"For a set time" — order duration.** In ticks of *actual research work performed*. Default
  **2500 ticks = 1 in-game hour** (RimWorld runs 60000 ticks/day ÷ 24 = 2500 ticks/hour on 1.5/1.6).
  Slider range 250–15000 ticks (0.1–6 hours), snapped to 250-tick steps.
- **"Until this project is done" thresholds.** How hungry / tired the pawn must get before this
  otherwise-relentless order gives up (default *Urgently hungry* / *Very tired*). Each can be set to
  *Never* to grind through it entirely.
- **"Until a need or the schedule calls" thresholds.** The hunger, tiredness, and recreation levels at
  which the polite order yields (default *Hungry* / *Tired* / recreation *Low*), plus a toggle for
  whether it also stops when the timetable turns to recreation / sleep / meditate (default on). Any
  need rule can be set to *Never*.

## Behavior notes

- **Normal rate.** The order advances the current project at the standard rate; it never speeds up or
  slows down research.
- **Interruptions cancel — no resume.** Draft, a mental break, or an urgent need ends the order
  exactly like interrupting any other job. There is no resume; the order simply ends.
- **Project finishing ends the job cleanly.** If the current project completes before the timer runs
  out, the job just ends. It never rolls over to a different project.
- **Save/load keeps progress.** The accumulated timer (`ticksResearched`) is saved, so a plain
  save/reload mid-order does not reset progress.

## Compatibility & saves

- **No Harmony.** Behavior is wired through a custom `JobDef` + `JobDriver` and an auto-collected
  `FloatMenuOptionProvider` subclass — the mod patches nothing and ships no Harmony dependency.
- **Custom JobDef.** The mod adds the `ForcedResearchTimed` JobDef. If a colonist is mid-order when
  you save, that save references the job — keep the mod loaded until no colonist is running a
  timed-research order, or the save will drop the active job on load. Safe to add to an existing
  save; removing it only affects colonists currently running the order.

## Localization

User-facing strings live in `Languages/English/Keyed/TimedResearch.xml` (UI strings, via
`.Translate()`) and `Languages/English/DefInjected/JobDef/Jobs_TimedResearch.xml` (the job's report
string). To add a language, copy those files under `Languages/<YourLanguage>/` and translate the
values.

## Building

Requires the .NET SDK and a RimWorld install. The project references the game's managed DLLs from the
default Steam path (`Source/TimedResearch.csproj` → `RimWorldPath`); adjust that property if your
install lives elsewhere.

```bash
dotnet build Source/TimedResearch.csproj
```

The build outputs `Assemblies/TimedResearch.dll`.

## License

MIT — see [LICENSE](LICENSE).
