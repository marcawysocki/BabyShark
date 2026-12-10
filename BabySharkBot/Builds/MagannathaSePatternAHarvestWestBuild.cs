using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest west" (owner spec 2026-11-19
    /// 15:24): for the east column (SB, BB, BA, YA, YB) the closest part
    /// of the mineral to the hatchery is the WEST VERTEX — 1u west of the
    /// mineral x,y. The harvest move-thru aims DUE WEST of the center so
    /// the game's nearest-stand resolution lands the worker on the west
    /// vertex (touching at center-1.375, cy) instead of 0.38-0.94u NE of
    /// it, shortening both legs. TA/TB/SA keep the hatchery-ray aim (their
    /// closest point is not the west vertex).
    /// </summary>
    public class MagannathaSePatternAHarvestWestBuild : MagannathaSePatternAHarvestClosestBuild
    {
        public MagannathaSePatternAHarvestWestBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool HarvestAimUsesWestPoint(OrderedMineral m)
        {
            if (m == null || m.Position == null)
            {
                return false;
            }
            // SB, BB, BA, YA, YB (owner: "the west point of BB thru YA 1u
            // west of the x,y of the mineral is the closest part of the
            // mineral to the hatchery").
            return Near(m, 133.00f, 19.50f)   // SB
                || Near(m, 134.00f, 20.50f)   // BB
                || Near(m, 134.00f, 22.50f)   // BA
                || Near(m, 134.00f, 24.50f)   // YA
                || Near(m, 135.00f, 23.50f);  // YB
        }

        private static bool Near(OrderedMineral m, float x, float y)
        {
            return System.Math.Abs(m.Position.X - x) < 0.01f && System.Math.Abs(m.Position.Y - y) < 0.01f;
        }
    }
}
