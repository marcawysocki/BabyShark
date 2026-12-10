using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern JIT" (owner spec 2026-11-19 04:27): the SE-spawn
    /// Pattern JIT copy of the validated flip68 book. Inherits the flip68
    /// opening unchanged and adds the return-cargo move-thru cycle; the JIT
    /// difference is that every worker's loop alternates between its team's
    /// A and B mineral (teal: TA<->TB, salmon: SA<->SB, blue: BA<->BB,
    /// yellow: YA<->YB) — each pass through the loop mines the other mineral.
    /// </summary>
    public class MagannathaSePatternJitBuild : MagannathaSeFlip68Build
    {
        public MagannathaSePatternJitBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseReturnMoveThru => true;
        protected override bool AlternateAbMinerals => true;
        protected override bool UseTeamCorridor => true;
        protected override bool JitFirstReturnBump => true;
        // owner spec 2026-11-21 08:34: frame-zero bump experiment (runs 1-2,
        // both WORSE — see Worker Mining Knowledge.md "Pin-bump run 2").
        // Left available but OFF: the active opening is the champion
        // (3-T2 west staging crawl, which also accidentally clips 2-T1's
        // f8 manifest SW — the real source of the TA f69).
        protected override bool UseOpeningPinBump => false;
        // owner spec 2026-11-21 10:59 TEST 1 (isolation, PASSED — west crawl
        // alone preserves f69) and T3 east-bump (FAILED f75/f93): both left
        // available but OFF; the active opening is the champion.
        protected override bool UseT2WestHoldTest => false;
        protected override bool UseT3EastBumpTest => false;
        // owner spec 2026-11-21 14:39 TEST 1 (paused — stop-condition ruling
        // never given): teal TB stand + 3-T2 delayed return. OFF restores the
        // champion.
        protected override bool UseTealTbStandTest => false;
        // owner spec 2026-11-22 08:46: T2 NW-aim sidestep test — at f98 T2
        // moves to 0.75u west of T1's f107 corridor position (127.13,20.39)
        // so T1 reaches TB unimpeded; f110 SMART Return recalls T2. Result
        // 2026-11-22 10:23: pass clearance confirmed but TB pickup f178 = 3
        // frames SLOWER than the f175 reference — OFF for the 11:04 return-leg
        // sweep so sweep telemetry is clean.
        protected override bool UseT2NwWalkTest => false;
        // owner spec 2026-11-22 12:22 TEST 1: T1 legal-rim move on the flip
        // frame, +0.528 deep move-thru at f77, f90 SMART Harvest TB; 3-T2
        // mineral-walks to BB after its TB flip (out of the corridor).
        protected override bool UseT1ReturnChainTest => true;
        // owner spec 2026-11-24 17:58 "S3, B3, and Y3 learn the pin and burst
        // that T3 is doing": SE JIT only — the W4/W11/W12 openings get
        // 1-T3's champion press-pin cells and go terminal after the pin
        // SMART. NW JIT keeps the stop-bump cells (NW geometry differs).
        protected override bool UseJitRole3PressPin => true;
    }
}
