using UnityEngine;
using Verse;

namespace TimedResearch
{
    // Player-tunable stop threshold for a hunger-based rule. "Never" disables the rule; the other
    // values map to the vanilla HungerCategory the order stops at (or worse).
    public enum HungerStop { Never, Hungry, UrgentlyHungry, Starving }

    // Player-tunable stop threshold for a rest-based rule. "Never" disables it; the others map to the
    // vanilla RestCategory the order stops at (or worse).
    public enum RestStop { Never, Tired, VeryTired, Exhausted }

    // Player-tunable stop threshold for a recreation-based rule. "Never" disables it; the others map to
    // the vanilla JoyCategory the order stops at (or below).
    public enum JoyStop { Never, Empty, VeryLow, Low }

    public class TimedResearchSettings : ModSettings
    {
        // Duration of one forced-research order, measured in ticks of ACTUAL research work performed.
        // Default 2500 == one in-game hour: RimWorld runs 60000 ticks/day, and 60000 / 24 == 2500
        // ticks/hour (GenDate.TicksPerHour) on both 1.5 and 1.6.
        public int durationTicks = 2500;

        // "Until this project is done" (grind) thresholds: only genuinely forced needs end it early.
        public HungerStop grindHunger = HungerStop.UrgentlyHungry;
        public RestStop grindRest = RestStop.VeryTired;

        // "Until a need or the schedule calls" (polite) thresholds: yields at the first sign the pawn
        // would rather do something else, and (optionally) whenever the timetable turns to recreation /
        // sleep / meditate.
        public HungerStop politeHunger = HungerStop.Hungry;
        public RestStop politeRest = RestStop.Tired;
        public JoyStop politeJoy = JoyStop.Low;
        public bool politeRespectSchedule = true;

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
            Scribe_Values.Look(ref grindHunger, "grindHunger", HungerStop.UrgentlyHungry);
            Scribe_Values.Look(ref grindRest, "grindRest", RestStop.VeryTired);
            Scribe_Values.Look(ref politeHunger, "politeHunger", HungerStop.Hungry);
            Scribe_Values.Look(ref politeRest, "politeRest", RestStop.Tired);
            Scribe_Values.Look(ref politeJoy, "politeJoy", JoyStop.Low);
            Scribe_Values.Look(ref politeRespectSchedule, "politeRespectSchedule", true);
            if (durationTicks < 1) durationTicks = 2500;
        }
    }
}
