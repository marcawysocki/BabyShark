using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest-thru far-1" (owner spec 2026-11-19
    /// 12:30): harvest-leg move-thru with the point 0.1u further from the
    /// mineral (1.15 from center instead of 1.05). Owner hypothesis:
    /// workers can harvest ~0.1-0.2u nearer the hatchery than they can
    /// stand, so a further-out move point should let cruise carry them
    /// closer to the true harvest spot before the SMART.
    /// </summary>
    public class MagannathaSePatternAHarvestFar1Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternAHarvestFar1Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseHarvestMoveThru => true;
        protected override float HarvestThruOffset => 1.15f;
    }
}
