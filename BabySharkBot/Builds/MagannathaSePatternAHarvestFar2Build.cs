using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest-thru far-2" (owner spec 2026-11-19
    /// 12:30): harvest-leg move-thru with the point 0.2u further from the
    /// mineral (1.25 from center instead of 1.05).
    /// </summary>
    public class MagannathaSePatternAHarvestFar2Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternAHarvestFar2Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseHarvestMoveThru => true;
        protected override float HarvestThruOffset => 1.25f;
    }
}
