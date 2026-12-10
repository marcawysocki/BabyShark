using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest west smart" (owner spec 2026-11-19
    /// 15:33): the east column (SB, BB, BA, YA, YB) harvests with a literal
    /// POINT-SMART at the west-vertex stand (center-1.375, cy) — the unit
    /// SMART aims at the mineral center x,y, not the closest part of the
    /// irregularly shaped mineral, so every non-YA mineral slides off the
    /// west vertex (measured 0.34-0.79u NE even with the due-west aim).
    /// The point-SMART makes the worker walk to the exact stand and
    /// harvest from it, like YA's natural east-west approach. The return
    /// SMART onset is recalculated from the west-vertex pickup point (the
    /// stand is up to ~0.9u closer to the hatchery than the center).
    /// </summary>
    public class MagannathaSePatternAHarvestWestSmartBuild : MagannathaSePatternAHarvestWestBuild
    {
        public MagannathaSePatternAHarvestWestSmartBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override (float X, float Y) ReturnLegStartPoint(OrderedMineral m)
        {
            if (m != null && m.Position != null && HarvestAimUsesWestPoint(m))
            {
                return (m.Position.X - (1.0f + DroneRadius), m.Position.Y);
            }
            return base.ReturnLegStartPoint(m);
        }
    }
}
