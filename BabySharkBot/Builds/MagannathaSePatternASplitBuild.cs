using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A split" (owner spec 2026-11-25 05:30, wing
    /// choreography corrected 16:10): the split-formation Pattern A. The
    /// inside six (W4-W9) split at frame zero, each walking straight to its
    /// nearest mineral and speed-mining on the 6-S2 model — W4->TB, W5->SA
    /// (champion unchanged), W6->SB (model unchanged), W7->BB, W8->BA,
    /// W9->YB. W1-W3 open unchanged to get W2 mining TA as fast as possible;
    /// W3 then parks as SA's SECOND miner. The yellow wing (owner 16:10) is
    /// team teal's trio inverted-mirrored: W10 does W3's exact job rotated
    /// (stages 3u NORTH, repositions f8 toward BA's lane, parks BA's SMH
    /// rf24, SMART flip-5), W11 does W2's job rotated (SOUTH jog f0 instead
    /// of W2's east SMART->BB, nose reposition rf7, SMART->YA), W12 = W1
    /// unchanged (YA role 3, gated second miner). The bumper-cell design
    /// (13:50/14:51 series) is superseded. No crossover, no team switch —
    /// every worker repeats its own mineral ASAP. The split books live
    /// behind UseSplitFormation in the base flip68 class; this subclass
    /// only turns the switch on with the swept SMART frames.
    /// </summary>
    public class MagannathaSePatternASplitBuild : MagannathaSeFlip68Build
    {
        public MagannathaSePatternASplitBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseReturnMoveThru => true;

        // owner spec 2026-11-25 05:30: the split formation itself.
        protected override bool UseSplitFormation => true;

        // 11-B3's SMART->YA onset (pasplit9 sweep: rf17 -> YA flip 74).
        protected override int SplitW11YaSmartFrame => 17;

        // owner spec 2026-11-26 08:07 (owner's diagnosis "you are not doing
        // Move thru commands to make the legs as fast as possible and that is
        // why the workers are not in position to burst"): every steady-state
        // loop re-engage leg becomes the proven 11-19 champion shape —
        // move-thru to the SMH-ray point + onset-1 SMART harvest (the
        // 11-19 sweep winner, avgCycle 108.1 vs 115.2 for the bare-SMART
        // baseline; the west-vertex/point-SMART variants were all rejected)
        // — on AppendPatternTail books (W2/W3/W6/W7/W9) and the chain-loop
        // tails (W5/W8/W11) alike.
        protected override bool UseHarvestMoveThru => true;

        // owner spec 2026-11-26 06:23: 9-Y2's f98 NW-TA mineral walk + f104
        // SMART Return + YB re-mine (split formation). On only in the split
        // test build.
        protected override bool UseY2NwWalkTest => true;
    }
}
