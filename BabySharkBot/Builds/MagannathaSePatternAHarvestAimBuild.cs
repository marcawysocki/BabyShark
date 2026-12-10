using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest-aim" (owner spec 2026-11-19 15:06):
    /// harvest move-thru PLUS the SMART-frame drift steering — the move-thru
    /// aim is shifted slightly OPPOSITE the direction each mineral's worker
    /// should slide, so the game resolves the harvest stand on the desired
    /// face without changing the harvest frame. First table (owner spec):
    /// SB aims 0.2 SW of the SMH line, TA/TB aim 0.15 E of the SMH line,
    /// all other minerals keep the on-ray aim for now (measure first).
    /// </summary>
    public class MagannathaSePatternAHarvestAimBuild : MagannathaSePatternAHarvestThruBuild
    {
        public MagannathaSePatternAHarvestAimBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override (float Dx, float Dy) HarvestAimOffset(OrderedMineral m)
        {
            if (m == null || m.Position == null)
            {
                return (0f, 0f);
            }
            // SW of the SMH by 0.2 (owner: "if we point to SW of the SMH by
            // 0.2 it might still arrive and harvest the same frame and not
            // gain distance for the return trip by drifting" NE).
            if (Near(m, 133.00f, 19.50f))
            {
                return (-0.1414f, -0.1414f);
            }
            // "TA and TB may want to be East of the SMH by just enough to
            // not change the frame."
            if (Near(m, 127.00f, 18.50f) || Near(m, 128.00f, 17.50f))
            {
                return (0.15f, 0f);
            }
            return (0f, 0f);
        }

        private static bool Near(OrderedMineral m, float x, float y)
        {
            return System.Math.Abs(m.Position.X - x) < 0.01f && System.Math.Abs(m.Position.Y - y) < 0.01f;
        }
    }
}
