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

        public override string SettingsCategory() => "Timed Research";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            TimedResearchSettings s = Settings;

            Listing_Standard ls = new Listing_Standard();
            ls.Begin(inRect);

            ls.Label("Order duration: " + TimedResearchSettings.DurationLabel(s.durationTicks)
                     + "   (" + s.durationTicks + " ticks)");
            float v = ls.Slider(s.durationTicks, 250f, 15000f);
            // Snap to tidy 250-tick steps so the slider lands on clean values.
            s.durationTicks = Mathf.RoundToInt(v / 250f) * 250;

            ls.Gap(6f);
            ls.Label("A colonist told to \"research here\" stops after this many ticks of actual research "
                     + "work and returns to normal priorities. 2500 ticks = 1 in-game hour on 1.5/1.6.");

            ls.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
