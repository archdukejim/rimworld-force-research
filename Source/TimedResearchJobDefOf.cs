using RimWorld;
using Verse;

namespace TimedResearch
{
    // Typed handle to the JobDef declared in Defs/JobDefs/Jobs_TimedResearch.xml.
    [DefOf]
    public static class TimedResearchJobDefOf
    {
        // Populated by the game at startup via the [DefOf] attribute.
        public static JobDef ForcedResearchTimed;
        public static JobDef ForcedResearchUntilProjectDone;
        public static JobDef ForcedResearchUntilNeed;
    }
}
