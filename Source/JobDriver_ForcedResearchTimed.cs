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
    // this driver runs continuously and counts every tick of research it performs. Once the accumulated
    // count reaches the configured duration it ends the job (Succeeded) and the pawn resumes normal
    // priorities.
    public class JobDriver_ForcedResearchTimed : JobDriver
    {
        // Ticks of actual research work performed so far under this order.
        private int ticksResearched;

        private Building_ResearchBench ResearchBench => (Building_ResearchBench)job.GetTarget(TargetIndex.A).Thing;

        private int DurationTicks => TimedResearchMod.Settings.DurationTicks;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Identical to vanilla research: reserve the bench for this pawn.
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Persist the counter so a plain save/reload mid-hour does not reset progress. This does
            // NOT resume across interruptions: an interrupt ends the job outright (vanilla behavior),
            // so there is nothing to resume - this only covers save/load while the job is still active.
            Scribe_Values.Look(ref ticksResearched, "ticksResearched", 0);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnBurningImmobile(TargetIndex.A);
            // End if there is no current project (e.g. the project just completed). This is what makes
            // "if the project finishes before the timer, the job just ends" true - and it guarantees we
            // never roll the order over onto a different project.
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
                // bench (one increment per tickAction), NOT the research amount, so the order lasts a
                // fixed wall of in-game time regardless of the pawn's research speed. Default 2500
                // ticks == 1 in-game hour.
                ticksResearched++;
                if (ticksResearched >= DurationTicks)
                {
                    EndJobWith(JobCondition.Succeeded);
                }
            };
            research.WithEffect(EffecterDefOf.Research, TargetIndex.A);
            // Progress bar tracks the timer (fraction of the ordered duration done) rather than the
            // open-ended project percentage, since the timer is the bounded quantity here.
            research.WithProgressBar(TargetIndex.A,
                () => Mathf.Clamp01((float)ticksResearched / Mathf.Max(1, DurationTicks)));
            research.FailOn(() => Find.ResearchManager.GetProject() == null);
            // Never self-complete on a delay: the tickAction ends the job when the counter fills.
            research.defaultCompleteMode = ToilCompleteMode.Never;
            research.activeSkill = () => SkillDefOf.Intellectual;
            yield return research;
        }
    }
}
