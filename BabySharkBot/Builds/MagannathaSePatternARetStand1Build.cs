using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A ret-stand lead-1" (owner experiment
    /// 2026-11-19 11:11): return move-thru point at the closest legal
    /// stand (hatchery footprint + worker radius = 3.125 from center),
    /// SMART lead onset-1. Owner hypothesis: an illegal (too-close) point
    /// slows the worker, so test the legal extreme.
    /// </summary>
    public class MagannathaSePatternARetStand1Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetStand1Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override float ReturnThruStandOffset => ClosestStandOffset;
    }
}
