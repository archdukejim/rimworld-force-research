using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TimedResearch
{
    // Modeled directly on RimWorld.JobDriver_Research. Same bench reservation, same walk-to-bench toil,
    // and the same per-tick research work (Find.ResearchManager.ResearchPerformed). The one difference:
    // vanilla research runs a 4000-tick slice and is then re-issued by WorkGiver_Researcher, whereas
    // this driver runs continuously until its stop condition is met, then ends the job (Succeeded) and
    // the pawn resumes normal priorities.
    //
    // One driver serves three forced-research orders; the stop condition is chosen from job.def:
    //   - ForcedResearchTimed             -> stop after a fixed amount of research work (settings).
    //   - ForcedResearchUntilProjectDone  -> grind until the project completes; only genuinely forced
    //                                        needs (urgent hunger / very tired) end it early. Draft and
    //                                        mental breaks interrupt the job on their own.
    //   - ForcedResearchUntilNeed         -> yield politely: stop the moment the pawn would normally do
    //                                        something else (hungry, tired, recreation low, or the
    //                                        timetable turns to recreation / sleep / meditate).
    // The shared FailOn(current project == null) ends every mode cleanly when the project finishes and
    // guarantees the order never rolls over onto a different project.
    public class JobDriver_ForcedResearchTimed : JobDriver
    {
        private enum StopMode { Timed, ProjectDone, Polite }

        // Ticks of actual research work performed so far under this order (only the Timed mode acts on it,
        // but it is counted and scribed in every mode so a save/reload mid-order is consistent).
        private int ticksResearched;

        private Building_ResearchBench ResearchBench => (Building_ResearchBench)job.GetTarget(TargetIndex.A).Thing;

        private int DurationTicks => TimedResearchMod.Settings.DurationTicks;

        private StopMode Mode
        {
            get
            {
                if (job.def == TimedResearchJobDefOf.ForcedResearchUntilNeed) return StopMode.Polite;
                if (job.def == TimedResearchJobDefOf.ForcedResearchUntilProjectDone) return StopMode.ProjectDone;
                return StopMode.Timed;
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Identical to vanilla research: reserve the bench for this pawn.
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Persist the counter so a plain save/reload mid-order does not reset progress. This does
            // NOT resume across interruptions: an interrupt ends the job outright (vanilla behavior),
            // so there is nothing to resume - this only covers save/load while the job is still active.
            Scribe_Values.Look(ref ticksResearched, "ticksResearched", 0);
        }

        // True once this order's stop condition is met. The shared FailOn already handles "project
        // finished / deselected", and draft / mental break interrupt any job on their own; this covers
        // the mode-specific timer and need/schedule stops. All thresholds are player-configurable in
        // the mod settings; the defaults reproduce the original hardcoded behavior.
        private bool ShouldEnd()
        {
            TimedResearchSettings s = TimedResearchMod.Settings;
            switch (Mode)
            {
                case StopMode.Timed:
                    return ticksResearched >= DurationTicks;

                case StopMode.Polite:
                    // Stop the moment the pawn would normally rather do something else.
                    if (NeedStops(s.politeHunger, s.politeRest, s.politeJoy)) return true;
                    // The schedule has turned to recreation / sleep / meditate (anything but Work/Anything).
                    if (s.politeRespectSchedule)
                    {
                        TimeAssignmentDef ta = pawn.timetable?.CurrentAssignment;
                        if (ta != null && ta != TimeAssignmentDefOf.Anything && ta != TimeAssignmentDefOf.Work)
                            return true;
                    }
                    return false;

                default: // ProjectDone: grind on; only genuinely forced needs end it early.
                    return NeedStops(s.grindHunger, s.grindRest, JoyStop.Never);
                    // project completion is handled by the shared FailOn
            }
        }

        // Evaluates the configured hunger / rest / recreation stop thresholds against this pawn's needs.
        private bool NeedStops(HungerStop hunger, RestStop rest, JoyStop joy)
        {
            Pawn_NeedsTracker needs = pawn.needs;
            if (needs == null) return false;
            if (HungerReached(hunger, needs.food)) return true;
            if (RestReached(rest, needs.rest)) return true;
            if (JoyReached(joy, needs.joy)) return true;
            return false;
        }

        private static bool HungerReached(HungerStop setting, Need_Food food)
        {
            if (setting == HungerStop.Never || food == null) return false;
            switch (setting)
            {
                case HungerStop.Hungry: return food.CurCategory >= HungerCategory.Hungry;
                case HungerStop.UrgentlyHungry: return food.CurCategory >= HungerCategory.UrgentlyHungry;
                default: return food.CurCategory >= HungerCategory.Starving;
            }
        }

        private static bool RestReached(RestStop setting, Need_Rest rest)
        {
            if (setting == RestStop.Never || rest == null) return false;
            switch (setting)
            {
                case RestStop.Tired: return rest.CurCategory >= RestCategory.Tired;
                case RestStop.VeryTired: return rest.CurCategory >= RestCategory.VeryTired;
                default: return rest.CurCategory >= RestCategory.Exhausted;
            }
        }

        private static bool JoyReached(JoyStop setting, Need_Joy joy)
        {
            if (setting == JoyStop.Never || joy == null) return false;
            switch (setting)
            {
                case JoyStop.Empty: return joy.CurCategory <= JoyCategory.Empty;
                case JoyStop.VeryLow: return joy.CurCategory <= JoyCategory.VeryLow;
                default: return joy.CurCategory <= JoyCategory.Low;
            }
        }

        // Fraction shown on the toil progress bar. The timed order shows its timer; the open-ended orders
        // show how far the current research project has come (the thing they are advancing).
        private float ProgressFraction()
        {
            if (Mode == StopMode.Timed)
                return Mathf.Clamp01((float)ticksResearched / Mathf.Max(1, DurationTicks));

            ResearchProjectDef proj = Find.ResearchManager.GetProject();
            return proj != null ? Mathf.Clamp01(proj.ProgressPercent) : 0f;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnBurningImmobile(TargetIndex.A);
            // End if there is no current project (e.g. the project just completed). This is what makes
            // "if the project finishes before the order's stop condition, the job just ends" true for
            // every mode - and it guarantees we never roll the order over onto a different project.
            this.FailOn(() => Find.ResearchManager.GetProject() == null);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil research = ToilMaker.MakeToil("MakeNewToils");
            research.tickAction = delegate
            {
                Pawn actor = research.actor;

                // ---- research-tick accounting (mirrors JobDriver_Research.tickAction) ----
                // ResearchSpeed is the pawn's per-tick research output; ResearchSpeedFactor is the
                // bench's multiplier. Their product is fed to the manager exactly as vanilla does, so
                // the current project advances at the normal rate - this order changes WHEN a pawn
                // researches, never HOW FAST.
                float amount = actor.GetStatValue(StatDefOf.ResearchSpeed);
                amount *= ResearchBench.GetStatValue(StatDefOf.ResearchSpeedFactor);
                Find.ResearchManager.ResearchPerformed(amount, actor);

                actor.skills.Learn(SkillDefOf.Intellectual, 0.1f);

                // Count this tick toward the fixed duration. We count ticks spent researching at the
                // bench (one increment per tickAction), NOT the research amount, so the timed order
                // lasts a fixed wall of in-game time regardless of the pawn's research speed. Default
                // 2500 ticks == 1 in-game hour.
                ticksResearched++;
                if (ShouldEnd())
                {
                    EndJobWith(JobCondition.Succeeded);
                }
            };
            research.WithEffect(EffecterDefOf.Research, TargetIndex.A);
            // Progress bar tracks the active stop condition (timer for the timed order, project
            // completion for the open-ended orders).
            research.WithProgressBar(TargetIndex.A, () => ProgressFraction());
            research.FailOn(() => Find.ResearchManager.GetProject() == null);
            // Never self-complete on a delay: the tickAction ends the job when the stop condition is met.
            research.defaultCompleteMode = ToilCompleteMode.Never;
            research.activeSkill = () => SkillDefOf.Intellectual;
            yield return research;
        }
    }
}
