using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A" (owner spec 2026-11-19 04:27): the SE-spawn
    /// Pattern A copy of the validated flip68 book. Everything — opening
    /// choreography, SMART frames, flips, parks, suicide — is inherited
    /// unchanged from MagannathaSeFlip68Build; the only difference is the
    /// steady-state cycle: every miner's gather loop gains a return-cargo
    /// move-thru (cruise to 0.05 off the hatchery footprint, SMART return at
    /// onset-1) instead of letting the engine own the return leg.
    ///
    /// Steady state (owner spec): 2 book-driven workers on each A mineral
    /// (TA: 2-T1 + 1-T3, SA: 5-S1 + 4-S3, BA: 7-B1 + 11-B3, YA: 10-Y1 +
    /// 12-Y3) and 1 on each B mineral (TB: 3-T2, SB: 6-S2, BB: 8-B2,
    /// YB: 9-Y2). The second A miner is the role-3 worker via its book loop.
    /// </summary>
    public class MagannathaSePatternABuild : MagannathaSeFlip68Build
    {
        public MagannathaSePatternABuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseReturnMoveThru => true;

        // owner spec 2026-11-23 23:03: the role-1 workers' second home
        // harvest (in progress at f155) is their last on the A mineral —
        // after that set's return cargo they switch permanently to the
        // team's B mineral.
        protected override bool Role1SecondSetBSwap => true;

        // owner spec 2026-11-23 23:36: after role 1 takes over on the B
        // minerals, role 2 trades places — three B sets, then return cargo
        // and pair with role 3 on the A mineral. Steady state: role 1 solo
        // speed-mining B, roles 2+3 Pattern A on A.
        protected override bool Role2ASwapAfterThirdSet => true;

        // owner spec 2026-11-24 07:24 (Test 1): Yellow does not cross over —
        // 10-Y1 stays on YA and 9-Y2 stays on YB; Teal/Salmon/Blue still swap.
        protected override bool YellowCrossover => false;

        // owner spec 2026-11-24 09:06 (Test 2): Teal/Salmon/Blue role 2 stays
        // on the B mineral after role 1 crosses over — end state: roles 1+2
        // pair-mine B, role 3 alone on A. (Yellow unchanged from Test 1.)
        protected override bool Role2StaysOnB => true;
    }
}
