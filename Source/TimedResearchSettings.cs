using UnityEngine;
using Verse;

namespace TimedResearch
{
    public class TimedResearchSettings : ModSettings
    {
        // Duration of one forced-research order, measured in ticks of ACTUAL research work performed.
        // Default 2500 == one in-game hour: RimWorld runs 60000 ticks/day, and 60000 / 24 == 2500
        // ticks/hour (GenDate.TicksPerHour) on both 1.5 and 1.6.
        public int durationTicks = 2500;

        // Clamped accessor used by the driver so a hand-edited config can never yield a <= 0 duration
        // (which would end the order on its first tick).
        public int DurationTicks => Mathf.Max(1, durationTicks);

        // Human-readable duration for the float-menu label and settings screen.
        public static string DurationLabel(int ticks)
        {
            float hours = ticks / 2500f;
            if (Mathf.Approximately(hours, Mathf.Round(hours)))
            {
                int h = Mathf.RoundToInt(hours);
                return h == 1
                    ? "TimedResearch.Duration.OneHour".Translate().Resolve()
                    : "TimedResearch.Duration.Hours".Translate(h).Resolve();
            }
            return "TimedResearch.Duration.Hours".Translate(hours.ToString("0.#")).Resolve();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref durationTicks, "durationTicks", 2500);
            if (durationTicks < 1) durationTicks = 2500;
        }
    }
}
