using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A ret-half lead-1" (owner experiment
    /// 2026-11-19 11:11): return move-thru point halfway between
    /// 0.05-off-the-footprint (2.80) and the closest legal stand (3.125) =
    /// 2.9625 from center, SMART lead onset-1.
    /// </summary>
    public class MagannathaSePatternARetHalf1Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetHalf1Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override float ReturnThruStandOffset => HalfStandOffset;
    }
}
