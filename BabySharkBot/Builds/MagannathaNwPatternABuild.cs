using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha NW Pattern A" (owner spec 2026-11-19 04:27): the NW-spawn
    /// Pattern A copy. Inherits the NW flip68 overrides (start-angle sign
    /// flips, W8 reposition mirror, W2/W3 absolute points) from
    /// MagannathaNwFlip68Build and adds only the Pattern A steady-state
    /// return-cargo move-thru cycle — 2 book-driven workers per A mineral,
    /// 1 per B mineral, same seats as the SE Pattern A.
    /// </summary>
    public class MagannathaNwPatternABuild : MagannathaNwFlip68Build
    {
        public MagannathaNwPatternABuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseReturnMoveThru => true;
    }
}
