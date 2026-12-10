using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest closest" (owner spec 2026-11-19
    /// 15:16): harvest move-thru aimed down the mineral-center -> hatchery
    /// ray (the shortest-walk line for BOTH legs) instead of the
    /// center -> SMH ray. Each mineral has one point closest to the
    /// hatchery; a worker standing on the line through it walks the least
    /// in both directions. The SMH-ray aim leaves several workers off that
    /// line (measured 0.1-0.6u), lengthening both legs.
    /// </summary>
    public class MagannathaSePatternAHarvestClosestBuild : MagannathaSePatternAHarvestThruBuild
    {
        public MagannathaSePatternAHarvestClosestBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool HarvestAimUsesHatcheryRay => true;
    }
}
