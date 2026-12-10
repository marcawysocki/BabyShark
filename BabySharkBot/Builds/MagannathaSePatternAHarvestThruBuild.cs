using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A harvest-thru" (owner spec 2026-11-19
    /// 12:30): Pattern A plus the move-thru on the CYCLE harvest leg —
    /// each loop re-entry is MOVE to the SMH-ray point (1.05 from center,
    /// the current convention) + SMART harvest at onset-1, replacing the
    /// plain loop SMART (whose game-side arrive behavior brakes early and
    /// creeps the last ~1.5u into the mineral, ~7f per inbound).
    /// </summary>
    public class MagannathaSePatternAHarvestThruBuild : MagannathaSePatternABuild
    {
        public MagannathaSePatternAHarvestThruBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseHarvestMoveThru => true;
    }
}
