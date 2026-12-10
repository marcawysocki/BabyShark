using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha NW Pattern JIT" (owner spec 2026-11-19 04:27): the NW-spawn
    /// Pattern JIT copy. Inherits the NW flip68 overrides from
    /// MagannathaNwFlip68Build and adds the return-cargo move-thru cycle with
    /// A/B alternation — every worker's loop switches between its team's two
    /// minerals each pass.
    /// </summary>
    public class MagannathaNwPatternJitBuild : MagannathaNwFlip68Build
    {
        public MagannathaNwPatternJitBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseReturnMoveThru => true;
        protected override bool AlternateAbMinerals => true;
        protected override bool UseTeamCorridor => true;
        protected override bool JitFirstReturnBump => true;
    }
}
