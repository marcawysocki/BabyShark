using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A burst" (owner spec 2026-11-23 06:55): the
    /// Pattern A base with the post-f110 role-3 burst swap. After its FIRST
    /// A-mineral cargo return each non-builder role-3 worker (1-T3, 4-S3,
    /// 11-B3) swaps permanently to its team's B mineral — walking to the B
    /// SMH stand as the press so the role-2 worker's flip-frame move kicks
    /// it toward the hatchery (the measured rim-press mechanic) — and then
    /// alternates on B via the send gate. 12-Y3 returns its first YA cargo,
    /// builds the spawning pool at bank 200. No bank-200 suicide anywhere
    /// in this build.
    ///
    /// Zerg build physics: the drone that builds the pool MORPHS INTO the
    /// building and ceases to exist (run paburst-v1: 12-Y3 built f347 and
    /// never mined again) — so the "resume" loop row in the pool tail is
    /// unreachable by design, kept only so the book stays well-formed.
    ///
    /// v1 has no role-1-bump double-burst (owner: the role 1 worker "may
    /// need" to bump role 3 toward the B mineral — v2 if v1 measures well).
    /// </summary>
    public class MagannathaSePatternABurstBuild : MagannathaSePatternABuild
    {
        public MagannathaSePatternABurstBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool Role3BurstSwap => true;
    }
}
