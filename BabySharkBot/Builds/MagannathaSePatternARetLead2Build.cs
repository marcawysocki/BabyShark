using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A lead-2" (owner experiment 2026-11-19
    /// 10:43): identical to MagannathaSePatternABuild except the SMART
    /// return fires TWO frames short of the return point (onset-2) instead
    /// of one (onset-1). Everything else — books, points, frames — matches
    /// the standard Pattern A so the lead is the only variable.
    /// </summary>
    public class MagannathaSePatternARetLead2Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetLead2Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override int ReturnSmartLeadFrames => 2;
    }
}
