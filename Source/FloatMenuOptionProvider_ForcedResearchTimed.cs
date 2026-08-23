using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TimedResearch
{
    // Float-menu hook for 1.5+. Non-abstract FloatMenuOptionProvider subclasses are discovered and
    // invoked automatically by RimWorld.FloatMenuMakerMap.GetOptions - no Def or registration needed.
    // (On 1.4 and earlier the equivalent would be a Harmony patch on FloatMenuMakerMap.ChoicesAtFor;
    // the provider system replaced that path in 1.5, so this file is the version-appropriate hook for
    // the 1.5/1.6 target.)
    public class FloatMenuOptionProvider_ForcedResearchTimed : FloatMenuOptionProvider
    {
        // Gating required by the base provider: offer this only to a single, undrafted colonist.
        protected override bool Drafted => false;      // not while drafted
        protected override bool Undrafted => true;     // this is the case we want
        protected override bool Multiselect => false;  // one pawn per bench order

        // Called once per clicked thing, for the single selected colonist, when this provider applies.
        public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
        {
            if (!(clickedThing is Building_ResearchBench bench))
                yield break;

            Pawn pawn = context.FirstSelectedPawn;
            if (pawn == null || pawn.Drafted)
                yield break;

            string label = "TimedResearch.FloatMenu.Label".Translate(
                TimedResearchSettings.DurationLabel(TimedResearchMod.Settings.DurationTicks));

            // Capability: the pawn must be able to do research work at all.
            if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research))
            {
                yield return new FloatMenuOption(
                    label + ": " + "TimedResearch.FloatMenu.CannotResearch".Translate(pawn.LabelShort), null);
                yield break;
            }

            // There must be an active research project for the order to advance.
            ResearchProjectDef project = Find.ResearchManager.GetProject();
            if (project == null)
            {
                yield return new FloatMenuOption(
                    label + ": " + "TimedResearch.FloatMenu.NoProject".Translate(), null);
                yield break;
            }

            // The bench must actually be able to research the current project (required facilities and
            // power) - the same gate vanilla's WorkGiver_Researcher applies.
            if (!project.CanBeResearchedAt(bench, false))
            {
                yield return new FloatMenuOption(
                    label + ": " + "TimedResearch.FloatMenu.BenchCannotResearch".Translate(), null);
                yield break;
            }

            // Reachable and reservable, mirroring the vanilla work check.
            if (!pawn.CanReserveAndReach(bench, PathEndMode.InteractionCell, Danger.Some))
            {
                yield return new FloatMenuOption(
                    label + ": " + "TimedResearch.FloatMenu.Unreachable".Translate(), null);
                yield break;
            }

            Action action = delegate
            {
                Job job = JobMaker.MakeJob(TimedResearchJobDefOf.ForcedResearchTimed, bench);
                // Forced player order: survives casual distractions but still cancels on draft, mental
                // break, or an urgent need - exactly the interruption behavior in the spec.
                job.playerForced = true;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            };
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, action), pawn, bench);
        }
    }
}
