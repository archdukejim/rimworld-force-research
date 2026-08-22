using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TimedResearch
{
    public class TimedResearchMod : Mod
    {
        private static TimedResearchSettings settings;

        public static TimedResearchSettings Settings
        {
            get
            {
                if (settings == null) settings = new TimedResearchSettings();
                return settings;
            }
        }

        public TimedResearchMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<TimedResearchSettings>();
            // No Harmony patching required: the driver is wired through the JobDef's driverClass, and
            // the right-click option through the auto-collected FloatMenuOptionProvider subclass.
        }

        public override string SettingsCategory() => "TimedResearch.Settings.Category".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            TimedResearchSettings s = Settings;

            Listing_Standard ls = new Listing_Standard();
            ls.Begin(inRect);

            // ---- Timed order ----
            Header(ls, "TimedResearch.Settings.SectionTimed".Translate());
            ls.Label("TimedResearch.Settings.DurationLine".Translate(
                TimedResearchSettings.DurationLabel(s.durationTicks), s.durationTicks));
            float v = ls.Slider(s.durationTicks, 250f, 15000f);
            // Snap to tidy 250-tick steps so the slider lands on clean values.
            s.durationTicks = Mathf.RoundToInt(v / 250f) * 250;
            ls.Label("TimedResearch.Settings.DurationDesc".Translate());

            ls.GapLine();

            // ---- "Until this project is done" (grind) ----
            Header(ls, "TimedResearch.Settings.SectionGrind".Translate());
            EnumDropdown(ls, "TimedResearch.Settings.StopWhenHungry".Translate(),
                s.grindHunger, x => s.grindHunger = x);
            EnumDropdown(ls, "TimedResearch.Settings.StopWhenTired".Translate(),
                s.grindRest, x => s.grindRest = x);

            ls.GapLine();

            // ---- "Until a need or the schedule calls" (polite) ----
            Header(ls, "TimedResearch.Settings.SectionPolite".Translate());
            EnumDropdown(ls, "TimedResearch.Settings.StopWhenHungry".Translate(),
                s.politeHunger, x => s.politeHunger = x);
            EnumDropdown(ls, "TimedResearch.Settings.StopWhenTired".Translate(),
                s.politeRest, x => s.politeRest = x);
            EnumDropdown(ls, "TimedResearch.Settings.StopWhenRecLow".Translate(),
                s.politeJoy, x => s.politeJoy = x);
            bool respectSchedule = s.politeRespectSchedule;
            ls.CheckboxLabeled("TimedResearch.Settings.RespectSchedule".Translate(), ref respectSchedule);
            s.politeRespectSchedule = respectSchedule;

            ls.End();
            base.DoSettingsWindowContents(inRect);
        }

        private static void Header(Listing_Standard ls, string text)
        {
            Text.Font = GameFont.Medium;
            ls.Label(text);
            Text.Font = GameFont.Small;
        }

        // A "label ... [current value]" row whose button opens a FloatMenu of all the enum's values.
        private static void EnumDropdown<T>(Listing_Standard ls, string label, T current, Action<T> onSelected)
            where T : struct, Enum
        {
            Rect row = ls.GetRect(30f);
            Widgets.Label(row.LeftHalf(), label);
            if (Widgets.ButtonText(row.RightHalf(), ThresholdLabel(current)))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (T value in Enum.GetValues(typeof(T)))
                {
                    T captured = value;
                    options.Add(new FloatMenuOption(ThresholdLabel(captured), () => onSelected(captured)));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            ls.Gap(2f);
        }

        // Threshold enum value names double as keyed-string suffixes (Never, Hungry, VeryTired, ...).
        private static string ThresholdLabel<T>(T value) where T : struct, Enum
            => ("TimedResearch.Threshold." + value).Translate();
    }
}
