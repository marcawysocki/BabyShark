using System;
using System.Collections.Generic;
using System.Linq;
using SC2APIProtocol;
using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Managers;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE flip68" (owner spec 2026-11-16 19:06 + 19:11): the build
    /// writes every worker's instruction book; the mining manager ONLY executes
    /// the books (all PatternJIT side-drivers and the old EarlySuicide harness
    /// are gated off by Settings.Flip68BuildMode). No production, no buildings,
    /// no helpers — the book IS the choreography, and the suicide is a plain
    /// book row ("at some condition do something", condition = T2's TB flip).
    ///
    /// Canon choreography (owner-verified telemetry 2026-11-16, seed 3 SE):
    ///   W2 (1-T3 label in the assignment layer — canon T1): f0 SMART walk->BB,
    ///       f7 MOVE (127.5,19.1), f13 SMART->TA, flips TA f69.
    ///   W3 (canon T2): f0 MOVE (124.5,21.5), f8 MOVE (128.5,18.1),
    ///       f24 SMART->TB, flips TB f79 — the suicide trigger.
    ///   W1 (canon T3): f9 MOVE to the TA wait point (TA SMH + 0.4u toward the
    ///       hatchery), stands on a gate-wait until W2 flips (f69), one takeover
    ///       SMART onto TA, then the TA loop.
    ///   W4 (canon S3): f15 MOVE to the owner's EXACT point (spec 18:19) —
    ///       SA mineral (130.00,18.50) at 0.85W / 1.5N = (129.15,20.00),
    ///       measured from the MINERAL center — parked behind the SA
    ///       harvester, ready to mine — then SMART->SA at relative frame 32,
    ///       then the bank-200 suicide.
    ///   W11/W12 (owner spec 17:20 + 18:19 parks): W11 f0 park at the owner's
    ///       EXACT point — BA mineral (134.00,22.50) at 1.75W / 0.1N =
    ///       (132.25,22.60), measured from the MINERAL — f32 SMART->BA;
    ///       W12 f0 park at the owner's EXACT point — YA mineral (134.00,24.50)
    ///       at 2W / 0.1N = (132.00,24.60), measured from the MINERAL —
    ///       f32 SMART->YA.
    ///   W5 (canon 5-S1, assignment T3, assigned mineral SA): f0 MOVE to the
    ///       2u-W/0.5u-S starting line, f7 MOVE-thru to SA's SMH stand, f13
    ///       SMART->SA (SA flip f69, tied with TA). Engine owns the SA cycle,
    ///       joins the suicide.
    ///   W7 (canon 7-B1, assigned BA): f0 MOVE 0.5u E / 2u N of its seat,
    ///       f7 MOVE-thru to BA's SMH stand, f13 SMART->BA. Objective: BA
    ///       flip earlier (3 pts).
    ///   W8 (canon 8-B2): f0 SMART mineral-walk -> SA (crosses W7's path);
    ///       on the contact frame a Move 2u west / 2u south of its contact
    ///       position (90-degree rotation of 4-S3's 2E/2S); then a move-thru
    ///       to BB's SMH stand and SMART->BB (owner spec 2026-11-17 14:42 —
    ///       BB flip = 1 pt, idle until a worker walks back).
    ///   W9/W10 (canon 9-Y2 / 10-Y1, owner spec 16:49 yellow pair): W9 f0
    ///       MOVE 0.25u E / 2u N, f9 thru to YB SMH, f15 SMART->YB (YB f83);
    ///       W10 f0 SMART walk->BB, f9 reposition 2W/2S of contact, f15 thru
    ///       to YA SMH, f21 SMART->YA (YA f69).
    ///   W6 (canon 6-S2, owner spec 2026-11-18 07:10): f0 MOVE-thru to SB's
    ///       SMH stand, f6 SMART->SB (+6 move->smart gap) — SB (the last
    ///       un-choreographed mineral) flips as soon as possible. All 8
    ///       minerals are choreographed; A minerals keep priority.
    ///   Suicide: every worker ATTACKs the own hatchery once the bank-200
    ///       gate opens. Book ends after the attack row.
    ///   owner spec 2026-11-18 07:49 (test): every move-thru target above is
    ///   1.05u W / 0.05u N of the MINERAL CENTER (0.05 off the footprint,
    ///   the 11-12 06:43 minofftest mechanic) instead of the SMH stand.
    ///   Phase 2 of the test moves each SMART to the measured first-in-range
    ///   frame (furthest from the mineral that still harvests without
    ///   moving).
    /// </summary>
    public class MagannathaSeFlip68Build : BabySharkBuild
    {
        // owner spec 2026-11-18 08:30: the move-thru target is the point ON
        // the mineral-center -> SMH ray at 1.05u from the center (0.05 off
        // the footprint) — as close to the mineral as the mining line
        // allows. Books then SMART BEFORE the worker's decel phase (see
        // TrySeed's stop-frame sweep comments).
        private (float X, float Y) SmhRayPoint(OrderedMineral m)
        {
            return HarvestThruPoint(m, 1.05f);
        }

        // owner experiment 2026-11-19 12:30: generalized SMH-ray aim point —
        // mineral center + offset along the center->SMH ray. 1.05 = 0.05
        // off the vertex radius (the move-thru convention); the harvest-leg
        // tests move the point further out (HarvestThruOffset).
        private (float X, float Y) HarvestThruPoint(OrderedMineral m, float offset)
        {
            var dx = m.SmHarvestPoint.X - m.Position.X;
            var dy = m.SmHarvestPoint.Y - m.Position.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            return ((float)(m.Position.X + dx / len * offset), (float)(m.Position.Y + dy / len * offset));
        }

        // owner experiment 2026-11-19 12:30: SMART harvest delay for the
        // cycle harvest move-thru = onset-1 of the cruise from the deposit
        // stand ring (ClosestStandOffset off the hatchery) to the move-thru
        // point. Fires one frame before the worker would reach the point,
        // so the harvest interrupt grabs it at cruise instead of the SMART
        // arrive behavior braking early and creeping in (~7f measured).
        private int HarvestThruDelay(OrderedMineral m, float hatchX, float hatchY)
        {
            var dx = m.Position.X - hatchX;
            var dy = m.Position.Y - hatchY;
            var len = Math.Sqrt(dx * dx + dy * dy);
            var travel = len - HarvestThruOffset - ClosestStandOffset;
            return Math.Max(2, (int)(travel / DroneCruisePerFrame) - 1);
        }

        // owner spec 2026-11-19: 6-S2's move-thru aims at the MIDPOINT OF THE
        // DIAGONAL SURFACE of the mineral (the diamond face facing the
        // worker), not the SMH-ray point. Footprint geometry: vertex radius
        // 1.0u (the 11-18 minofftest's "0.05 off the footprint" at 1.05u),
        // so a diamond face midpoint sits at center + (+-0.5, +-0.5) and the
        // aim point 0.05 off that face is (+-0.55, +-0.55). Signs follow
        // the mineral-center -> SMH approach ray, same data as SmhRayPoint.
        private static (float X, float Y) DiagonalFacePoint(OrderedMineral m)
        {
            var dx = m.SmHarvestPoint.X - m.Position.X;
            var dy = m.SmHarvestPoint.Y - m.Position.Y;
            var sx = dx >= 0 ? 1f : -1f;
            var sy = dy >= 0 ? 1f : -1f;
            return (m.Position.X + sx * 0.55f, m.Position.Y + sy * 0.55f);
        }

        // owner spec 2026-11-19 "move thru for return cargo": the return
        // leg mirrors the outbound move-thru. Hatchery footprint: 2.75
        // radius (owner doc item 2: 5.5 diameter) — the worker cruises to
        // 0.05 OFF the hatchery footprint on the mineral->hatchery line and
        // the SMART return issues the frame before its decel phase begins
        // (onset-1, the same mechanic as the outbound SMARTs). Returned
        // SmartDelay is the row's RelativeFrame measured from when the
        // book reaches the return row (i.e. frames after the move-thru
        // Move fires on the pickup edge).
        private const float HatcheryRadius = 2.75f;

        // owner experiment 2026-11-19 11:11: worker/drone radius, and the
        // return move-thru point variants built from it.
        protected const float DroneRadius = 0.375f;
        // Closest legal stand: worker touching the hatchery footprint.
        protected const float ClosestStandOffset = HatcheryRadius + DroneRadius;   // 3.125
        // Halfway between 0.05-off-the-footprint and the closest stand.
        protected const float HalfStandOffset = (HatcheryRadius + 0.05f + ClosestStandOffset) / 2f; // 2.9625

        // owner experiments 2026-11-19: return move-thru point = a point on
        // the mineral->hatchery line at this distance from the hatchery
        // center. Default is the closest legal stand (HatcheryRadius +
        // DroneRadius = 3.125): the ret-stand-1 experiment measured −1.8
        // frames/cycle vs 2.80 (0.05 off the footprint) and was promoted
        // during the 2026-11-19 19:45 clean-up. The inside-the-footprint
        // variant is refuted (the SMART jams behind the never-completing
        // MOVE); halfway (2.9625) was no better than 3.125.
        protected virtual float ReturnThruStandOffset => ClosestStandOffset;

        // owner experiment 2026-11-19 12:30: give the CYCLE harvest leg the
        // same move-thru treatment as the return leg — the loop re-entry
        // becomes MOVE to the SMH-ray point + SMART harvest at onset-1
        // (replacing the plain loop SMART and its rf-gate idle), entered
        // via a branch only the LoopJump reaches, so the opening books and
        // the locked first flips are untouched. HarvestThruOffset is the
        // point's distance from the mineral center along the SMH ray
        // (1.05 = 0.05 off the vertex radius, the current convention).
        protected virtual bool UseHarvestMoveThru => false;
        protected virtual float HarvestThruOffset => 1.05f;

        // owner experiment 2026-11-19 15:06: per-mineral aim offset applied
        // to the harvest move-thru point (on top of the SMH-ray point) to
        // steer the SMART-frame drift — aim slightly opposite the direction
        // the worker should slide, small enough to not change the harvest
        // frame. Default zero = aim stays on the center->SMH ray.
        protected virtual (float Dx, float Dy) HarvestAimOffset(OrderedMineral m) => (0f, 0f);

        // owner spec 2026-11-19 15:16: the stand that minimizes BOTH legs
        // sits ON the mineral-center -> hatchery line (each mineral has one
        // point closest to the hatchery). HarvestAimUsesHatcheryRay aims the
        // move-thru down that ray (offset from center) instead of the
        // center->SMH ray, so the game's nearest-face resolution lands the
        // worker on the shortest-walk line instead of off it (measured:
        // several stands off-line by 0.1-0.6u).
        protected virtual bool HarvestAimUsesHatcheryRay => false;

        // owner spec 2026-11-19 15:24: for the east column (SB, BB, BA, YA,
        // YB) the closest part of the mineral to the hatchery is the WEST
        // VERTEX — 1u west of the mineral x,y — not a point on the
        // center->hatchery ray (measured stands sit 0.38-0.94u NE of the
        // west-vertex stand: E+0.35/N+0.86 for SB, E+0.16/N+0.80 for BB,
        // E+0.06/N+0.38 for BA). HarvestAimUsesWestPoint aims the move-thru
        // DUE WEST of the center so the game's nearest-stand resolution
        // lands on the west vertex (worker touching at center-1.375, cy),
        // the shortest walk for both legs.
        protected virtual bool HarvestAimUsesWestPoint(OrderedMineral m) => false;

        private (float X, float Y) HatcheryRayPoint(OrderedMineral m, float hatchX, float hatchY, float offset)
        {
            var dx = hatchX - m.Position.X;
            var dy = hatchY - m.Position.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            return ((float)(m.Position.X + dx / len * offset), (float)(m.Position.Y + dy / len * offset));
        }

        // owner experiment 2026-11-19 10:43: SMART return lead. 1 = onset-1
        // (current, validated); 2 = onset-2 (two frames short of the return
        // point). The earlier SMART hands the worker to the deposit while
        // still deeper in cruise.
        protected virtual int ReturnSmartLeadFrames => 1;

        private (float X, float Y, int SmartDelay) ReturnMoveThru(OrderedMineral m, float hatchX, float hatchY)
        {
            var dx = m.Position.X - hatchX;
            var dy = m.Position.Y - hatchY;
            var dlen = Math.Sqrt(dx * dx + dy * dy);
            var ux = (float)(dx / dlen);
            var uy = (float)(dy / dlen);
            var pointOffset = ReturnThruStandOffset;
            var x = hatchX + ux * pointOffset;
            var y = hatchY + uy * pointOffset;
            // owner spec 2026-11-19 15:33: the onset is measured from where
            // the worker ACTUALLY picks up (ReturnLegStartPoint — the
            // west-vertex stand for the east column is up to ~0.9u closer
            // to the hatchery than the center, so a center-based onset
            // fires the return SMART several frames late, after the worker
            // already started braking into the move-thru point).
            var (sx, sy) = ReturnLegStartPoint(m);
            var len = Math.Sqrt((sx - hatchX) * (sx - hatchX) + (sy - hatchY) * (sy - hatchY));
            var cruiseFrames = (int)((len - pointOffset) / DroneCruisePerFrame);
            var delay = Math.Max(1, cruiseFrames - ReturnSmartLeadFrames); // onset-lead
            return (x, y, delay);
        }

        // owner spec 2026-11-19 15:33: pickup position that starts the
        // return leg. Default = the mineral center (the unit-SMART stand).
        // Builds that pin the stand elsewhere (west-vertex point-SMART)
        // override so the return SMART onset is measured from the real
        // pickup point.
        protected virtual (float X, float Y) ReturnLegStartPoint(OrderedMineral m) => (m.Position.X, m.Position.Y);

        // owner spec 2026-11-19: the Pattern A / Pattern JIT builds copy
        // these books. UseReturnMoveThru gives every miner a book-driven
        // cycle with the return move-thru (supersedes the BankGateWait
        // engine handoff in the copied books). AlternateAbMinerals makes
        // each loop cycle alternate between the team's A and B mineral
        // (Pattern JIT). Both default false so the flip68 books are
        // unchanged.
        protected virtual bool UseReturnMoveThru => false;
        protected virtual bool AlternateAbMinerals => false;
        // owner spec 2026-11-23 06:55 (Pattern A burst swap): after frame 110
        // the three non-builder role-3 workers (1-T3, 4-S3, 11-B3) swap
        // permanently from their team's A mineral to the B mineral after
        // their FIRST cargo return — walk to the B SMH stand (the press),
        // then B cycles. 12-Y3 becomes the pool builder (bank 200) instead
        // and resumes YA. No bank-200 suicide in this build. Default false so
        // the flip68 / Pattern A / Pattern JIT books are unchanged.
        protected virtual bool Role3BurstSwap => false;

        // owner spec 2026-11-23 23:03: the harvest the role-1 workers are
        // making at f155 on the Pattern A champion (their SECOND home-mineral
        // set — 2-T1/5-S1/7-B1/10-Y1 are all mid-second-harvest then) is
        // their LAST on the A mineral: after that set's return cargo they
        // switch permanently to the team's B mineral. The home book is two
        // LINEAR home cycles (no home loop), then the proven
        // AppendRole3BurstSwapTail B tail with the plain tail's bank-200
        // gate re-targeted at the B loop. The A mineral stays with its
        // role-3 worker. Default false so the flip68 / Pattern JIT books
        // are unchanged.
        protected virtual bool Role1SecondSetBSwap => false;

        // owner spec 2026-11-23 23:36 (team member switch, part 2): after
        // role 1 takes over on the B minerals, role 2 trades places with it
        // — role 2 finishes its current B set, returns cargo, and switches
        // to the team's A mineral, where it becomes the Pattern A speed-mining
        // pair with role 3. Role 1 speed-mines the B mineral solo; role 3
        // never moves. The book expression: role 2 runs THREE linear B sets
        // (role 1's takeover f278-289 lands inside the third on all four
        // teams), then the same alt-swap tail as role 1. Default false so
        // the flip68 / Pattern JIT books are unchanged.
        protected virtual bool Role2ASwapAfterThirdSet => false;

        // owner spec 2026-11-24 07:24 (new test series, Test 1): "Yellow does
        // not do the Cross Over ... Role 1 and 3 remain on YA for team
        // Yellow" — 10-Y1 and 9-Y2 keep their home minerals (YA / YB) and
        // only Teal/Salmon/Blue run the team-member switch. Default true so
        // every other build keeps the swap; the SE Pattern A build overrides
        // this to false.
        protected virtual bool YellowCrossover => true;

        // owner spec 2026-11-24 09:06 (new test series, Test 2): "Teal, Salmon,
        // Blue Role 2 Stays on B after Role 1 Crosses over" — the role-2 workers
        // (3-T2, 6-S2, 8-B2) do NOT trade to the A mineral; they keep mining B
        // (pairing with the crossed-over role 1), role 3 stays alone on A.
        // Default false so every other build keeps the 23:36 trade; the SE
        // Pattern A build overrides this to true.
        protected virtual bool Role2StaysOnB => false;

        // owner spec 2026-11-19 21:24 "The return point for JIT are not
        // good ... Team members are not even going to the same points":
        // every member of a team returns thru ONE shared corridor point —
        // the closest legal stand (ReturnThruStandOffset) on the
        // hatchery -> midpoint(team A, team B) ray — instead of each
        // worker/mineral having its own point on its own center ray. Each
        // leg's SMART onset is measured from that leg's actual harvest
        // stand (m.SmHarvestPoint, the best known harvest point), so both
        // legs stay as short as possible. With all three members walking
        // the same line in both directions they can bump-boost each other
        // (the dynamic half of the spec is a separate step).
        protected virtual bool UseTeamCorridor => false;

        // owner spec 2026-11-20 06:15 (JIT first-return stop bump): every
        // role-3 worker (1-T3/4-S3/11-B3/12-Y3) parks at its A mineral's
        // SMH stand — the exact position of its role-1 worker (2-T1/5-S1/
        // 7-B1/10-Y1). The frame role 1's first A-mineral pickup edge fires
        // (the same frame role 1's book gives it the move to the hatchery)
        // role 3 gets a Move onto role 1's LIVE position — the stop bump —
        // and its SMART harvest the NEXT frame. Role 3 loses one harvest
        // frame on the A mineral but role 1 is accelerated toward its
        // return and reaches the B mineral faster. FIRST return only — the
        // bump rows sit in the opening, before the loop, and the loop
        // target is the plain re-gather row, so no later cycle repeats
        // them ("This is only to get the Rhythm going").
        protected virtual bool JitFirstReturnBump => false;

        // owner spec 2026-11-24 17:58 "S3, B3, and Y3 learn the pin and burst
        // that T3 is doing": SE-JIT-only switch. When true (AND
        // JitFirstReturnBump), the W4/W11/W12 openings use 1-T3's champion
        // PRESS-PIN cells (AppendJitPinCells) and their books go TERMINAL
        // after the pin SMART — the engine owns role 3's steady cycle, same
        // as 1-T3's champion book. False keeps the 06:15 stop-bump cells +
        // alternation tail (NW JIT and every other build unchanged).
        protected virtual bool UseJitRole3PressPin => false;

        // owner spec 2026-11-25 05:30 (split-formation Pattern A, SE only):
        // the inside six (W4-W9) walk straight to their nearest mineral and
        // speed-mine on the 6-S2 model (f0 move-thru to the mineral's
        // diagonal face, onset-1 SMART, leg-maximized cycles, no crossover/
        // swap/stage tails): W4->TB, W5->SA (unchanged champion), W6->SB
        // (unchanged model), W7->BB, W8->BA, W9->YB. W3 keeps its W2-part
        // opening rows then parks as SA's SECOND miner; the yellow wing
        // rotates — W10 does the W2-shape BB mineral walk, stages at the NE
        // corner of the hatchery rim as the W11 bumper, then parks as BA's
        // second miner; W11 is the YA first miner (f0 SB mineral walk +
        // mirror reposition + frame-swept SMART YA); W12 unchanged (YA role
        // 3). W1/W2/W5/W6/W12 books are untouched. The SMART frames below
        // are sweep points (virtual per build, like JitS1SaFlipFrame).
        protected virtual bool UseSplitFormation => false;
        protected virtual int SplitTbSmartFrame => 27;   // W4 first TB pickup SMART (16->f81, 21->f77, 25->f76 — walk arrival ~f26)
        protected virtual int SplitBbSmartFrame => 22;   // W7 first BB pickup SMART (16->f74, 19->f71, 22->f71 — plateau)
        protected virtual int SplitBaSmartFrame => 14;   // W8 first BA pickup SMART (f12 and f14 both pickup f71 — plateau)
        protected virtual int SplitYbSmartFrame => 28;   // W9 first YB pickup SMART (20->f77, 23->f75, 26->f74)
        protected virtual int SplitW11YaSmartFrame => 13; // W11 first YA pickup SMART (W2 analog, swept)
        protected virtual int SplitW3SaSmartFrame => 66;  // W3 takeover SMART = SA flip - 5
        protected virtual int SplitW10BaSmartFrame => 65; // W10 takeover SMART = BA flip - 5
        // W11's row-1 reposition aims this far short of YA's center on the
        // hatchery->YA line (2-T1 analog: (127.5,19.1) is ~0.65u short of
        // TA's center; owner spec 2026-11-25 14:51).
        protected virtual float SplitW11NoseDist => 0.65f;

        // owner spec 2026-11-20 11:36 "exact position bump ... all the way to
        // the role 3 worker has its nose touching the mineral": the bump park
        // point is the role-3 worker's MEASURED harvest stand from the no-bump
        // frame-76 telemetry runs (tele76_se_20261120114628 /
        // tele76_nw_20261120114928) — offsets from the mineral center. The
        // stands (0.88-1.28u from center) are already INSIDE the literal
        // nose-touch distance (mineral radius 1.125 + worker radius 0.375 =
        // 1.5u): SC2 lets a harvesting worker overlap the mineral footprint,
        // so the measured stand IS "nose touching the mineral". NW overrides
        // are the 180-degree rotations (verified against the NW telemetry).
        protected virtual float Role3TaStandDx => 0.076f;
        protected virtual float Role3TaStandDy => 0.983f;
        protected virtual float Role3SaStandDx => -0.274f;
        protected virtual float Role3SaStandDy => 0.834f;
        protected virtual float Role3BaStandDx => -1.250f;
        protected virtual float Role3BaStandDy => 0.286f;
        protected virtual float Role3YaStandDx => -1.250f;
        protected virtual float Role3YaStandDy => 0.023f;

        // owner spec 2026-11-20 17:15: 2-T1's measured TA flip STAND from
        // the no-bump telemetry run (jitpushbase_se_20261120130234 f69:
        // pickup at (126.906,19.341); TA center (127.000,18.500)) — 1-T3's
        // planted park for the first-return telemetry test is THIS cell,
        // not the SMH (2-T1 clamps west of the SMH when harvesting).
        protected virtual float JitT1TaStandDx => -0.094f;
        protected virtual float JitT1TaStandDy => 0.841f;

        // owner spec 2026-11-24 17:58 (S3/B3/Y3 learn the press-pin): role-1
        // flip stands + flip frames, measured jitbase.log WPOS pickup edges —
        // 5-S1 SA f71 @ (129.734,19.317); 7-B1 BA f69 @ (132.628,22.509);
        // 10-Y1 YA f69 @ (132.659,24.666). 1-T3's TA equivalents stay inline
        // in its champion block (unchanged).
        protected virtual float JitS1SaStandDx => -0.266f;
        protected virtual float JitS1SaStandDy => 0.817f;
        protected virtual int JitS1SaFlipFrame => 71;
        protected virtual float JitB1BaStandDx => -1.372f;
        protected virtual float JitB1BaStandDy => 0.009f;
        protected virtual int JitB1BaFlipFrame => 69;
        protected virtual float JitY1YaStandDx => -1.341f;
        protected virtual float JitY1YaStandDy => 0.166f;
        protected virtual int JitY1YaFlipFrame => 69;

        // owner spec 2026-11-19 19:25 "a little stair step test": park 11
        // workers out of the way; 6-S2 mines SB, BB, BA, YB from three
        // STOPPED stand points each — (1.5W,0.25N), (1.25W,0.5N),
        // (1.0W,0.75N) of the mineral x,y — with the SMART issued only
        // after the worker has arrived and stopped (generous fixed frame
        // gates; the owner: "the test is not about speed"). Measure the
        // [DRONE PICKED UP] stand position / hatchery distance per step.
        protected virtual bool UseStairStepTest => false;

        // owner spec 2026-11-21 08:34 (frame-zero bump revisit, telemetry run
        // 1): 3-T2 parks at its OWN start cell against the hatchery rim while
        // 2-T1's f0 mineral walk to BB passes through its cell, then 1-T3
        // walks into the pin and 3-T2 gets its TB move. Fixed-frame opening,
        // contact frame measured from the run, tuned next. When false the
        // champion opening is untouched.
        protected virtual bool UseOpeningPinBump => false;

        // owner spec 2026-11-21 10:59 TEST 1: 3-T2 keeps ONLY its first move
        // (west staging) and never proceeds to TB — isolates whether the
        // baseline TA f69 clip comes from the f0-7 west crawl alone. When
        // false the champion opening is untouched.
        protected virtual bool UseT2WestHoldTest => false;

        // owner spec 2026-11-21 10:59: T3 takes over the east mineral walk
        // (SMART BB f0) and switches to a move at TB+0.8E/0.55N (~f24),
        // hoping 3-T2 (parked west-and-a-little-north, ON the walk lane)
        // bumps the manifest toward TB — can 1-T3 be a faster first TB
        // miner? Telemetry: the unconstrained mineral-walk crawl curve and
        // the actual manifest-contact frame are read from this run.
        protected virtual bool UseT3EastBumpTest => false;

        // owner spec 2026-11-21 14:39 (teal TB stand + delayed return, one
        // leg at a time): 2-T1 parks at the legal stand TB+0.75E/+0.55N
        // after its deposit (no SMART TB yet — Test 3 times that), and
        // 3-T2's FIRST TB return is delayed to ~f100 (rf21 off the flip) so
        // its SMART-Return walk north passes THROUGH 2-T1 head-on.
        // Test 1 stops the sequence if the return does not move straight
        // through (engine routes around / no bump).
        protected virtual bool UseTealTbStandTest => false;

        // owner spec 2026-11-21 16:08: telemetry test — 3-T2 gets a SMART
        // mineral walk to a KNOWN NW mineral tag at f100 and a SMART Return
        // to our hatchery at f110. The NW tag is hardcoded from the
        // Version0.15 dat on purpose: WRONG for live ladder (runtime tags
        // must be resolved per game), correct for this local test. If the
        // mechanic works, the booking path gets a runtime resolver later.
        protected virtual bool UseT2NwWalkTest => false;

        // owner spec 2026-11-26 06:23: 9-Y2 (split formation W9) gets a SMART
        // mineral walk to NW TA at f98, a non-queued SMART Return to our
        // hatchery at f104 (cancels the walk), then re-mines YB — it must not
        // path to the NW base. The walk target is resolved LIVE at booking
        // (far-base tags are PER-SESSION — 2026-11-21 t2nwwalk2 lesson):
        // NW TA = 180-degree rotation of SE TA about (76,76), nearest observed
        // mineral within 3u. Unresolved -> tag 0 -> the row no-ops loudly in
        // the log; no invented fallback.
        protected virtual bool UseY2NwWalkTest => false;

        // owner spec 2026-11-27 15:17 (stay-f166 pair-up): "Frame 92 Mineral
        // Walk 6-S2 to NW-TA until frame 102 then Smart Return to the
        // Hatchery then move towards TB" — 6-S2's FIRST SB return leg is the
        // proven 9-Y2 NW-walk maneuver at S2's frames: f92 SMART mineral walk
        // to the live-resolved NW TA (180-deg rotation of SE TA about (76,76),
        // nearest observed mineral within 3u), f102 NON-queued SMART Return
        // to our hatchery (cancels the walk so S2 never paths to the NW
        // base), deposit edge, then the pair-up swap move toward TB.
        protected virtual bool UseS2NwWalkReturn => false;

        // owner spec 2026-11-27 15:38 (stay-f166): "f106 Mineral Walk 7-B1 to
        // BA, then Coordinate with 11-B3 for BA" — after 7-B1's first BA
        // deposit, the re-engage leg is an f106 mineral walk (SMART) to BA,
        // then the park-and-pounce pair loop on BA forever: the send gate
        // holds each pounce until the incumbent's (11-B3's) 32nd harvest
        // frame — the 12:52 TB/YB pair coordination shape applied to the
        // blue A mineral.
        protected virtual bool UseB1BaCoordinate => false;

        // owner spec 2026-11-27 16:06 ("Yes fix the other from wondering
        // off"): the seven remaining harvest-thru loop workers (1-T3, 2-T1,
        // 4-S3, 5-S1, 10-Y1, 11-B3, 12-Y3) convert to the park-and-pounce
        // loop on their home mineral — the freed SB/BB were re-path magnets
        // for their loops' >15f unserved gather SMARTs (the pjitstay5-9
        // residual bounces). Opening rows and first-set cycles unchanged;
        // only the LOOP shape changes (AppendPairHomeTail, the proven
        // pair-up shape).
        protected virtual bool UseStayParkPounceLoops => false;

        // owner spec 2026-11-27 20:43 "change the returns to the Speed
        // mining returns": the cycle return legs become the proven staymin
        // SMR shape (BuildManager 2535-2565) — flip-edge Move 1u THRU the
        // mineral's measured SmReturnPoint (cruise, no decel into the rim),
        // the SmrArrivalGate loops the thru move until one frame out, Move
        // to the SmReturnPoint, queued SMART Return. Replaces the
        // corridor/ReturnMoveThru aim point in AppendCycle. Default false so
        // the flip68 / Pattern A / JIT corridor returns are unchanged.
        protected virtual bool UseSpeedMiningReturns => false;

        // owner spec 2026-11-29 19:19 (stay-f166): "When S1 returns to SA we
        // want to pin and Burst S3 into SB's Return line so that S3 will
        // either return 200 bank or pin and burst S2 at SB and S2 does the
        // Pin and Burst of the 200 bank" — S1's SA loop becomes pin & burst
        // (S3 launches at cruise on every shared flip), and S3's third set
        // (the f281 flip) detours onto SB's stand to pin 6-S2's f299 flip,
        // so S2's third SB return — the deposit that crosses the 200 bank —
        // is burst-launched. Default false: every other build in the family
        // keeps the plain park-and-pounce SA pair.
        protected virtual bool UseS3SbCascade => false;

        // owner spec 2026-11-22 12:22 TEST 1: the kick needs a MOVE ON THE
        // FLIP FRAME to a LEGAL return-cargo stand; f77 the +0.528 deep
        // move-thru (today's sweep: deeper = closer to the hatchery at the
        // SMART frame, monotonic); f90 SMART Harvest -> deposit + TB leg in
        // one command. 3-T2's post-flip command becomes a MINERAL WALK to BB
        // (leaves the return corridor, taps BB cargo, mines BB) so it cannot
        // interfere head-on with 2-T1. Metric: frame T1 flips TB.
        protected virtual bool UseT1ReturnChainTest => false;

        // Spawn-specific absolute points (owner spec 2026-11-18 09:45: SE
        // build is the base; MagannathaNwFlip68Build overrides these with the
        // 180-degree-rotation (center 76,76) equivalents measured from the
        // Sharky_Measured SE/NW telemetry). Everything else in the book is
        // computed from live mineral/hatchery/worker data and is spawn-agnostic.
        protected virtual float W2RepositionX => 127.5f;
        protected virtual float W2RepositionY => 19.1f;
        protected virtual float W3StartX => 124.5f;
        protected virtual float W3StartY => 21.5f;
        protected virtual float W3RepositionX => 128.5f;
        protected virtual float W3RepositionY => 18.1f;

        private const string Set = "flip68";
        private const int GatherDrone = (int)Abilities.HARVEST_GATHER_DRONE;
        private const int ReturnDrone = (int)Abilities.HARVEST_RETURN_DRONE;

        // Drone cruise speed in units per game frame (p90 measured, champion
        // telemetry 2026-11-14) — used to predict 4-S3's walk position on its
        // contact frame.
        private const float DroneCruisePerFrame = 0.176f;

        // owner spec 2026-11-17 11:54: the frame 4-S3's walk to BA contacts
        // 5-S1 — S3's reposition Move (2u E / 2u S of the contact position)
        // issues on this frame. Swept 3-12 (owner 11:54 re-run): f7/f8 tie
        // at SA flip f70; f7 kept.
        private const int S3ContactFrame = 7;

        // owner spec 2026-11-17 12:19: 5-S1's f0 starting-line offset (the
        // start ANGLE toward SA SMH): this many units west and south of the
        // live f0 seat. Swept 2026-11-17: 3.0/0.5 -> f70, 2.0/0.5 -> f69
        // (confirmed x2, ties TA's f69 flip) — 2.0/0.5 kept.
        private const float S1StartWestSe = 2f;
        private const float S1StartSouthSe = 0.5f;

        // Start-line offsets are absolute map directions (SE-tuned above).
        // The NW spawn mirrors them by negating both signs — virtual so the
        // NW subclass can flip them without touching SE behavior.
        protected virtual float S1StartWest => S1StartWestSe;
        protected virtual float S1StartSouth => S1StartSouthSe;
        // owner spec 2026-11-28 06:27 (stay-f166): "Change 5-S1 frame 0 Move
        // to 2W/1uN of starting position" — the north component of S1's f0
        // offset, ADDED to the seat Y (0 = the champion's pure south row).
        // The stay build sets South=0/North=1 so S1's f0 move drives 2W/1N
        // onto the hatchery rim — the pin for the S3 burst.
        protected virtual float S1StartNorth => 0f;

        // owner spec 2026-11-28 06:27 (stay-f166): "4-S3 Mineral Walk to BB.
        // Have S1 pin and Burst S3 off the Hatchery so that S3 can mine SA
        // asap" — 4-S3 opens with an f0 mineral walk toward BB (phasing east
        // along the start row, the launched-miner shape) while 5-S1's 2W/1N
        // f0 move crosses its line just north of S3's seat; at the crossing
        // frame S3's walk is canceled by a MOVE to SA's move-thru point, the
        // collision re-enable at the overlap bursts S3 south (off the
        // hatchery, toward SA) and presses S1 north onto the rim (the pin).
        // S3 then SMARTs SA on arrival (send gate passes — SA is free that
        // early), taking SA's FIRST-miner seat; S1's f17 SMART is held by
        // the same send gate until S3's 32nd harvest frame, making S1 the
        // second harvester. Default false — every other build keeps the
        // f15-stand / f66-SMART S3 opening and the 2W/0.5S S1 start line.
        protected virtual bool UseS1PinS3BbLaunch => false;

        // Virtual for the same NW sign-flip as the S1/W9 offsets below.
        protected virtual float W7StartEast => 0.5f;
        protected virtual float W7StartNorth => 2f;

        // Virtual for the same NW sign-flip as the start offsets above.
        // owner spec 2026-11-19: 7-B2's post-bump reposition angle is SE on
        // SE (was SW) and therefore NW on NW. Offsets are added to the
        // contact point: +X = east, -Y = south (this file's convention).
        protected virtual float W8MoveEast => 2f;
        protected virtual float W8MoveSouth => 2f;

        // owner spec 2026-11-17 16:49: the yellow pair (9-Y2 -> YB, 10-Y1
        // walk->BB then -> YA) gets its OWN contact frame so the sweep for
        // best YA/YB flip does not move the proven salmon/blue books.
        // Swept f4-f10: f9 wins big on YA (f70 vs f75+ elsewhere).
        private const int YellowContactFrame = 9;

        // 9-Y2's f0 starting-line offset (north / slightly east of its
        // seat). Swept at f9: E0.25/N2.0 -> YA flip f69 (all four A
        // minerals flip f69; confirmed x2) with YB f83 — kept.
        private const float W9StartEastSe = 0.25f;
        private const float W9StartNorthSe = 2f;

        // Virtual for the same NW sign-flip as the S1 offsets above.
        protected virtual float W9StartEast => W9StartEastSe;
        protected virtual float W9StartNorth => W9StartNorthSe;


        private bool _seeded;
        private bool _seedPendingLogged;

        public MagannathaSeFlip68Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        public override void OnStart(int frame)
        {
            base.OnStart(frame);
            _seeded = false;
            _seedPendingLogged = false;
            Console.WriteLine("[FLIP68] build started — waiting for map data + observation to seed all 12 worker books");
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            // Once the books are seeded this build never issues another command:
            // the mining manager's book executor is the only command source.
            if (_seeded)
            {
                return Array.Empty<SC2APIProtocol.Action>();
            }
            if (observation?.Observation?.RawData?.Units == null)
            {
                return Array.Empty<SC2APIProtocol.Action>();
            }

            TrySeed((int)observation.Observation.GameLoop);
            return Array.Empty<SC2APIProtocol.Action>();
        }

        private void TrySeed(int frame)
        {
            var snapshot = Globals.CurrentObservation;
            var mapData = Globals.CurrentMapData;
            if (snapshot?.SelfUnits == null || snapshot.SelfUnits.Count == 0 || mapData == null)
            {
                return;
            }

            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            if (startIndex < 0)
            {
                return;
            }

            var teams = mapData.TeamPatchAssignments.ElementAtOrDefault(startIndex);
            var assigned = mapData.AssignedWorkers.ElementAtOrDefault(startIndex);
            var minerals = mapData.OrderedMainMinerals.ElementAtOrDefault(startIndex);
            if (teams == null || assigned == null || minerals == null)
            {
                return;
            }

            var workersByLabel = new Dictionary<string, WorkerEntryDto>(StringComparer.OrdinalIgnoreCase);
            foreach (var team in teams)
            {
                foreach (var worker in team?.Workers ?? new List<WorkerEntryDto>())
                {
                    if (worker != null && worker.UnitTag != 0 && !string.IsNullOrWhiteSpace(worker.StartLabel))
                    {
                        workersByLabel[worker.StartLabel] = worker;
                    }
                }
            }

            var ta = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var tb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var bb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "BB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var ba = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "BA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var sa = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var ya = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "YA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var yb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "YB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var sb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            if (ta == null || tb == null || bb == null || ba == null || sa == null || ya == null || yb == null || sb == null)
            {
                LogPending(frame, $"minerals not resolved yet (TA={(ta == null ? "missing" : "ok")} TB={(tb == null ? "missing" : "ok")} BB={(bb == null ? "missing" : "ok")} BA={(ba == null ? "missing" : "ok")} SA={(sa == null ? "missing" : "ok")} YA={(ya == null ? "missing" : "ok")} YB={(yb == null ? "missing" : "ok")} SB={(sb == null ? "missing" : "ok")})");
                return;
            }

            if (!workersByLabel.TryGetValue("W1", out var w1)
                || !workersByLabel.TryGetValue("W2", out var w2)
                || !workersByLabel.TryGetValue("W3", out var w3)
                || !workersByLabel.TryGetValue("W4", out var w4)
                || !workersByLabel.TryGetValue("W5", out var w5)
                || !workersByLabel.TryGetValue("W6", out var w6)
                || !workersByLabel.TryGetValue("W7", out var w7)
                || !workersByLabel.TryGetValue("W8", out var w8)
                || !workersByLabel.TryGetValue("W9", out var w9)
                || !workersByLabel.TryGetValue("W10", out var w10)
                || !workersByLabel.TryGetValue("W11", out var w11)
                || !workersByLabel.TryGetValue("W12", out var w12))
            {
                LogPending(frame, "worker labels W1-W5/W7-W12 not all resolved yet");
                return;
            }

            var hatchery = snapshot.SelfUnits.Values
                .Where(u => u != null && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY)
                .OrderBy(u => DistanceSquared(u.Position, ta.Position))
                .FirstOrDefault();
            if (hatchery == null || hatchery.UnitTag == 0 || hatchery.Position == null)
            {
                LogPending(frame, "own hatchery not observed yet");
                return;
            }

            var hatchTag = hatchery.UnitTag;
            var taTag = ta.UnitTag;
            var tbTag = tb.UnitTag;
            var bbTag = bb.UnitTag;
            var baTag = ba.UnitTag;
            var saTag = sa.UnitTag;
            var yaTag = ya.UnitTag;
            var ybTag = yb.UnitTag;
            var sbTag = sb.UnitTag;

            // W1's takeover stand point: TA SM harvest point + 0.4u toward the
            // hatchery (owner spec — T3 waits in the red box until T1 finishes).
            var dx = hatchery.Position.X - ta.SmHarvestPoint.X;
            var dy = hatchery.Position.Y - ta.SmHarvestPoint.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len <= 0.001)
            {
                LogPending(frame, "TA SM harvest point degenerate — cannot compute wait point");
                return;
            }
            var waitX = ta.SmHarvestPoint.X + (float)(dx / len * 0.4);
            var waitY = ta.SmHarvestPoint.Y + (float)(dy / len * 0.4);

            // W5 (canon 5-S1, assignment T3) SA approach geometry (owner spec
            // 2026-11-17 10:09 + 11:54): starting line 0.5u south / 3u west of
            // its live f0 position; the move-thru target is SA's SMH stand
            // itself ("it should have a move thru to SA SMH").
            if (!snapshot.SelfUnits.TryGetValue(w5.UnitTag, out var w5Unit) || w5Unit.Position == null)
            {
                LogPending(frame, "W5 (5-S1) live position not observed yet");
                return;
            }
            var s1StartX = w5Unit.Position.X - S1StartWest;
            var s1StartY = w5Unit.Position.Y - S1StartSouth + S1StartNorth;
            // owner spec 2026-11-18 08:30: thru target = SMH-ray point 0.05
            // off SA's footprint (as close as the mining line allows).
            var (s1ThruX, s1ThruY) = SmhRayPoint(sa);

            // owner spec 2026-11-17 17:27: 4-S3 no longer walks to BA. At f15
            // it Moves to 1u north / 0.7u west of SA's SMH stand — parked
            // and ready — and SMARTs SA at relative frame 32 (the W11/W12
            // parked stand-in pattern).
            // Blue-team 90-degree rotation of the 5-S1/4-S3 pattern (owner
            // spec 2026-11-17 14:36): W8 (canon 8-B2) opens with a mineral
            // walk to SA — its transparent walk crosses W7's path in the
            // south corridor; W7 (canon 7-B1, assigned BA) starts NORTH and
            // slightly east of its seat, move-thru to BA's SMH stand on the
            // contact frame, SMART->BA. Objectives: BA flip earlier (3 pts),
            // BB flip (1 pt) — "the faster we are on A minerals".
            if (!snapshot.SelfUnits.TryGetValue(w7.UnitTag, out var w7Unit) || w7Unit.Position == null)
            {
                LogPending(frame, "W7 (7-B1) live position not observed yet");
                return;
            }
            if (!snapshot.SelfUnits.TryGetValue(w8.UnitTag, out var w8Unit) || w8Unit.Position == null)
            {
                LogPending(frame, "W8 (8-B2) live position not observed yet");
                return;
            }
            var w7StartX = w7Unit.Position.X + W7StartEast; // slightly east
            var w7StartY = w7Unit.Position.Y + W7StartNorth; // 2u north
            // owner spec 2026-11-18 08:30: thru target = SMH-ray point 0.05
            // off BA's footprint.
            var (w7ThruX, w7ThruY) = SmhRayPoint(ba);
            var w8Wx = sa.HarvestPoint.X - w8Unit.Position.X;
            var w8Wy = sa.HarvestPoint.Y - w8Unit.Position.Y;
            var w8Wlen = Math.Sqrt(w8Wx * w8Wx + w8Wy * w8Wy);
            if (w8Wlen <= 0.001)
            {
                LogPending(frame, "SA harvest point degenerate — cannot compute 8-B2 contact point");
                return;
            }
            var w8ContactX = w8Unit.Position.X + (float)(w8Wx / w8Wlen * DroneCruisePerFrame * S3ContactFrame);
            var w8ContactY = w8Unit.Position.Y + (float)(w8Wy / w8Wlen * DroneCruisePerFrame * S3ContactFrame);
            // owner spec 2026-11-19: post-bump angle SE on SE (owner: "SE
            // 7-B2 should be SE not SW"), NW on NW — signs flip per spawn.
            var w8MoveX = w8ContactX + W8MoveEast;
            var w8MoveY = w8ContactY - W8MoveSouth;
            // owner spec 2026-11-17 14:42: after the bump frame W8 moves
            // THRU to BB's SMH stand and mines BB (the 1-point objective —
            // BB is idle until a worker walks back).
            // owner spec 2026-11-18 08:30: thru target = SMH-ray point 0.05
            // off BB's footprint.
            var (w8ThruX, w8ThruY) = SmhRayPoint(bb);

            // Yellow-team rotation, one seat south (owner spec 2026-11-17
            // 16:49): W9 (canon 9-Y2) mirrors W7/3-T2 — f0 N/slightly-E
            // start, move-thru to YB's SMH on the contact frame, SMART->YB
            // as soon as it can. W10 (canon 10-Y1) mirrors W8 — f0 mineral
            // walk to BB (crosses W9's path), reposition 2u W / 2u S of
            // contact on the bump frame, then move-thru to YA's SMH and
            // SMART->YA as soon as possible. W11 (11-B3) and W12 (12-Y3)
            // open on mineral walks to BB — sandwich pushers, telemetry
            // first (owner wants to watch what their walks do).
            if (!snapshot.SelfUnits.TryGetValue(w9.UnitTag, out var w9Unit) || w9Unit.Position == null)
            {
                LogPending(frame, "W9 (9-Y2) live position not observed yet");
                return;
            }
            if (!snapshot.SelfUnits.TryGetValue(w10.UnitTag, out var w10Unit) || w10Unit.Position == null)
            {
                LogPending(frame, "W10 (10-Y1) live position not observed yet");
                return;
            }
            if (!snapshot.SelfUnits.TryGetValue(w11.UnitTag, out var w11Unit) || w11Unit.Position == null)
            {
                LogPending(frame, "W11 (11-B3) live position not observed yet");
                return;
            }
            if (!snapshot.SelfUnits.TryGetValue(w12.UnitTag, out var w12Unit) || w12Unit.Position == null)
            {
                LogPending(frame, "W12 (12-Y3) live position not observed yet");
                return;
            }
            var w9StartX = w9Unit.Position.X + W9StartEast; // slightly east
            var w9StartY = w9Unit.Position.Y + W9StartNorth; // north
            // owner spec 2026-11-18 08:30: thru target = SMH-ray point 0.05
            // off YB's footprint.
            var (w9ThruX, w9ThruY) = SmhRayPoint(yb);
            var w10Wx = bb.HarvestPoint.X - w10Unit.Position.X;
            var w10Wy = bb.HarvestPoint.Y - w10Unit.Position.Y;
            var w10Wlen = Math.Sqrt(w10Wx * w10Wx + w10Wy * w10Wy);
            if (w10Wlen <= 0.001)
            {
                LogPending(frame, "BB harvest point degenerate — cannot compute 10-Y1 contact point");
                return;
            }
            var w10ContactX = w10Unit.Position.X + (float)(w10Wx / w10Wlen * DroneCruisePerFrame * YellowContactFrame);
            var w10ContactY = w10Unit.Position.Y + (float)(w10Wy / w10Wlen * DroneCruisePerFrame * YellowContactFrame);
            var w10MoveX = w10ContactX - 2f; // 2u west of the contact position
            var w10MoveY = w10ContactY - 2f; // 2u south of the contact position
            // owner spec 2026-11-18 08:30: thru target = SMH-ray point 0.05
            // off YA's footprint.
            var (w10ThruX, w10ThruY) = SmhRayPoint(ya);

            var relativeFrame = Settings.GetRelativeFrame(frame);

            if (UseStairStepTest)
            {
                SeedStairStepBooks(frame, relativeFrame, assigned, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    sb, sbTag, bb, bbTag, ba, baTag, yb, ybTag,
                    w1, w2, w3, w4, w5, w6, w7, w8, w9, w10, w11, w12);
                _seeded = true;
                return;
            }

            // The four teal books. Gate worker for the suicide = W3's TB flip.
            // owner spec 2026-11-19: the Pattern A / JIT copies extend W2/W3
            // with the return move-thru cycle (JIT adds the TB/TA alternate).
            List<WorkerInstruction> w2Book;
            if (JitFirstReturnBump)
            {
                // owner spec 2026-11-20 21:01: after the JIT-point move
                // completes, 2-T1 RETURNS the cargo (deposit at the hatchery),
                // waits for the deposit edge, then gets a one-shot SMART to
                // TB — engine owns the TB cycle after that (same terminal
                // takeover pattern as W1's row 2). Replaces the telemetry
                // hold (BankGateWait) so we can see the full
                // TA-flip -> JIT point -> deposit -> TB first pickup.
                var (jitX, jitY) = JitPairReturnPoint(ta, tb, hatchery.Position.X, hatchery.Position.Y, ReturnThruStandOffset);
                // owner spec 2026-11-20 22:40: exploit the overshoot — 2-T1
                // passes THROUGH the return point at cruise (consume ~f88),
                // so shifting the point toward TB's side should hold the
                // consume/deposit frames while starting the post-deposit TB
                // leg closer to TB at a better angle (clearing the TA/SA
                // walk-around gate). Bias 0.15u from the midpoint ray
                // toward TB, same radius.
                {
                    var bdx = tb.Position.X - jitX;
                    var bdy = tb.Position.Y - jitY;
                    var blen = Math.Sqrt(bdx * bdx + bdy * bdy);
                    jitX += (float)(bdx / blen * 0.30);
                    jitY += (float)(bdy / blen * 0.30);
                }
                var tbSmh = SmhRayPoint(tb);
                w2Book = new List<WorkerInstruction>
                {
                    GatherRow(bbTag, 0, noCondition: false),   // 0: f0 SMART walk->BB
                    MoveRow(W2RepositionX, W2RepositionY, 7),  // 1
                    GatherRow(taTag, 13, noCondition: false),  // 2: f13 SMART->TA
                    FlipWait(),                                // 3: TA pickup edge
                    MoveRow(jitX, jitY, 0),                    // 4: flip frame — MOVE ONLY to the JIT return point
                    ReturnRow(taTag),                          // 5: return cargo at the hatchery
                    HandoffWait(),                             // 6: pass on the deposit edge
                    // owner spec 2026-11-20 23:22: MOVE from the return-cargo
                    // point to TB's SMH-ray point (cruise, no harvest
                    // deceleration) — the SMART chains at move consumption.
                    MoveRow(tbSmh.X, tbSmh.Y, 0),              // 7: MOVE -> TB SMH-ray point, fires the frame the HandoffWait passes
                    GatherRow(tbTag, -1, noCondition: false),  // 8: SMART -> TB, position-gated at the TB stand (holds until within 0.25u)
                };
                if (UseTealTbStandTest)
                {
                    // owner spec 2026-11-21 14:39 TEST 1: 2-T1 parks at the
                    // legal stand TB+0.75E/+0.55N and WAITS (no SMART TB —
                    // Test 3 times that). Terminal book after the stand
                    // move; 3-T2's delayed SMART Return (w3Book below)
                    // walks north THROUGH this stand on its way to the
                    // hatchery.
                    w2Book.RemoveRange(7, 2);
                    w2Book.Add(MoveRow(tb.Position.X + 0.75f, tb.Position.Y + 0.55f, 0));  // 7: stand point NE of TB
                }
                if (Settings.T2ReturnFrame >= 0)
                {
                    // owner spec 2026-11-22 11:04: return-leg sweep. Row 4
                    // move-thru extended by Settings.T2MoveExt units along the
                    // unit vector toward the hatchery (deeper = worker presses
                    // the hatchery rim), row 5 becomes a NON-QUEUED SMART
                    // Return at absolute frame Settings.T2ReturnFrame (the
                    // champion's queued return makes T1 brake into the JIT
                    // point, deposit f92 — the sweep hunts a faster deposit).
                    var hx = hatchery.Position.X;
                    var hy = hatchery.Position.Y;
                    var rdx = hx - jitX;
                    var rdy = hy - jitY;
                    var rlen = Math.Sqrt(rdx * rdx + rdy * rdy);
                    var extX = jitX + (float)(rdx / rlen * Settings.T2MoveExt);
                    var extY = jitY + (float)(rdy / rlen * Settings.T2MoveExt);
                    w2Book[4] = MoveRow(extX, extY, 0);
                    // RequireFrame is the ABSOLUTE game-frame floor (owner spec
                    // 2026-10-22 jitRMFineTune gate, manager line ~2738) —
                    // RelativeFrame is measured from the last wait/passage
                    // (f69 flip), which fired this row at f160 in the probe.
                    w2Book[5] = ReturnRow(taTag);
                    w2Book[5].RequireFrame = Settings.T2ReturnFrame;
                    w2Book[5].Queue = false;
                    Console.WriteLine($"[T2SWEEP] retFrame={Settings.T2ReturnFrame} ext={Settings.T2MoveExt:F3} moveTo=({extX:F2},{extY:F2})");
                }
                if (UseT1ReturnChainTest)
                {
                    // owner spec 2026-11-22 19:15: ONE STRAIGHT LINE hatchery
                    // -> deposit -> TB. Row 4 = flip-frame MOVE DIRECTLY to the
                    // +0.528-deep point ON the line hatchery -> (TB+0.75E/
                    // +0.5N) (owner 18:05: single flip-frame move, no f77 row)
                    // so the rim press and the deposit land on that line.
                    // Row 5 = SMART Return at ABSOLUTE f87 NON-QUEUED (owner
                    // 17:57/18:29 — RequireFrame is the ABSOLUTE floor).
                    // Rows 7-8 = MOVE to TB+0.75E/+0.5N, then position-gated
                    // SMART TB (champion row-8 shape) — the post-deposit MOVE
                    // owner 19:15 says is missing ("T1 has no move command
                    // after the Deposit"); the outbound leg continues on the
                    // same straight line. The queued face-east row is DROPPED
                    // (not owner-ordered — flagged in the report): with the
                    // straight line the approach facing already equals the
                    // outbound bearing, so there is no turn to fix.
                    var chx = hatchery.Position.X;
                    var chy = hatchery.Position.Y;
                    var tbx = tb.Position.X + 0.75f;
                    var tby = tb.Position.Y + 0.5f;
                    var ldx = tbx - chx;
                    var ldy = tby - chy;
                    var llen = Math.Sqrt(ldx * ldx + ldy * ldy);
                    if (Settings.T1QueuedReturn)
                    {
                        // owner spec 2026-11-22 19:48: champion queued-return
                        // shape on the straight line. Row 4 = flip-frame MOVE
                        // to the REACHABLE 3.125 stand point ON the
                        // hatchery->TB line (128.09,21.43 seed 3) — a legal
                        // stand, so the move COMPLETES and the QUEUED SMART
                        // Return chains at completion with no mid-cruise brake
                        // (a queued return behind an UNREACHABLE point never
                        // fires — Nov-22 fact). Rows 6-8 = same tail: deposit
                        // edge, MOVE to TB+0.75E/+0.5N, SMART TB at f120.
                        var standOff = Settings.T1StandOffset > 0 ? Settings.T1StandOffset : ReturnThruStandOffset;
                        var standX = (float)(chx + ldx / llen * standOff);
                        var standY = (float)(chy + ldy / llen * standOff);
                        w2Book[4] = MoveRow(standX, standY, 0);  // 4: flip-frame MOVE to the reachable straight-line stand point
                        w2Book.RemoveRange(5, 4);                // drop old 5-8
                        var qReturn = ReturnRow(taTag);          // 5: QUEUED SMART Return — chains at move completion
                        qReturn.Queue = true;
                        w2Book.Add(qReturn);
                        w2Book.Add(HandoffWait());               // 6: deposit edge
                        w2Book.Add(MoveRow(tbx, tby, 0));        // 7: MOVE -> TB+0.75E/+0.5N
                        if (Settings.T2LineMode > 0)
                        {
                            // owner spec 2026-11-22 21:34: while 3-T2 slow-cruises
                            // the corridor (TB -> hatchery, carrying, both legs
                            // slow), 2-T1 MINERAL WALKS f101-108 to phase through
                            // the pass instead of dodging, then resumes its move
                            // to TB. Absolute floors — RelativeFrame would count
                            // from the f93 deposit-edge passage.
                            var mw = GatherRow(tbTag, -1, noCondition: true);  // 8: mineral walk toward TB
                            mw.RequireFrame = 101;
                            w2Book.Add(mw);
                            var reMove = MoveRow(tbx, tby, 0);                 // 9: re-issue MOVE -> TB
                            reMove.RequireFrame = Settings.T1WalkEnd >= 0 ? Settings.T1WalkEnd : 108;
                            w2Book.Add(reMove);
                        }
                        var qTbSmart = GatherRow(tbTag, -1, noCondition: true);  // 10 (or 8): SMART TB at f120
                        qTbSmart.RequireFrame = 120;
                        w2Book.Add(qTbSmart);
                        Console.WriteLine($"[T1CHAIN] queuedStand stand=({standX:F2},{standY:F2}) r={standOff:F3} tbMove=({tbx:F2},{tby:F2}) tbSmartFrame=120 mw={(Settings.T2LineMode > 0 ? $"101-{ (Settings.T1WalkEnd >= 0 ? Settings.T1WalkEnd : 108) }" : "off")}");
                    }
                    else
                    {
                    var deepX = (float)(chx + ldx / llen * (ReturnThruStandOffset - 0.528));
                    var deepY = (float)(chy + ldy / llen * (ReturnThruStandOffset - 0.528));
                    w2Book[4] = MoveRow(deepX, deepY, 0);        // 4: flip-frame MOVE DIRECTLY to the deep point on the hatchery->TB line
                    w2Book.RemoveRange(5, 4);                    // drop old 5-8 (f77 deep move, HandoffWait, TB-SMH move, gated SMART)
                    var chainReturn = ReturnRow(taTag);          // 5: SMART Return — deposits while carrying
                    // owner spec 2026-11-22 19:41: sweep a LATER return frame —
                    // f87/89 brake too early on this longer TB leg; the metric
                    // is T1's position at f119 (closer to TB = better), which
                    // sets up the f120 SMART TB. --t2ret=N drives the sweep
                    // (default -1 -> f87).
                    chainReturn.RequireFrame = Settings.T2ReturnFrame >= 0 ? Settings.T2ReturnFrame : 87;
                    chainReturn.Queue = false;
                    w2Book.Add(chainReturn);
                    w2Book.Add(HandoffWait());                   // 6: deposit edge
                    w2Book.Add(MoveRow(tbx, tby, 0));            // 7: MOVE -> TB+0.75E/+0.5N, fires on the deposit edge
                    // owner spec 2026-11-22 19:27: SMART TB at ABSOLUTE f120 —
                    // NoCondition so only the absolute floor governs (t1chain9's
                    // position gate fired at f127 and the worker then sat in
                    // contact 46f before pickup; an f120 SMART lets the engine
                    // path the worker into harvest range during the approach).
                    var tbSmart = GatherRow(tbTag, -1, noCondition: true);  // 8: SMART TB at f120
                    tbSmart.RequireFrame = 120;
                    w2Book.Add(tbSmart);
                    Console.WriteLine($"[T1CHAIN] straightLine deep=({deepX:F2},{deepY:F2}) returnFrame={chainReturn.RequireFrame} tbMove=({tbx:F2},{tby:F2}) tbSmartFrame=120");
                    }
                }
            }
            else if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 2-T1 keeps the
                // champion opening (f0 SMART walk->BB, f7 reposition, f13
                // SMART->TA); the LOOP becomes park-and-pounce on TA,
                // coordinating with 1-T3 via the send gate (pjitstay5's
                // 2×SB bounces were the harvest-thru loop's >15f unserved
                // SMARTs re-pathing to the freed SB).
                w2Book = new List<WorkerInstruction>
                {
                    GatherRow(bbTag, 0, noCondition: false),   // 0: f0 SMART walk->BB
                    MoveRow(W2RepositionX, W2RepositionY, 7),  // 1
                    GatherRow(taTag, 13, noCondition: false),  // 2: f13 SMART->TA
                };
                (float X, float Y)? taCorridor = null;
                if (UseTeamCorridor)
                {
                    taCorridor = TeamCorridorPoint(ta, tb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendPairHomeTail(w2Book, 2, taTag, ta, taCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w1.UnitTag);   // owner 2026-11-29 08:03: cross gate = w1 (1-T3), the TA share partner
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-23 17:40: the stop bump (press/kick) FAILED
                // (rev3 measured: 1-T3 return leg 31f vs 28f unbumped — zero
                // kick). Restore to the pre-stop-bump v1 (owner 16:08): 2-T1
                // is the TA miner and takes the f126 freeze (with 5-S1/7-B1),
                // 1-T3 is the plain second TA miner (rf13 cycle below). No
                // press book anywhere.
                w2Book = AppendPatternTail(
                    new List<WorkerInstruction>
                    {
                        GatherRow(bbTag, 0, noCondition: false),   // 0: f0 SMART walk->BB
                        MoveRow(W2RepositionX, W2RepositionY, 7),  // 1
                        GatherRow(taTag, 13, noCondition: false),  // 2: f13 SMART->TA
                    },
                    2, taTag, ta, tbTag, tb, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    firstReturnMoveToHatch: JitFirstReturnBump, freezeFrame: Role3BurstSwap ? 126 : -1,
                    swapToAltAfterSets: Role1SecondSetBSwap ? 2 : -1,
                    swapMineralWalkThru: true);   // owner 2026-11-24 05:33: mineral walk thru role 2; owner 23:03: 2-T1 swaps to TB after its second TA set
            }
            else
            {
                w2Book = new List<WorkerInstruction>
                {
                GatherRow(bbTag, 0, noCondition: false),   // 0: f0 SMART walk->BB
                MoveRow(W2RepositionX, W2RepositionY, 7),  // 1
                GatherRow(taTag, 13, noCondition: false),  // 2: f13 SMART->TA
                FlipWait(),                                // 3
                ReturnRow(taTag),                          // 4
                HandoffWait(),                             // 5
                GateJump(8),                   // 6: suicide gate (bank 200) -> attack
                LoopJump(2),                               // 7: normal cycle
                AttackRow(hatchTag),           // 8
                };
            }
            // owner spec 2026-11-21 09:30 (pin-bump run 2): SE return-circle
            // and pressed-cell points — 3-T2 stages on the SE side of the
            // return circle, presses nose-on the hatchery rim one frame
            // before the bump, and 1-T3 walks into the pressed cell.
            var seCircleX = 0f;
            var seCircleY = 0f;
            var sePressedX = 0f;
            var sePressedY = 0f;
            if (UseOpeningPinBump)
            {
                seCircleX = hatchery.Position.X + ReturnThruStandOffset * 0.7071f;
                seCircleY = hatchery.Position.Y - ReturnThruStandOffset * 0.7071f;
                sePressedX = hatchery.Position.X + 2.875f * 0.7071f;   // hatchery r 2.5 + worker r 0.375
                sePressedY = hatchery.Position.Y - 2.875f * 0.7071f;
            }
            List<WorkerInstruction> w3Book;
            if (UseT2NwWalkTest)
            {
                // owner spec 2026-11-22 08:46 ("instead of T2 NW mineral
                // walking we need T2 to aim NW just enough that it misses the
                // corridor of T1... at frame 107 we want T2 to be a drone's
                // width west of T1, for T1 to reach TB asap"). The NW-mineral
                // walk is replaced by a plain MOVE sidestep: the champion
                // opening (west staging -> f24 SMART TB, engine owns the TB
                // cycle) plus a MOVE fired at f98 to the point one drone
                // width (0.75u = 2 x 0.375 radius) WEST of 2-T1's measured
                // f107 corridor position, so T2 parks clear of the head-on
                // pass (T2 northbound vs T1 southbound meet ~f105-110,
                // tealtbstand1: closest approach 0.66-0.69u, both bent).
                // Sidestep point source: t2nwwalk2 telemetry (champion W2) —
                // T1 f107 = (127.884,20.386) -> (127.13,20.39). T2 f100 =
                // (128.212,19.367), 1.7u NW of the point, ~9 frames of
                // cruise from an f98 fire -> parked ~f107-108. The f110
                // SMART Return (non-queued) recalls T2 after T1 has passed.
                // Terminal book.
                w3Book = new List<WorkerInstruction>
                {
                    MoveRow(W3StartX, W3StartY, 0),            // 0: champion west staging
                    MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                    GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB, engine owns the TB cycle after
                    MoveRow(127.13f, 20.39f, 98),              // 3: f98 MOVE sidestep -> 0.75u west of T1's f107 corridor position
                    ReturnRow(tbTag, 110),                     // 4: f110 SMART Return -> our hatchery
                };
                w3Book[4].Queue = false;   // non-queued: the return recalls T2 after the pass
            }
            else if (UseT2WestHoldTest)
            {
                // owner spec 2026-11-21 10:59 TEST 1: 3-T2 keeps its first
                // move (west staging) and does NOT change to try for TB —
                // does 2-T1 still flip TA at f69? Terminal single-row book;
                // the f0-7 crawl is row-0-driven so the f8 clip geometry is
                // identical to the champion opening.
                w3Book = new List<WorkerInstruction>
                {
                    MoveRow(W3StartX, W3StartY, 0),   // 0: west staging only — no TB leg
                };
            }
            else if (UseT3EastBumpTest)
            {
                // owner spec 2026-11-21 10:59: 3-T2 parks WEST AND A LITTLE
                // NORTH of its start — on 1-T3's east mineral-walk lane,
                // NW of it, so the walk->move manifest kicks 1-T3 south
                // toward TB (and 3-T2's cell still clips 2-T1's f8 manifest
                // for the TA f69). Terminal single-row bumper book.
                w3Book = new List<WorkerInstruction>
                {
                    MoveRow(w3.Position.X - 0.6f, w3.Position.Y + 0.3f, 0),  // 0: bumper park, W+aN of start
                };
            }
            else if (UseTealTbStandTest)
            {
                // owner spec 2026-11-21 14:39 TEST 1: 3-T2's FIRST TB return
                // is delayed to ~f100 (rf21 off the TB flip f79) — it keeps
                // harvesting TB until then, and its SMART-Return walk north
                // passes THROUGH 2-T1 standing at TB+0.75E/+0.55N. Rest of
                // the book = the proven JIT TB/TA alternate tail.
                w3Book = AppendPatternTail(
                    new List<WorkerInstruction>
                    {
                        MoveRow(W3StartX, W3StartY, 0),            // 0
                        MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                        GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                    },
                    2, tbTag, tb, taTag, ta, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    firstReturnDelay: 21);   // SMART Return ~f100 so the return leg meets 2-T1 head-on
            }
            else if (UseOpeningPinBump)
            {
                // owner spec 2026-11-21 09:30 (pin-bump run 2): 3-T2 moves to
                // the SE side of the hatchery return circle, then ONE FRAME
                // BEFORE THE BUMP gets a move INTO the hatchery (an
                // in-footprint point — the engine presses it nose-on the rim,
                // the Nov-19 press mechanism) so 1-T3's bump squeezes it
                // against the building instead of sliding it. Contact frames
                // are run-1 estimates (1-T3 4.14u walk ~f45 +/-4, walking
                // manifest lag ~1f): hatchery move rf44, SMART TB rf46 —
                // exact contact measured from this run, retimed next.
                w3Book = AppendPatternTail(
                    new List<WorkerInstruction>
                    {
                        MoveRow(seCircleX, seCircleY, 0),                    // 0: SE side of the return circle
                        MoveRow(hatchery.Position.X, hatchery.Position.Y, 44), // 1: move INTO the hatchery — press, one frame before the bump
                        GatherRow(tbTag, 46, noCondition: false),            // 2: SMART TB at the bump
                    },
                    2, tbTag, tb, taTag, ta, hatchTag, hatchery.Position.X, hatchery.Position.Y);
            }
            else if (UseT1ReturnChainTest)
            {
                // owner spec 2026-11-22 12:22: after 3-T2 flips TB, MINERAL
                // WALK to BB instead of the SMART Return — T2 leaves the
                // return corridor entirely (taps BB's cargo back on its own,
                // then mines BB), so it can no longer meet 2-T1 head-on on
                // the TB leg. Terminal book — the engine owns BB after the
                // walk lands. PLACED BEFORE UseReturnMoveThru: that toggle
                // is ON in the Pattern JIT build and would otherwise shadow
                // this test (t1chain1: W3 booked the corridor book, not this).
                if (Settings.T2LineMode > 0)
                {
                    // owner spec 2026-11-22 22:04: apply the T1->TB lessons to
                    // 3-T2's TB->TA switch (minus the T3 kick). All three
                    // points ON the return circle (reachable stand — no +0.528
                    // move-thru in pass 1): mode 1 = the currently calculated
                    // JIT TA/TB return point (JitPairReturnPoint(ta,tb) + the
                    // 0.30 TB bias, at 3.125); mode 2 = the bearing through
                    // TB's speed-mining SmReturnPoint; mode 3 = the midpoint
                    // of both bearings — modes 2/3 re-projected to 3.125.
                    // Then QUEUED SMART Return (chains at move completion, the
                    // champion lesson) and QUEUED SMART TA (chains at deposit
                    // completion). METRIC: T2 first TA pickup.
                    var lnRadius = Settings.T2LineDeep ? ReturnThruStandOffset - 0.528f
                        : (Settings.T2LineRadius > 0 ? Settings.T2LineRadius : ReturnThruStandOffset);
                    var (lnJx, lnJy) = JitPairReturnPoint(ta, tb, hatchery.Position.X, hatchery.Position.Y, lnRadius);
                    var lnBdx = tb.Position.X - lnJx;
                    var lnBdy = tb.Position.Y - lnJy;
                    var lnBlen = Math.Sqrt(lnBdx * lnBdx + lnBdy * lnBdy);
                    lnJx += (float)(lnBdx / lnBlen * 0.30);
                    lnJy += (float)(lnBdy / lnBlen * 0.30);
                    float lnPx, lnPy;
                    if (Settings.T2LineMode == 1)
                    {
                        lnPx = lnJx;
                        lnPy = lnJy;   // JIT point is already at the stand radius by construction
                    }
                    else
                    {
                        var sx = tb.SmReturnPoint.X;
                        var sy = tb.SmReturnPoint.Y;
                        if (Settings.T2LineMode == 3)
                        {
                            sx = (lnJx + sx) / 2f;
                            sy = (lnJy + sy) / 2f;
                        }
                        var sdx = sx - hatchery.Position.X;
                        var sdy = sy - hatchery.Position.Y;
                        var slen = Math.Sqrt(sdx * sdx + sdy * sdy);
                        lnPx = (float)(hatchery.Position.X + sdx / slen * lnRadius);
                        lnPy = (float)(hatchery.Position.Y + sdy / slen * lnRadius);
                    }
                    var t2LineBook = new List<WorkerInstruction>
                    {
                        MoveRow(W3StartX, W3StartY, 0),            // 0
                        MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                        GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                        FlipWait(),                                // 3: TB pickup edge
                        MoveRow(lnPx, lnPy, 0),                    // 4: MOVE -> circle point, fires on the flip edge
                    };
                    var t2LineRet = ReturnRow(tbTag);          // 5: SMART Return — QUEUED (chains at move completion) unless --t2retframe
                    if (Settings.T2LineRetFrame >= 0 || Settings.T2LineDeep)
                    {
                        // NON-QUEUED at the absolute frame (default f110 when deep:
                        // a queued return behind an UNREACHABLE deep point never
                        // fires — Nov-22 fact). Brake cost vs the queued chain.
                        t2LineRet.RequireFrame = Settings.T2LineRetFrame >= 0 ? Settings.T2LineRetFrame : 110;
                        t2LineRet.Queue = false;
                    }
                    t2LineBook.Add(t2LineRet);
                    var t2Ta = GatherRow(taTag, -1, noCondition: true);  // 6: QUEUED SMART TA — chains at deposit completion
                    t2Ta.Queue = true;
                    t2LineBook.Add(t2Ta);
                    w3Book = t2LineBook;
                    Console.WriteLine($"[T2LINE] mode={Settings.T2LineMode} point=({lnPx:F2},{lnPy:F2}) r={lnRadius:F3} ret={(t2LineRet.Queue ? "queued" : $"f{t2LineRet.RequireFrame}")} jit=({lnJx:F2},{lnJy:F2}) smh=({tb.SmReturnPoint.X:F2},{tb.SmReturnPoint.Y:F2})");
                }
                else
                {
                    // owner spec 2026-11-22 21:10: T2 goes back to NORMAL
                    // mining — the SMART Return (deposit, then the engine's
                    // steady state owns the cycle) replaces the 12:22
                    // SMART-walk->BB experiment. Terminal book.
                    w3Book = new List<WorkerInstruction>
                    {
                    MoveRow(W3StartX, W3StartY, 0),            // 0
                    MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                    GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                    FlipWait(),                                // 3: TB pickup edge
                    ReturnRow(tbTag),                          // 4: SMART Return -> normal mining (engine owns the cycle after)
                    };
                }
            }
            else if (UseReturnMoveThru && UseStayPairUpSwap)
            {
                // owner spec 2026-11-27 12:52 + 14:39: 3-T2 is the TB
                // INCUMBENT of the stay pair-up (6-S2 joins it after one SB
                // set) — it keeps TB forever on the same park-and-pounce
                // loop shape as its partner (no wandering, no conflicting
                // commands, the send gate releases the pounce SMART <=13f
                // before the partner's flip).
                (float X, float Y)? tbCorridor = null;
                if (UseTeamCorridor) { tbCorridor = TeamCorridorPoint(tb, ta, hatchery.Position.X, hatchery.Position.Y); }
                w3Book = new List<WorkerInstruction>
                {
                    MoveRow(W3StartX, W3StartY, 0),            // 0
                    MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                    GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                };
                AppendPairHomeTail(w3Book, 2, tbTag, tb, tbCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w6.UnitTag, pinBurst: true);   // owner 2026-11-29 08:03: cross gate = w6 (6-S2), the TB share partner; 10:22: T2 pins & bursts S2 off TB
            }
            else if (UseReturnMoveThru)
            {
                w3Book = AppendPatternTail(
                    new List<WorkerInstruction>
                    {
                        MoveRow(W3StartX, W3StartY, 0),            // 0
                        MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                        GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                    },
                    2, tbTag, tb, taTag, ta, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    returnLeadFrames: Settings.ReturnMoveLeadFrames,
                    returnSmartDelay: Settings.ReturnSmartDelayFrames,
                    swapToAltAfterSets: Role2ASwapAfterThirdSet && !Role2StaysOnB ? 3 : -1,
                    stageAfterSets: Role2StaysOnB ? 2 : -1);   // owner 23:36: 3-T2 trades to TA after role 1 takes TB; owner 2026-11-24 09:06 Test 2: T/S/B role 2 STAYS on B; owner 2026-11-24 16:25: stage on role 1's 32 harvest frames
            }
            else
            {
                w3Book = new List<WorkerInstruction>
                {
                MoveRow(W3StartX, W3StartY, 0),            // 0
                MoveRow(W3RepositionX, W3RepositionY, 8),  // 1
                GatherRow(tbTag, 24, noCondition: false),  // 2: f24 SMART->TB
                FlipWait(),                                // 3
                ReturnRow(tbTag),                          // 4
                HandoffWait(),                             // 5
                GateJump(8),                   // 6: bank-200 suicide gate
                LoopJump(2),                               // 7
                AttackRow(hatchTag),           // 8
                };
            }
            var w1Book = new List<WorkerInstruction>
            {
                MoveRow(waitX, waitY, 9),                  // 0: f9 move to the TA wait point
                GateWait(w2.UnitTag),                      // 1: stand until W2 flips TA
                GatherRow(taTag, -1, noCondition: true),   // 2: takeover SMART (one shot)
                // After the takeover SMART the ENGINE owns the steady
                // gather->return->resume cycle on TA — no flip waits, no
                // return rows, no handoff waits (runs 20261117062849 /
                // 20261117070620 / 20261117072134: every book-driven cycle
                // re-issue fizzled eventually and parked the worker). W2/W3's
                // rf13 choreography cycles stay book-driven — they are the
                // proven heart of this test.
                // owner spec 2026-11-19: the Pattern A / JIT copies supersede
                // the engine handoff with a book-driven return move-thru
                // cycle on TA (JIT alternates TB).
            };
            if (UseT3EastBumpTest)
            {
                // owner spec 2026-11-21 10:59: 1-T3 takes over the EAST
                // mineral walk (SMART BB f0, the walk lane along the rim),
                // switches to a move at TB +0.8E/0.55N (~f24 — the pass
                // frame at the bumper is crawl-speed-dependent, measured
                // from this run), then SMART TB. Terminal: the engine owns
                // the cycle after the first pickup. Metric: can 1-T3 flip
                // TB faster than 3-T2's champion f79?
                w1Book = new List<WorkerInstruction>
                {
                    GatherRow(bbTag, 0, noCondition: false),             // 0: f0 SMART walk->BB (east mineral walk)
                    MoveRow(tb.Position.X + 0.8f, tb.Position.Y + 0.55f, 24), // 1: switch to a move at TB+0.8E/0.55N
                    GatherRow(tbTag, 26, noCondition: false),            // 2: SMART TB
                };
            }
            else if (UseOpeningPinBump)
            {
                // owner spec 2026-11-21 09:30: 1-T3 walks INTO the pressed
                // 3-T2 (SE rim cell) once 2-T1 has cleared the rim lane.
                // Terminal book — no press, no SMART (owner 13:17).
                w1Book = new List<WorkerInstruction>
                {
                    MoveRow(sePressedX, sePressedY, 9),                    // 0: f9 walk into the pressed 3-T2
                };
            }
            else if (JitFirstReturnBump)
            {
                // owner spec 2026-11-20 19:16 + 19:42 (placement-by-blocked-
                // path): the jitplant2 burst pushed the workers the WRONG way
                // (2-T1 west into a J-hook, 1-T3 up the return corridor) because
                // 1-T3 froze 0.02u NE of 2-T1's cell — a worker in a collision
                // pushes away along its facing, and 1-T3's facing had the open
                // corridor behind it. The fix: 1-T3 must end with its NOSE ON
                // THE MINERAL and no place to go, between 2-T1 and TA, so the
                // separation force sends 2-T1 north onto the return line.
                // Mechanism (owner 19:42): stack 1-T3 on 2-T1, then give it a
                // move 0.25u PAST the stand toward TA's center — an
                // unreachable, in-footprint point — and the engine walks 1-T3
                // into the closest legal cell, nose pressed on the face: the
                // same behavior as the Nov-19 move-thru 0.1-off-the-hexagon-
                // corner presses. No explicit stop row — the engine halt at
                // the press does the freezing (jitplant1's natural freeze beat
                // jitplant2's explicit stop by 2-3 frames). END OF 1-T3's
                // BOOK for this test (terminal book, nothing re-commands it).
                // No SMART for 1-T3 at any point (owner 13:17).
                // 2-T1's first steps at the flip are UNASSUMED: a carrying
                // worker turns the cheapest way to face the return point
                // (counter-clockwise from this stand per owner 19:42,
                // possibly clockwise in mirrored spots like Y1) — may start
                // NE; the telemetry decides (jitplant2 started WEST).
                // owner sweep 2026-11-20 20:27-20:38 (results in Worker Mining
                // Knowledge.md): the lateral press offset has a clear optimum
                // at -0.20 WEST — 2-T1 within 0.07u of the JIT point at f93
                // (0/-0.10/-0.15 -> f94, +0.10/+0.20/-0.30 -> f95). Champion
                // = -0.20.
                const float JitPressLateralOffset = -0.16f; // owner 22:17 fine sweep for a 92 arrival
                var standX = ta.Position.X + JitT1TaStandDx;
                var standY = ta.Position.Y + JitT1TaStandDy;
                var pdx = ta.Position.X - standX;
                var pdy = ta.Position.Y - standY;
                var plen = Math.Sqrt(pdx * pdx + pdy * pdy);
                var pressX = (float)(standX + pdx / plen * 0.25 - pdy / plen * JitPressLateralOffset);
                var pressY = (float)(standY + pdy / plen * 0.25 + pdx / plen * JitPressLateralOffset);
                w1Book[1] = MoveRow(standX, standY, 27);   // 1: f27 stack 1-T3 onto 2-T1's exact flip stand
                w1Book[2] = MoveRow(pressX, pressY, 31);   // 2: f31 press move 0.25u toward TA center — engine halts 1-T3 nose-on-mineral
                // owner spec 2026-11-20 20:51: sweep the SMART later (f80, f82…)
                // so 1-T3 mines 2-3 frames later but 2-T1 keeps its launch
                // kick (jitchamp1 proved a pre-manifest SMART anchors 1-T3
                // and kills the kick — 2-T1 arrived f105 vs champion f97).
                // PositionTolerance = 0 is REQUIRED: the press cell is within
                // 0.25u of the harvest point, so the default tolerance would
                // let the same-frame row chain fire this SMART early.
                var takeoverRow = GatherRow(taTag, 80, noCondition: false); // 3: f80 SMART TA — sweep winner: kick preserved, earliest safe frame
                takeoverRow.PositionTolerance = 0f;
                w1Book.Add(takeoverRow);
            }
            else if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 1-T3 keeps the
                // champion opening (f9 TA SMH walk, f64 SMART = flip-5, rf13
                // re-gather); the LOOP becomes park-and-pounce on TA,
                // coordinating with 2-T1 via the send gate (the harvest-thru
                // loop bounced T3 to the freed SB twice in pjitstay8/9).
                w1Book[0] = MoveRow(ta.SmHarvestPoint.X, ta.SmHarvestPoint.Y, 9);   // 0: f9 walk to TA SMH stand
                w1Book[1] = GatherRow(taTag, 64, noCondition: false);              // 1: f64 SMART = TA flip f69 - 5
                w1Book.RemoveAt(2);                                                // old at-flip one-shot takeover SMART
                w1Book.Add(GatherRow(taTag, 13, noCondition: false));  // 2: per-cycle re-gather, rf13 like W2's loop row
                (float X, float Y)? taCorridor = null;
                if (UseTeamCorridor)
                {
                    taCorridor = TeamCorridorPoint(ta, tb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendPairHomeTail(w1Book, w1Book.Count - 1, taTag, ta, taCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w2.UnitTag, pinBurst: true);   // owner 2026-11-29 08:03: cross gate = w2 (2-T1), the TA share partner
                // pjitstay43 regression fix (owner spec 2026-11-29 19:19 cascade treatment applied to TA):
                // T3 (pinner) parks on T1's exact TA stand through T1's flip+manifest and jammed T1's exit ~30f
                // (T1 deposit 541 vs 507), starving T3's send gate -> wait-nudges gave T3 an unserved gather ->
                // engine re-pathed T3 to TB (673P@TB wander). pinBurst=true stacks the pinner on the stand so the
                // explosion launches T1 instead of jamming — mirrors the SA pin&burst cascade treatment.
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-23 17:40: stop bump reverted — 1-T3 is
                // back to the plain second TA miner (v1, rf13 cycle).
                // owner spec 2026-11-19: Pattern A second TA miner (JIT
                // alternates TB) with the return move-thru cycle.
                // Run 202611190847 (Pattern A SE): looping back to the
                // NoCondition takeover gather deadlocked 1-T3 after its 2nd
                // pickup — that gather fires in the same frame-chain as the
                // LoopJump arrival (the deposit-edge frame), the executor's
                // cargoHandedOff pass lets the FlipWait consume the deposit
                // edge meant for the HandoffWait, the return SMART fizzles
                // (worker not carrying), and the book parks at the
                // HandoffWait forever. The loop target must be a
                // FRAME-GATED gather (like W2's rf13 loop row) so the
                // deposit edge is stale before the chain reaches the
                // FlipWait.
                // owner spec 2026-11-23 22:34: "a waiting worker should be in
                // position for a flip" — 1-T3 takes the pre-position shape the
                // other three role-3 workers already run (owner spec
                // 2026-11-18 09:12): walk to the TA SMH stand early, SMART at
                // TA flip-5. The old f9 wait-point (0.4u short of the SMH)
                // + GateWait + at-flip one-shot SMART picked up at f80 — 11f
                // after 2-T1's f69 flip — the SMART from 0.4u out costs the
                // whole approach. Only this branch's opening rows change; the
                // JitFirstReturnBump / pin-bump / plain books are untouched.
                w1Book[0] = MoveRow(ta.SmHarvestPoint.X, ta.SmHarvestPoint.Y, 9);   // 0: f9 walk to TA SMH stand
                w1Book[1] = GatherRow(taTag, 64, noCondition: false);              // 1: f64 SMART = TA flip f69 - 5
                w1Book.RemoveAt(2);                                                // old at-flip one-shot takeover SMART
                w1Book.Add(GatherRow(taTag, 13, noCondition: false));  // 2: per-cycle re-gather, rf13 like W2's loop row
                AppendPatternTail(w1Book, w1Book.Count - 1, taTag, ta, tbTag, tb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
            }
            else
            {
                w1Book.Add(BankGateWait());                // 3: hold until bank 200
                w1Book.Add(AttackRow(hatchTag));           // 4
            }
            // owner spec 2026-11-28 06:27 (stay-f166): "4-S3 Mineral Walk to
            // BB. Have S1 pin and Burst S3 off the Hatchery so that S3 can
            // mine SA asap" — the burst frame is where S3's BB-walk ray
            // crosses S1's pin ray (the f0 2W/1N move). 2D line intersection,
            // cruise model for the frame (the W8 contact convention:
            // distance along the walk / DroneCruisePerFrame).
            // 11:43: --s3burst=N overrides the computed frame for the sweep
            // (SA's first harvest ran 5 frames behind the other A minerals).
            // 12:05: --s3walkba walks S3 toward BA instead of BB — a
            // different starting angle for the burst turn onto SA.
            var s3WalkMineral = Settings.S3WalkToBa ? ba : bb;
            var s3WalkTag = Settings.S3WalkToBa ? baTag : bbTag;
            var s3BurstFrame = Settings.S3BurstMoveFrameOverride;
            if (UseS1PinS3BbLaunch && s3BurstFrame < 0)
            {
                if (!snapshot.SelfUnits.TryGetValue(w4.UnitTag, out var w4Unit) || w4Unit.Position == null)
                {
                    LogPending(frame, "W4 (4-S3) live position not observed yet");
                    return;
                }
                var s3WalkDx = s3WalkMineral.HarvestPoint.X - w4Unit.Position.X;
                var s3WalkDy = s3WalkMineral.HarvestPoint.Y - w4Unit.Position.Y;
                var s3WalkLen = Math.Sqrt(s3WalkDx * s3WalkDx + s3WalkDy * s3WalkDy);
                var s1PinDx = s1StartX - w5Unit.Position.X;
                var s1PinDy = s1StartY - w5Unit.Position.Y;
                var crossDenom = s3WalkDx * s1PinDy - s3WalkDy * s1PinDx;
                if (s3WalkLen <= 0.001 || Math.Abs(crossDenom) < 1e-4)
                {
                    LogPending(frame, "S3 burst geometry degenerate (BB walk or S1 pin line)");
                    return;
                }
                var seatDx = w5Unit.Position.X - w4Unit.Position.X;
                var seatDy = w5Unit.Position.Y - w4Unit.Position.Y;
                var crossU = (seatDx * s1PinDy - seatDy * s1PinDx) / crossDenom;
                if (crossU < 0 || crossU > 1)
                {
                    LogPending(frame, $"S3 burst crossing off the BB walk segment (u={crossU:F3})");
                    return;
                }
                // 2026-11-28 11:43 sweep winner, baked in 11-29 06:57:
                // crossing + 2 frames of S1 closing time (f6 computed + 2 =
                // f8 on the SE seed-3 spawn) — the deeper overlap gives S3
                // the full 0.175u cruise-step kick the other A teams get;
                // the bare-crossing kick is a weak 0.067u. 71P/117P.
                s3BurstFrame = Math.Max(1, (int)Math.Round(crossU * s3WalkLen / DroneCruisePerFrame) + 2);
            }
            var w4Book = new List<WorkerInstruction>
            {
                // owner spec 2026-11-18 09:12: 4-S3 walks TO SA's SMH stand
                // (it has time to position), stands and waits, and SMARTs
                // ~5 frames before the role-1 flip (SA f71 -> f66) so it is
                // the instant second harvester (supersedes the 18:19 park
                // point + f32 SMART).
                MoveRow(sa.SmHarvestPoint.X, sa.SmHarvestPoint.Y, 15),  // 0: f15 walk to SA SMH stand
                GatherRow(saTag, 66, noCondition: false),              // 1: f66 SMART = SA flip f71 - 5
            };
            if (UseS1PinS3BbLaunch)
            {
                // owner spec 2026-11-28 06:27: the BB launch + S1 pin/burst
                // opener supersedes the f15-stand / f66-SMART opening. S3
                // phases east on the BB walk (harvest order = collision-free),
                // the burst-frame MOVE to SA's move-thru point re-enables
                // collision at the S1 crossing — the overlap separation kicks
                // S3 south off the hatchery toward SA and presses S1 north
                // onto the rim (the pin). Then the arrival-gated SMART: the
                // send gate passes because SA is FREE that early — S3 takes
                // the first-miner seat and S1's f17 SMART is held to S3's
                // 32nd harvest frame (the park-pounce coordination).
                w4Book.Clear();
                w4Book.Add(GatherRow(s3WalkTag, 0, noCondition: false));      // 0: f0 mineral walk -> BB (BA under --s3walkba)
                w4Book.Add(MoveRow(s1ThruX, s1ThruY, s3BurstFrame));          // 1: burst move at the S1 crossing -> SA move-thru
                var s3LaunchGather = GatherRow(saTag, -1, noCondition: false); // 2: arrival-gated, send-gated SMART SA
                // paswap5/6 tolerance lesson: 0.75 covers the idle-short
                // standoff and arms the send-gate self-heal. 11:43: sweepable
                // via --s3smarttol — larger fires the SMART mid-approach at
                // cruise instead of after the burst move's decel.
                s3LaunchGather.PositionTolerance = Settings.S3SmartArrivalTolerance;
                w4Book.Add(s3LaunchGather);
            }
            if (JitFirstReturnBump && UseJitRole3PressPin)
            {
                // owner spec 2026-11-24 17:58: 4-S3 learns 1-T3's champion
                // press-pin (supersedes the 06:15 stop-bump cells on SE JIT).
                // 5-S1 flips SA f71 (jitbase.log WPOS edge) -> stack f29,
                // press f33, SMART f82.
                w4Book[0] = MoveRow(sa.Position.X + Role3SaStandDx, sa.Position.Y + Role3SaStandDy, 15);      // 0: exact measured stand, nose on SA (owner 11:36)
                w4Book.RemoveAt(1);                                     // drop the initializer's pre-pin rf66 loop gather — a pre-manifest SMART anchors role 3 and kills the kick (f80 lesson)
                AppendJitPinCells(w4Book, sa, saTag, JitS1SaStandDx, JitS1SaStandDy, JitS1SaFlipFrame);
            }
            else if (JitFirstReturnBump)
            {
                // owner spec 2026-11-20 06:15 (JIT first-return stop bump):
                // same shape as the 1-T3 opening — park at 5-S1's SA stand,
                // bump 5-S1's live position the frame its SA pickup edge
                // fires, SMART SA the next frame. The f66 pre-flip SMART is
                // superseded (the owner accepts the one-frame harvest loss
                // for the return-speed gain).
                w4Book[1] = PickupAtTargetWait(w5.UnitTag, saTag);      // 1: until 5-S1's SA pickup edge
                w4Book[0] = MoveRow(sa.Position.X + Role3SaStandDx, sa.Position.Y + Role3SaStandDy, 15);      // 0: exact measured stand, nose on SA (owner 11:36)
                w4Book.Add(BumpMoveRow(0));                             // 2: role 3 plants itself the flip frame
                w4Book.Add(PostBumpGatherRow(saTag));                   // 3: harvest SMART, the frame AFTER the bump
                w4Book.Add(GatherRow(saTag, 66, noCondition: false));   // 4: per-cycle re-gather, rf66 (the proven loop delay)
            }
            if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 4-S3 keeps the
                // opening (f15 walk to SA's SMH stand, f66 SMART = flip-5);
                // the LOOP becomes park-and-pounce on SA, coordinating with
                // 5-S1 via the send gate. With the 2026-11-28 06:27 BB
                // launch the opening is 3 rows (walk / burst move / SMART),
                // so the loop gather index moves 1 -> 2.
                (float X, float Y)? saCorridor = null;
                if (UseTeamCorridor)
                {
                    saCorridor = TeamCorridorPoint(sa, sb, hatchery.Position.X, hatchery.Position.Y);
                }
                if (UseS3SbCascade)
                {
                    // owner spec 2026-11-29 19:19: the 200-bank cascade —
                    // cycles 1-2 and 4+ are the unchanged park-and-pounce SA
                    // loop; cycle 3 (the f281 flip) detours onto SB's stand.
                    AppendStayS3SbCascadeTail(w4Book, saTag, sa, saCorridor, sbTag, sb, hatchTag, hatchery.Position.X, hatchery.Position.Y, w5.UnitTag);
                }
                else
                {
                    AppendPairHomeTail(w4Book, UseS1PinS3BbLaunch ? 2 : 1, saTag, sa, saCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w5.UnitTag);   // owner 2026-11-29 08:03: cross gate = w5 (5-S1), the SA share partner
                }
            }
            else if (UseReturnMoveThru && !(JitFirstReturnBump && UseJitRole3PressPin))
            {
                // owner spec 2026-11-19: Pattern A second A miner on SA
                // (JIT alternates SB) with the return move-thru cycle.
                if (Role3BurstSwap)
                {
                    // owner spec 2026-11-23 06:55: 4-S3 swaps to SB after its
                    // first SA cargo return (press + kick, same shape as the
                    // 1-T3 tail above).
                    AppendCycle(w4Book, saTag, sa, hatchery.Position.X, hatchery.Position.Y);
                    AppendRole3BurstSwapTail(w4Book, sbTag, sb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
                }
                else
                {
                    AppendPatternTail(w4Book, JitFirstReturnBump ? 4 : 1, saTag, sa, sbTag, sb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
                }
            }
            else if (!(JitFirstReturnBump && UseJitRole3PressPin))
            {
                w4Book.Add(BankGateWait());                // 2: hold until bank 200
                w4Book.Add(AttackRow(hatchTag));           // 3
            }
            // owner spec 2026-11-17 10:09 "test frame 8 to 5": the 5-S1
            // move-thru frame under test. The SMART keeps W2's +6
            // move->smart gap (f7->f13 on the TA book).
            // owner spec 2026-11-28 06:28 ("S3 mines first") + 08:20 ("S1 is
            // getting stuck at the Hatchery... move to S3 position and wait
            // for a harvest frame"): under the BB launch S1 does the pin
            // grind, then at f28 — past S3's burst move (f6-20, ability 16,
            // a collision path) and arrival claim (~f20) — moves to S3's
            // position at the SA face and waits there (~f45 on) for the
            // harvest-frame release. Two traps behind this shape
            // (pjitstay22/23): a Gather fires on frame OR position, so a
            // plain rf delay cannot hold it (position gate fired f23 under
            // rf=28) — the opening SMART carries an absolute RequireFrame
            // floor; and claim order is not pickup order — a face-parked
            // S1's Smart engages instantly and outraces a walking-in S3
            // (pjitstay23: S3 Smart f25, S1 Smart f28 -> S1 79P, S3 125P),
            // which is why S1's face move waits for f28. The send gate
            // (active = stationary-at-footprint-with-gather-order) then
            // holds S1's pounce to S3's 32nd harvest frame.
            var s1SmartFrame = UseS1PinS3BbLaunch ? 36 : 17;
            var w5SaSmart = GatherRow(saTag, s1SmartFrame, noCondition: false);
            if (UseS1PinS3BbLaunch)
            {
                w5SaSmart.RequireFrame = s1SmartFrame;
            }
            var w5Book = new List<WorkerInstruction>
            {
                MoveRow(s1StartX, s1StartY, 0),            // 0: f0 starting line 0.5S/3W (06:27: the 2W/1N pin under the BB launch)
                UseS1PinS3BbLaunch
                    ? MoveRow(s1ThruX, s1ThruY, 28)        // 1: 08:20 f28 move to S3's SA-face wait point
                    : MoveRow(s1ThruX, s1ThruY, S3ContactFrame), // 1: move-thru to SA SMH, on the contact frame
                w5SaSmart,                                 // 2: SMART = onset-1 (sweep r1 winner, probe 0838); 06:28: f36 floor under the BB launch so S3 claims SA first
            };
            if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 5-S1 keeps the
                // opening (f0 start line, contact-frame move-thru, onset-1
                // SMART); the LOOP becomes park-and-pounce on SA,
                // coordinating with 4-S3 via the send gate.
                (float X, float Y)? saCorridor = null;
                if (UseTeamCorridor)
                {
                    saCorridor = TeamCorridorPoint(sa, sb, hatchery.Position.X, hatchery.Position.Y);
                }
                // owner spec 2026-11-29 08:03: the cross gate partner is the
                // worker ON S1's mineral — w4 (4-S3) shares SA. (The 21:19
                // w6/S2 gate never fired in steady state: S2 is never
                // carrying during S1's outbound legs, and S2 never harvests
                // SA, so neither the carrying nor the predictive branch could
                // hold.)
                AppendPairHomeTail(w5Book, 2, saTag, sa, saCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w4.UnitTag, pinBurst: UseS3SbCascade, pinBurstDx: UseS3SbCascade ? -0.25f : 0f);   // 2026-11-29 19:19: cascade on — S1 stacks the SA stand and bursts every S3 flip; 19:58: "S1 should be a little West" — 0.25u west bias keeps stack contact while tilting the burst east (run 44's dead-center stack burst S3 west; run 45's 0.5u offset lost contact entirely — no stack, no burst)
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A SA miner (JIT alternates
                // SB) with the return move-thru cycle.
                AppendPatternTail(w5Book, 2, saTag, sa, sbTag, sb, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    freezeFrame: Role3BurstSwap ? 126 : -1,      // owner 16:08: terminal STOP at f126 (burst build only)
                    swapToAltAfterSets: Role1SecondSetBSwap ? 2 : -1,
                    swapMineralWalkThru: true);   // owner 2026-11-24 05:33: mineral walk thru role 2; owner 23:03: 5-S1 swaps to SB after its second SA set
            }
            else
            {
                w5Book.Add(BankGateWait());                // 3: hold until bank 200
                w5Book.Add(AttackRow(hatchTag));           // 4
            }
            // owner spec 2026-11-18 08:30: 6-S2 (last un-choreographed seat)
            // move-thrus to the SMH-ray point 0.05 off SB's footprint on f0.
            // MEASUREMENT RUN: its SMART (and all move-thru workers' SMARTs)
            // is parked at f40 so the walk completes untouched — telemetry
            // then yields the exact frame each worker STOPS moving; the next
            // test subtracts frames from that stop frame and SMARTs before
            // the decel phase (owner: "the entire point of the Move thru is
            // issuing a smart before the worker starts decelerating").
            // owner spec 2026-11-19: move-thru targets the midpoint of SB's
            // diagonal surface (both spawns) — the SMART frame is expected
            // to improve from the straighter final approach.
            var (w6ThruX, w6ThruY) = DiagonalFacePoint(sb);
            var w6Book = new List<WorkerInstruction>
            {
                MoveRow(w6ThruX, w6ThruY, 0),              // 0: f0 move-thru to 0.05 off SB (SMH ray)
                GatherRow(sbTag, 16, noCondition: false),  // 1: SMART = onset-1 (sweep r1 winner, probe 0838)
            };
            if (UseReturnMoveThru && UseStayPairUpSwap)
            {
                // owner spec 2026-11-27 12:52: 6-S2 mines SB once, returns
                // cargo, then pairs with 3-T2 on TB forever (busy-mineral
                // coordination via the arrival-gated gather's send gate).
                (float X, float Y)? sbCorridor = null;
                (float X, float Y)? tbCorridor = null;
                if (UseTeamCorridor)
                {
                    sbCorridor = TeamCorridorPoint(sb, sa, hatchery.Position.X, hatchery.Position.Y);
                    tbCorridor = TeamCorridorPoint(tb, ta, hatchery.Position.X, hatchery.Position.Y);
                }
                (ulong Tag, int WalkFrame, int ReturnFrame)? s2NwWalk = null;
                if (UseS2NwWalkReturn)
                {
                    // owner spec 2026-11-27 15:17 + 21:19: f92 SMART mineral
                    // walk to NW TA, f100 non-queued SMART Return to our
                    // hatchery (21:19: "Give S2 Return Cargo command sooner
                    // f100" — was f102).
                    // NW TA = 180-deg rotation of SE TA about (76,76), nearest
                    // mineral within 3u. Resolved LIVE from the observation
                    // (the proven Y2NW pattern — pjitstay6-9 all resolved tag
                    // 8813805569). MAP DATA CANNOT source this: InitialMapData
                    // only populates the CURRENT spawn's OrderedMainMinerals
                    // (pjitstay10/11 MAP HANDOFF: far spawn's list count = 0,
                    // resolver found nothing, walk silently fell back to the
                    // plain leg). Unresolved -> null -> the plain return cycle
                    // runs; no invented fallback.
                    var s2TaX = 152f - ta.Position.X;
                    var s2TaY = 152f - ta.Position.Y;
                    MineralDto s2NwMineral = null;
                    var s2NwBestSq = 9f;   // 3u acceptance radius
                    foreach (var m in Globals.CurrentObservation?.Minerals?.Values ?? Enumerable.Empty<MineralDto>())
                    {
                        if (m?.Position == null)
                        {
                            continue;
                        }
                        var s2dx = m.Position.X - s2TaX;
                        var s2dy = m.Position.Y - s2TaY;
                        var s2dsq = s2dx * s2dx + s2dy * s2dy;
                        if (s2dsq < s2NwBestSq)
                        {
                            s2NwBestSq = s2dsq;
                            s2NwMineral = m;
                        }
                    }
                    Console.WriteLine($"[S2NW] walk target resolved: rotatedTA=({s2TaX:F2},{s2TaY:F2}) pos=({s2NwMineral?.Position.X ?? -1:F2},{s2NwMineral?.Position.Y ?? -1:F2}) tag={s2NwMineral?.UnitTag ?? 0UL} dist={(s2NwMineral == null ? -1f : Math.Sqrt(s2NwBestSq)):F2}");
                    if (s2NwMineral != null)
                    {
                        s2NwWalk = (s2NwMineral.UnitTag, 92, 100);
                    }
                }
                AppendStayPairUpTail(w6Book, sbTag, sb, sbCorridor, tbTag, tb, tbCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, s2NwWalk, w3.UnitTag, extraHomeCycles: 2, outboundCrossTag: w8.UnitTag);   // owner 21:19: cross gate = w3 (3-T2); 2026-11-29 15:20: S2 speed-mines SB TWICE before TB; 2026-11-29 17:19 "Have S2 Mine three times": THREE SB sets before TB; 2026-11-29 17:30: SB outbounds mineral walk thru the returning 8-B2
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A SB miner (JIT alternates
                // SA) with the return move-thru cycle.
                AppendPatternTail(w6Book, 1, sbTag, sb, saTag, sa, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    swapToAltAfterSets: Role2ASwapAfterThirdSet && !Role2StaysOnB ? 3 : -1,
                    stageAfterSets: Role2StaysOnB ? 2 : -1,   // owner 23:36: 6-S2 trades to SA after role 1 takes SB; owner 2026-11-24 09:06 Test 2: T/S/B role 2 STAYS on B; owner 2026-11-24 16:25: stage on role 1's 32 harvest frames
                    stageGateWorkerTag: w5.UnitTag);          // owner 2026-11-24 16:40: S2 waits for S1's flip at SB (f289), not the 32-frame count
            }
            else
            {
                w6Book.Add(BankGateWait());                // 2: hold until bank 200
                w6Book.Add(AttackRow(hatchTag));           // 3
            }
            // owner spec 2026-11-17 14:36: blue rotation — same frames and
            // angles as the 5-S1/4-S3 pattern. W8 walks to SA and repositions
            // 2u W / 2u S of contact; W7 starts N/slightly-E, move-thru to
            // BA SMH on the contact frame, SMART->BA.
            var w7Book = new List<WorkerInstruction>
            {
                MoveRow(w7StartX, w7StartY, 0),            // 0: f0 N/slightly-E starting line
                MoveRow(w7ThruX, w7ThruY, S3ContactFrame), // 1: move-thru to BA SMH
                GatherRow(baTag, 12, noCondition: false),  // 2: SMART = onset-1 (sweep r1 winner, probe 0838)
            };
            if (UseReturnMoveThru && UseStayPairUpSwap && UseB1BaCoordinate)
            {
                // owner spec 2026-11-27 15:38: "f106 Mineral Walk 7-B1 to BA,
                // then Coordinate with 11-B3 for BA" — first BA set returns
                // normally (deposit ~f100), then the f106 mineral walk SMART
                // to BA (ABSOLUTE RequireFrame floor — RelativeFrame on a
                // command row anchors to the deposit-edge Wait pass, manager
                // 2818/3114 law), then the park-and-pounce pair loop on BA:
                // every later re-engage parks orderless at the face and fires
                // ONE send-gated pounce held to the incumbent's (11-B3's)
                // 32nd harvest frame. pjitstay6's 7-B1 305P@SB bounce was the
                // harvest-thru loop's >15f unserved gather being re-pathed to
                // the freed SB; this loop has no post-release walk.
                (float X, float Y)? baCorridor = null;
                if (UseTeamCorridor)
                {
                    baCorridor = TeamCorridorPoint(ba, bb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendCycle(w7Book, baTag, ba, hatchery.Position.X, hatchery.Position.Y, baCorridor);   // the first BA set
                var b1Walk = GatherRow(baTag, 0, noCondition: false);   // mineral walk -> BA; the send gate IS the B3 coordination
                b1Walk.RequireFrame = 106;                              // f106 absolute
                w7Book.Add(b1Walk);
                // owner spec 2026-11-29 18:59: "F120 give B1 a Smart on the
                // mineral so that B3 moves thru" — the f106 walk resolves
                // into the harvest stand (collision solid) exactly as B3's
                // f115-flip cargo exit begins (pjitstay41: B3 crawls f124-130
                // at <0.06 u/f against B1 parked at (132.65,22.90)); a fresh
                // SMART on BA at f120 keeps B1 phased through the exit window.
                var b1Phase = GatherRow(baTag, 0, noCondition: false);
                b1Phase.RequireFrame = 120;                             // f120 absolute
                w7Book.Add(b1Phase);
                AppendPairHomeTail(w7Book, w7Book.Count - 1, baTag, ba, baCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w11.UnitTag, openingCrossTag: w8.UnitTag);   // owner 2026-11-29 08:03: cross gate = w11 (11-B3), the BA share partner; 17:30: deposit edges mineral walk thru the returning 8-B2 first
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A BA miner (JIT alternates
                // BB) with the return move-thru cycle.
                AppendPatternTail(w7Book, 2, baTag, ba, bbTag, bb, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    freezeFrame: Role3BurstSwap ? 126 : -1,      // owner 16:08: terminal STOP at f126 (burst build only)
                    swapToAltAfterSets: Role1SecondSetBSwap ? 2 : -1,
                    swapMineralWalkThru: true);   // owner 2026-11-24 05:33: mineral walk thru role 2; owner 23:03: 7-B1 swaps to BB after its second BA set
            }
            else
            {
                w7Book.Add(BankGateWait());                // 3: hold until bank 200
                w7Book.Add(AttackRow(hatchTag));           // 4
            }
            var w8Book = new List<WorkerInstruction>
            {
                GatherRow(saTag, 0, noCondition: false),               // 0: f0 SMART walk->SA
                MoveRow(w8MoveX, w8MoveY, S3ContactFrame),             // 1: contact-frame move 2W/2S
                MoveRow(w8ThruX, w8ThruY, S3ContactFrame + 6),         // 2: move-thru to BB SMH
                GatherRow(bbTag, 26, noCondition: false),  // 3: SMART = onset-1 (sweep r1 winner, probe 0838)
            };
            if (UseReturnMoveThru && UseStayPairUpSwap)
            {
                // owner spec 2026-11-27 12:52: 8-B2 mines BB once, returns
                // cargo, then pairs with 9-Y2 on YB forever (busy-mineral
                // coordination via the arrival-gated gather's send gate).
                (float X, float Y)? bbCorridor = null;
                (float X, float Y)? ybCorridor = null;
                if (UseTeamCorridor)
                {
                    bbCorridor = TeamCorridorPoint(bb, ba, hatchery.Position.X, hatchery.Position.Y);
                    ybCorridor = TeamCorridorPoint(yb, ya, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendStayPairUpTail(w8Book, bbTag, bb, bbCorridor, ybTag, yb, ybCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, crossPartnerTag: w9.UnitTag, pinBurst: true, extraHomeCycles: 1);   // owner 2026-11-29 08:03: cross gate = w9 (9-Y2), the YB share partner; 10:22: B2 pins & bursts Y2 off YB; 15:20: B2 speed-mines BB TWICE before YB
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A BB miner (JIT alternates
                // BA) with the return move-thru cycle.
                AppendPatternTail(w8Book, 3, bbTag, bb, baTag, ba, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    swapToAltAfterSets: Role2ASwapAfterThirdSet && !Role2StaysOnB ? 3 : -1,
                    stageAfterSets: Role2StaysOnB ? 2 : -1);   // owner 23:36: 8-B2 trades to BA after role 1 takes BB; owner 2026-11-24 09:06 Test 2: T/S/B role 2 STAYS on B; owner 2026-11-24 16:25: stage on role 1's 32 harvest frames
            }
            else
            {
                w8Book.Add(BankGateWait());                            // 4: hold until bank 200
                w8Book.Add(AttackRow(hatchTag));                       // 5
            }
            // owner spec 2026-11-17 16:49: W9 mines YB (N/slightly-E start
            // like 3-T2, then after the bump mine YB as soon as we can); W10
            // walks to BB, and after the bump mines YA as soon as possible.
            var w9Book = new List<WorkerInstruction>
            {
                MoveRow(w9StartX, w9StartY, 0),                            // 0: f0 N/slightly-E starting line
                MoveRow(w9ThruX, w9ThruY, YellowContactFrame),             // 1: move-thru to YB SMH
                GatherRow(ybTag, 28, noCondition: false),  // 2: SMART = onset-1 (sweep r1 winner, probe 0838)
            };
            if (UseReturnMoveThru && UseStayPairUpSwap)
            {
                // owner spec 2026-11-27 12:52 + 14:39: 9-Y2 is the YB
                // INCUMBENT of the stay pair-up (8-B2 joins it after one BB
                // set) — it keeps YB forever on the same park-and-pounce
                // loop shape as its partner.
                (float X, float Y)? ybCorridor = null;
                if (UseTeamCorridor) { ybCorridor = TeamCorridorPoint(yb, ya, hatchery.Position.X, hatchery.Position.Y); }
                AppendPairHomeTail(w9Book, 2, ybTag, yb, ybCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w8.UnitTag);   // owner 2026-11-29 08:03: cross gate = w8 (8-B2), the YB share partner
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A YB miner (JIT alternates
                // YA) with the return move-thru cycle.
                AppendPatternTail(w9Book, 2, ybTag, yb, yaTag, ya, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    swapToAltAfterSets: Role2ASwapAfterThirdSet && YellowCrossover ? 3 : -1);   // owner 23:36: 9-Y2 trades to YA after role 1 takes YB; owner 2026-11-24 07:24 Test 1: Yellow does not cross over
            }
            else
            {
                w9Book.Add(BankGateWait());                            // 3: hold until bank 200
                w9Book.Add(AttackRow(hatchTag));                       // 4
            }
            var w10Book = new List<WorkerInstruction>
            {
                GatherRow(bbTag, 0, noCondition: false),                   // 0: f0 SMART walk->BB
                MoveRow(w10MoveX, w10MoveY, YellowContactFrame),           // 1: contact-frame move 2W/2S
                MoveRow(w10ThruX, w10ThruY, YellowContactFrame + 6),       // 2: move-thru to YA SMH
                GatherRow(yaTag, 16, noCondition: false),  // 3: SMART = onset-1 (sweep r1 winner, probe 0838)
            };
            if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 10-Y1 keeps the
                // opening (f0 SMART walk->BB, contact-frame moves, onset-1
                // SMART->YA); the LOOP becomes park-and-pounce on YA,
                // coordinating with 12-Y3 via the send gate (pjitstay5's
                // late 723P@BB bounce was the harvest-thru loop's unserved
                // SMART re-pathing to the freed BB).
                (float X, float Y)? yaCorridor = null;
                if (UseTeamCorridor)
                {
                    yaCorridor = TeamCorridorPoint(ya, yb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendPairHomeTail(w10Book, 3, yaTag, ya, yaCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w12.UnitTag);   // owner 2026-11-29 08:03: cross gate = w12 (12-Y3), the YA share partner
            }
            else if (UseReturnMoveThru)
            {
                // owner spec 2026-11-19: Pattern A YA miner (JIT alternates
                // YB) with the return move-thru cycle.
                AppendPatternTail(w10Book, 3, yaTag, ya, ybTag, yb, hatchTag, hatchery.Position.X, hatchery.Position.Y,
                    swapToAltAfterSets: Role1SecondSetBSwap && YellowCrossover ? 2 : -1,
                    swapMineralWalkThru: true);   // owner 2026-11-24 05:33: mineral walk thru role 2; owner 23:03: 10-Y1 swaps to YB after its second YA set; owner 2026-11-24 07:24 Test 1: Yellow does not cross over — 10-Y1 stays on YA
            }
            else
            {
                w10Book.Add(BankGateWait());                            // 4: hold until bank 200
                w10Book.Add(AttackRow(hatchTag));                       // 5
            }
            if (UseT1ReturnChainTest)
            {
                // owner spec 2026-11-22 17:36 ("Change one thing: Y1 flips a
                // little later. Give Y1 a move thru of +0.528 on its flip
                // frame and let me step thru that"): extend 10-Y1's FIRST
                // return move-thru (the MoveRow right after its YA FlipWait,
                // booked by AppendCycle at the team corridor point 3.125 from
                // the hatchery) by +0.528 toward the hatchery — the same
                // deep-press treatment as 2-T1's chain row 5. Everything
                // else in Y1's book stays untouched for the step-through.
                var yhx = hatchery.Position.X;
                var yhy = hatchery.Position.Y;
                for (var yi = 0; yi + 1 < w10Book.Count; yi++)
                {
                    if (w10Book[yi].Command == WorkerInstructionCommand.Wait
                        && w10Book[yi + 1].Command == WorkerInstructionCommand.Move
                        && w10Book[yi + 1].LiteralX.HasValue)
                    {
                        var mdx = yhx - w10Book[yi + 1].LiteralX.Value;
                        var mdy = yhy - w10Book[yi + 1].LiteralY.Value;
                        var mlen = Math.Sqrt(mdx * mdx + mdy * mdy);
                        w10Book[yi + 1].LiteralX = (float)(w10Book[yi + 1].LiteralX.Value + mdx / mlen * 0.528);
                        w10Book[yi + 1].LiteralY = (float)(w10Book[yi + 1].LiteralY.Value + mdy / mlen * 0.528);
                        Console.WriteLine($"[Y1CHAIN] flip move-thru row={yi + 1} extended +0.528 toward hatchery -> ({w10Book[yi + 1].LiteralX:F3},{w10Book[yi + 1].LiteralY:F3})");
                        break;
                    }
                }
            }
            // owner spec 2026-11-17 17:20: W11 parks 2u W / 0.1u N of BA's
            // SMH stand and SMARTs BA at relative frame 32; W12 parks on YA
            // the same way (supersedes the 17:08 3S/1E start and the BB
            // walk telemetry).
            // owner spec 2026-11-18 09:12: 11-B3 walks TO BA's SMH stand,
            // waits, SMARTs ~5f before the BA flip (f72 -> f67); 12-Y3 same
            // on YA (f69 -> f64). Both become the instant second harvester
            // (supersedes the 18:19/18:26 mineral-offset parks + f32 SMART).
            var w11Book = new List<WorkerInstruction>
            {
                MoveRow(ba.SmHarvestPoint.X, ba.SmHarvestPoint.Y, 0),  // 0: f0 walk to BA SMH stand
                GatherRow(baTag, 67, noCondition: false),              // 1: f67 SMART = BA flip f72 - 5
            };
            if (JitFirstReturnBump && UseJitRole3PressPin)
            {
                // owner spec 2026-11-24 17:58: 11-B3 learns the press-pin.
                // 7-B1 flips BA f69 (jitbase.log WPOS edge) -> stack f27,
                // press f31, SMART f80.
                w11Book[0] = MoveRow(ba.Position.X + Role3BaStandDx, ba.Position.Y + Role3BaStandDy, 0);      // 0: exact measured stand, nose on BA (owner 11:36)
                w11Book.RemoveAt(1);                                    // drop the initializer's pre-pin rf67 loop gather (f80 lesson)
                AppendJitPinCells(w11Book, ba, baTag, JitB1BaStandDx, JitB1BaStandDy, JitB1BaFlipFrame);
            }
            else if (JitFirstReturnBump)
            {
                // owner spec 2026-11-20 06:15 (JIT first-return stop bump):
                // same shape as 1-T3/4-S3 — park at 7-B1's BA stand, bump its
                // live position at the BA pickup edge, SMART BA the next
                // frame. The f67 pre-flip SMART is superseded.
                w11Book[1] = PickupAtTargetWait(w7.UnitTag, baTag);     // 1: until 7-B1's BA pickup edge
                w11Book[0] = MoveRow(ba.Position.X + Role3BaStandDx, ba.Position.Y + Role3BaStandDy, 0);      // 0: exact measured stand, nose on BA (owner 11:36)
                w11Book.Add(BumpMoveRow(0));                            // 2: role 3 plants itself the flip frame
                w11Book.Add(PostBumpGatherRow(baTag));                  // 3: harvest SMART, the frame AFTER the bump
                w11Book.Add(GatherRow(baTag, 67, noCondition: false));  // 4: per-cycle re-gather, rf67
            }
            if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 11-B3 keeps the
                // opening (f0 walk to BA's SMH stand, f67 SMART = flip-5);
                // the LOOP becomes park-and-pounce on BA, coordinating with
                // 7-B1 via the send gate (the 15:38 spec's other half).
                (float X, float Y)? baCorridor = null;
                if (UseTeamCorridor)
                {
                    baCorridor = TeamCorridorPoint(ba, bb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendPairHomeTail(w11Book, 1, baTag, ba, baCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w7.UnitTag);   // owner 2026-11-29 08:03: cross gate = w7 (7-B1), the BA share partner
            }
            else if (UseReturnMoveThru && !(JitFirstReturnBump && UseJitRole3PressPin))
            {
                // owner spec 2026-11-19: Pattern A second BA miner via the
                // 11-B3 book (JIT alternates BB) with the return move-thru
                // cycle.
                if (Role3BurstSwap)
                {
                    // owner spec 2026-11-23 06:55: 11-B3 swaps to BB after
                    // its first BA cargo return (press + kick, same shape as
                    // the 1-T3 tail).
                    AppendCycle(w11Book, baTag, ba, hatchery.Position.X, hatchery.Position.Y);
                    AppendRole3BurstSwapTail(w11Book, bbTag, bb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
                }
                else
                {
                    AppendPatternTail(w11Book, JitFirstReturnBump ? 4 : 1, baTag, ba, bbTag, bb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
                }
            }
            else if (!(JitFirstReturnBump && UseJitRole3PressPin))
            {
                w11Book.Add(BankGateWait());                // 2: hold until bank 200
                w11Book.Add(AttackRow(hatchTag));           // 3
            }
            var w12Book = new List<WorkerInstruction>
            {
                MoveRow(ya.SmHarvestPoint.X, ya.SmHarvestPoint.Y, 0),  // 0: f0 walk to YA SMH stand
                GatherRow(yaTag, 64, noCondition: false),              // 1: f64 SMART = YA flip f69 - 5
            };
            if (JitFirstReturnBump && UseJitRole3PressPin)
            {
                // owner spec 2026-11-24 17:58: 12-Y3 learns the press-pin.
                // 10-Y1 flips YA f69 (jitbase.log WPOS edge) -> stack f27,
                // press f31, SMART f80. (Lateral sign may need mirroring per
                // the 20:24 "clockwise in mirrored spots like Y1" note —
                // sweep reads it from the burst telemetry.)
                w12Book[0] = MoveRow(ya.Position.X + Role3YaStandDx, ya.Position.Y + Role3YaStandDy, 0);      // 0: exact measured stand, nose on YA (owner 11:36)
                w12Book.RemoveAt(1);                                    // drop the initializer's pre-pin rf64 loop gather (f80 lesson)
                AppendJitPinCells(w12Book, ya, yaTag, JitY1YaStandDx, JitY1YaStandDy, JitY1YaFlipFrame);
            }
            else if (JitFirstReturnBump)
            {
                // owner spec 2026-11-20 06:15 (JIT first-return stop bump):
                // same shape as the other role-3 openings — park at 10-Y1's
                // YA stand, bump its live position at the YA pickup edge,
                // SMART YA the next frame. The f64 pre-flip SMART is
                // superseded.
                w12Book[1] = PickupAtTargetWait(w10.UnitTag, yaTag);    // 1: until 10-Y1's YA pickup edge
                w12Book[0] = MoveRow(ya.Position.X + Role3YaStandDx, ya.Position.Y + Role3YaStandDy, 0);      // 0: exact measured stand, nose on YA (owner 11:36)
                w12Book.Add(BumpMoveRow(0));                            // 2: role 3 plants itself the flip frame
                w12Book.Add(PostBumpGatherRow(yaTag));                  // 3: harvest SMART, the frame AFTER the bump
                w12Book.Add(GatherRow(yaTag, 64, noCondition: false));  // 4: per-cycle re-gather, rf64
            }
            if (UseReturnMoveThru && UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06 (no wandering): 12-Y3 keeps the
                // opening (f0 walk to YA's SMH stand, f64 SMART = flip-5);
                // the LOOP becomes park-and-pounce on YA, coordinating with
                // 10-Y1 via the send gate.
                (float X, float Y)? yaCorridor = null;
                if (UseTeamCorridor)
                {
                    yaCorridor = TeamCorridorPoint(ya, yb, hatchery.Position.X, hatchery.Position.Y);
                }
                AppendPairHomeTail(w12Book, 1, yaTag, ya, yaCorridor, hatchTag, hatchery.Position.X, hatchery.Position.Y, w10.UnitTag);   // owner 2026-11-29 08:03: cross gate = w10 (10-Y1), the YA share partner
            }
            else if (UseReturnMoveThru && !(JitFirstReturnBump && UseJitRole3PressPin))
            {
                // owner spec 2026-11-19: Pattern A second YA miner via the
                // 12-Y3 book (JIT alternates YB) with the return move-thru
                // cycle.
                // owner spec 2026-11-23 17:52: 12-Y3 is NOT the pool builder
                // anymore — it speed-mines YA exactly like 10-Y1 (second YA
                // miner via the return move-thru cycle, same as the
                // pre-burst Pattern A shape).
                AppendPatternTail(w12Book, JitFirstReturnBump ? 4 : 1, yaTag, ya, ybTag, yb, hatchTag, hatchery.Position.X, hatchery.Position.Y);
            }
            else if (!(JitFirstReturnBump && UseJitRole3PressPin))
            {
                w12Book.Add(BankGateWait());                // 2: hold until bank 200
                w12Book.Add(AttackRow(hatchTag));           // 3
            }

            if (UseSplitFormation)
            {
                // owner spec 2026-11-25 17:39 (pin/burst chain): measured
                // flip stands from the pasplit12 champion WPOS (seed 3) and
                // the timed floors derived from them (burstee flip - 3).
                const float chainT1TaStandX = 127.07f;   // 2-T1's TA flip stand (f69/f170 identical)
                const float chainT1TaStandY = 19.34f;
                const float chainS1SaStandX = 129.64f;   // 5-S1's SA flip stand (f72/f177)
                const float chainS1SaStandY = 19.36f;
                const float chainB2BaStandX = 132.65f;   // 8-B1's BA flip stand (f71/f173)
                const float chainB2BaStandY = 22.92f;
                const float chainY3YaStandX = 132.66f;   // 12-Y3's YA flip stand (f114/f218)
                const float chainY3YaStandY = 24.50f;
                const float chainPoolX = 127.6f;         // SE spawning-pool placement (pasplit12 MACRO HATCHERY line)
                const float chainPoolY = 30.6f;
                const int chainT1SecondFlip = 170;       // 2-T1's 2nd TA pickup (kick moment)
                const int chainS1SecondFlip = 177;       // 5-S1's 2nd SA pickup
                const int chainB2SecondFlip = 173;       // 8-B1's 2nd BA pickup
                const int chainY3SecondFlip = 217;       // 12-Y3's 2nd YA pickup — MEASURED pasplit31: the f115 walk-thru SMART let 11-Y1 mine a second set (168P), Y3's re-attach spaced to 217 (was 210)
                // owner spec 2026-11-25 05:30 (split formation): rebuild the
                // seven affected books — W3/W4/W7/W8/W9/W10/W11. W1/W2/W5/
                // W6/W12 keep the Pattern A books built above. The tail
                // calls on the discarded old books are harmless (no side
                // effects beyond their row-dump console lines).
                var (w4FaceX, w4FaceY) = DiagonalFacePoint(tb);
                w4Book = new List<WorkerInstruction>
                {
                    MoveRow(w4FaceX, w4FaceY, 0),                          // 0: f0 move-thru to TB's diagonal face (6-S2 model)
                    GatherRow(tbTag, SplitTbSmartFrame, noCondition: false), // 1: SMART onset-1 (swept; pasplit1 f16 -> pickup f81)
                };
                // owner spec 2026-11-25 19:08 "W4 4-T2 is supposed to stay on
                // TB" (supersedes the 17:39 SALMON-burster VISIT cell): T2
                // speed-mines TB for the rest of the book — no SA plant, no
                // kick on 5-S1. AppendCycle already loops TB (return
                // move-thru + onset-1 SMART + gate/loop jumps).
                // owner 2026-11-26 12:00 TEST (c) — hold T2 at the stand
                // post-flip: TESTED pasplit41 2026-11-27, REFUTED (T1->TB
                // pickup f270 vs f269 — the admission gate is not
                // incumbent-proximity; see Worker Mining Knowledge.md).
                // Reverted to the pasplit38 book exactly.
                AppendCycle(w4Book, tbTag, tb, hatchery.Position.X, hatchery.Position.Y);

                var (w7FaceX, w7FaceY) = DiagonalFacePoint(bb);
                w7Book = new List<WorkerInstruction>
                {
                    MoveRow(w7FaceX, w7FaceY, 0),                          // 0: f0 move-thru to BB's diagonal face (was the BA choreography)
                    GatherRow(bbTag, SplitBbSmartFrame, noCondition: false), // 1: SMART onset-1 (swept)
                };
                AppendPatternTail(w7Book, 1, bbTag, bb, baTag, ba, hatchTag, hatchery.Position.X, hatchery.Position.Y);

                var (w8FaceX, w8FaceY) = DiagonalFacePoint(ba);
                w8Book = new List<WorkerInstruction>
                {
                    MoveRow(w8FaceX, w8FaceY, 0),                          // 0: f0 move-thru to BA's diagonal face (was the SA-walk choreography)
                    GatherRow(baTag, SplitBaSmartFrame, noCondition: false), // 1: SMART onset-1 (swept)
                };
                // owner spec 2026-11-25 17:39 (pin/burst chain): 8-B1 is the
                // BLUE burstee — 10-B3 kicks it off BA at its f173 flip; the
                // flip-frame MOVE to BB's SMH is the kicked switch leg, the
                // arrival-gated SMART is the level-2 plant on 7-B2 (chain
                // burst of BB's incumbent).
                AppendCycle(w8Book, baTag, ba, hatchery.Position.X, hatchery.Position.Y);
                w8Book.Add(GatherRow(baTag, 2, noCondition: false));   // second-set re-gather, deposit edge +2
                // owner spec 2026-11-26 06:00: f117 SMART on BA — mineral-walk
                // THROUGH 10-B3, who picks up BA at f117 and returns head-on
                // down the corridor 8-B1 walks back up.
                w8Book.Add(GatherRow(baTag, 117, noCondition: false));
                w8Book.Add(FlipWait());                                // blocks until 8-B1's f173 BA pickup edge
                AppendChainBursteeSwitch(w8Book, baTag, ba, bbTag, bb, hatchery.Position.X, hatchery.Position.Y, hatchTag);

                var (w9FaceX, w9FaceY) = DiagonalFacePoint(yb);
                w9Book = new List<WorkerInstruction>
                {
                    MoveRow(w9FaceX, w9FaceY, 0),                          // 0: f0 move-thru to YB's diagonal face (the N/SE bump start is obsolete — no yellow miner to bump)
                    GatherRow(ybTag, SplitYbSmartFrame, noCondition: false), // 1: SMART onset-1 (swept)
                };
                if (UseY2NwWalkTest)
                {
                    // owner spec 2026-11-26 06:23: f98 SMART mineral walk to
                    // NW TA (phases 9-Y2 through the f98-104 congestion), f104
                    // non-queued SMART Return to our hatchery (cancels the
                    // walk — the known failure is the worker pathing to the NW
                    // ramp/base instead), then re-mine YB. The return resolves
                    // to OUR hatchery via Y2's YB mining target (the proven
                    // 2026-11-21 t2nwwalk return path). HandoffWait holds the
                    // book to the walk-cancel deposit so the YB re-gather
                    // cannot cancel the in-flight return SMART.
                    var y2TaX = 152f - ta.Position.X;   // NW TA = 180-deg rotation of SE TA about (76,76)
                    var y2TaY = 152f - ta.Position.Y;
                    MineralDto y2NwMineral = null;
                    var y2NwBestSq = 9f;   // 3u acceptance radius
                    foreach (var m in Globals.CurrentObservation?.Minerals?.Values ?? Enumerable.Empty<MineralDto>())
                    {
                        var y2dx = m.Position.X - y2TaX;
                        var y2dy = m.Position.Y - y2TaY;
                        var y2dsq = y2dx * y2dx + y2dy * y2dy;
                        if (y2dsq < y2NwBestSq)
                        {
                            y2NwBestSq = y2dsq;
                            y2NwMineral = m;
                        }
                    }
                    var y2NwTag = y2NwMineral?.UnitTag ?? 0UL;
                    Console.WriteLine($"[Y2NW] walk target resolved: rotatedTA=({y2TaX:F2},{y2TaY:F2}) pos=({y2NwMineral?.Position.X ?? -1:F2},{y2NwMineral?.Position.Y ?? -1:F2}) tag={y2NwTag} dist={(y2NwMineral == null ? -1f : Math.Sqrt(y2NwBestSq)):F2}");
                    w9Book.Add(GatherRow(y2NwTag, 98, noCondition: false));   // 2: f98 SMART mineral walk -> live NW TA
                    var y2Return = ReturnRow(ybTag, 104);                     // 3: f104 SMART Return -> our hatchery
                    y2Return.Queue = false;                                   // non-queued: cancels the walk at f104
                    w9Book.Add(y2Return);
                    w9Book.Add(HandoffWait());                                // 4: the walk-cancel deposit edge
                    w9Book.Add(GatherRow(ybTag, 0, noCondition: false));      // 5: re-mine YB — fires the pass frame
                }
                // LOOP-GATHER INDEX LAW (pasplit33 post-mortem): the tail's
                // LoopJump targets loopGatherIndex + 1 and that target must be
                // the tail's FlipWait — i.e. loopGatherIndex is ALWAYS "the
                // last row before the tail". With the UseY2NwWalkTest rows
                // inserted (indices 2-5) a literal 1 made the loop jump back
                // INTO the one-shot f98 NW-walk row every cycle (Y2 re-walked
                // NW at f214/f332 — exactly the owner's "does not try going
                // to the NW base" failure). Count-derived: 1 when the test is
                // off (rows 0-1), 5 when on (rows 0-5).
                AppendPatternTail(w9Book, w9Book.Count - 1, ybTag, yb, yaTag, ya, hatchTag, hatchery.Position.X, hatchery.Position.Y);

                // W3: W2-part opening rows unchanged, then SA's second miner
                // (the seat W4 vacated) — walk to SA's SMH stand after the
                // part, SMART at SA flip-5, leg-maximized cycles.
                w3Book = new List<WorkerInstruction>
                {
                    MoveRow(W3StartX, W3StartY, 0),                        // 0: west staging (W2 part, unchanged)
                    MoveRow(W3RepositionX, W3RepositionY, 8),              // 1: f8 clip reposition (W2 part, unchanged)
                    MoveRow(sa.SmHarvestPoint.X, sa.SmHarvestPoint.Y, 24), // 2: after the part, walk to SA's SMH stand and park
                    GatherRow(saTag, SplitW3SaSmartFrame, noCondition: false), // 3: SMART = SA flip - 5 (swept)
                };
                AppendPatternTail(w3Book, 3, saTag, sa, sbTag, sb, hatchTag, hatchery.Position.X, hatchery.Position.Y);

                // W11: the yellow first miner — W2's EXACT job in the
                // inverted-mirror direction (owner spec 2026-11-25 16:10:
                // "W11 goes South same as Teal [W2] going East"). COMPASS:
                // the owner's screen renders game +y UP, so his "south" =
                // -y (down-screen). From the yellow seats the SMART walk
                // toward SB (133,19.5) bears almost exactly down-screen —
                // that IS the south jog (owner spec 05:30 "mineral Walk to
                // SB", restored; pasplit11's plain MOVE to (130.5,29.5)
                // went the OPPOSITE way, up-screen). W2's rows: sideways
                // jog f0 (SMART->far mineral, cut at rf7), reposition rf7,
                // SMART->A-mineral. Then the nose reposition and SMART->YA.
                var w11NoseDx = ya.Position.X - hatchery.Position.X;
                var w11NoseDy = ya.Position.Y - hatchery.Position.Y;
                var w11NoseLen = (float)Math.Sqrt(w11NoseDx * w11NoseDx + w11NoseDy * w11NoseDy);
                var w11ReposX = ya.Position.X - w11NoseDx / w11NoseLen * SplitW11NoseDist;
                var w11ReposY = ya.Position.Y - w11NoseDy / w11NoseLen * SplitW11NoseDist;
                w11Book = new List<WorkerInstruction>
                {
                    GatherRow(sbTag, 0, noCondition: false),               // 0: f0 SMART walk->SB — the SOUTH jog (W2's SMART->BB, rotated; owner compass: down-screen)
                    MoveRow(w11ReposX, w11ReposY, 7),                      // 1: nose-point reposition on the hatchery->YA line
                    GatherRow(yaTag, SplitW11YaSmartFrame, noCondition: false), // 2: SMART->YA rf17
                };
                // owner spec 2026-11-26 05:09 (yellow builder maneuver):
                // BOTH yellow workers do NORMAL MINING on YA ("walking to a
                // mineral and not collecting a harvest is a total failure").
                // 11-Y1 mines its f68 set, then plants the proven STAY-cell
                // press on 12-Y3's flip stand and KICKS Y3 off YA at Y3's
                // chainY3SecondFlip flip (stop at flip-3, GateWait launch — the pasplit23
                // champion kick). AFTER the kick Y1 RESUMES NORMAL MINING:
                // the re-gather SMART fires on the freed mineral (Y1 is
                // standing at the press, the same instant-engage the
                // pasplit27 waiter showed) and the cycle loops forever. The
                // builder is 12-Y3 (this test — which worker builds is
                // still undecided; the mirror test swaps them).
                AppendCycle(w11Book, yaTag, ya, hatchery.Position.X, hatchery.Position.Y);
                // owner spec 2026-11-26 06:00: f115 SMART on YA — mineral-walk
                // THROUGH 12-Y3 (114P, returning head-on down the corridor
                // while Y1 walks out to the press stand). The SMART is a
                // WALK-THRU: the gather auto-completes a FULL second set, so
                // the book must TRACK that set — an AppendCycle follows (the
                // pasplit31 failure was parking Y1 at the press under a
                // re-issue MOVE: Y1 attached to the freed YA anyway, the kick
                // stop fired AFTER 12-Y3's flip and the kick was LOST).
                w11Book.Add(GatherRow(yaTag, 115, noCondition: false));
                AppendCycle(w11Book, yaTag, ya, hatchery.Position.X, hatchery.Position.Y);   // Y1's second set (168P 201D measured pasplit31)
                var (y1PressX, y1PressY) = ChainPressPoint(ya, chainY3YaStandX, chainY3YaStandY);
                w11Book.Add(MoveRow(y1PressX, y1PressY, 0));   // press plant, fires on Y1's f201 deposit edge (the second-set deposit)
                w11Book.Add(new WorkerInstruction
                {
                    InstructionSet = Set,
                    Command = WorkerInstructionCommand.Stop,
                    RequireFrame = chainY3SecondFlip - 3,     // the kick stop (proven STAY-cell physics)
                    NoCondition = true,
                    RecordBumpFrame = true,                   // the proven STAY-cell stop shape, unchanged
                    Point = WorkerInstructionPoint.None,
                    LiteralX = y1PressX,                      // literal point: a null-point Stop resolves as WAITING (freeze126 lesson)
                    LiteralY = y1PressY,
                });
                w11Book.Add(GateWait(w12.UnitTag));           // Y3 shows 1184 (return) after its kicked flip
                w11Book.Add(GatherRow(yaTag, 2, noCondition: false));  // re-attach on the freed YA — normal mining resumes
                var y1LoopFlipIdx = w11Book.Count;            // capture BEFORE AppendCycle (the pasplit21/22 loop-index law)
                AppendCycle(w11Book, yaTag, ya, hatchery.Position.X, hatchery.Position.Y);
                AppendChainLoopTail(w11Book, yaTag, ya, y1LoopFlipIdx, hatchTag, hatchery.Position.X, hatchery.Position.Y);

                // W12: YA role 3 with an explicit first-miner gate. The teal
                // W1 doesn't need one because TA is BUSY (2-T1 mining) when
                // its SMART lands — the busy-mineral wait gates it to the
                // flip. YA sits EMPTY in the split opening (the old first
                // miner 10-B3 became the bumper), so 12-Y3's flip-5 SMART
                // latches onto the free mineral and flips YA BEFORE 11-Y1
                // arrives (pasplit1: 12-Y3 pickup f77, 11-Y1 demoted to
                // f123). Hold the book at 11-Y1's YA pickup edge, then the
                // SMART fires the pass frame: engage flip+1, pickup
                // flip+46 — the exact teal champion pattern.
                w12Book = new List<WorkerInstruction>
                {
                    MoveRow(ya.SmHarvestPoint.X, ya.SmHarvestPoint.Y, 0),  // 0: f0 walk to YA's SMH stand
                    PickupAtTargetWait(w11.UnitTag, yaTag),                // 1: until 11-Y1's YA pickup edge
                    GatherRow(yaTag, 0, noCondition: false),               // 2: takeover SMART, fires the pass frame
                };
                // owner spec 2026-11-26 05:09 (yellow builder maneuver):
                // 12-Y3 does NORMAL MINING — cycle 1 (pickup f114) and cycle
                // 2, which is the KICKED cycle: 11-Y1's stop at f207 bursts
                // it off YA at its f210 flip (the proven STAY-cell kick —
                // the return leaves at speed). After the kicked cycle's
                // deposit (HandoffWait) Y3 is EMPTY (5 minerals delivered)
                // and takes the pool leg: move-THRU past the pool, the
                // one-frame-before redirect, the bank wait, the build.
                // Builder = 12-Y3 in this test (which worker builds is
                // still undecided — the mirror test swaps the roles).
                AppendCycle(w12Book, yaTag, ya, hatchery.Position.X, hatchery.Position.Y);
                // DEPOSIT-EDGE CASCADE (pasplit28 post-mortem): CargoReturned
                // is a computed TRANSITION edge (WasCarrying && !IsCarrying) —
                // true only on the single deposit frame — and any plain Wait
                // row current on that frame passes via cargoHandedOff. With
                // AppendCycle chained directly on AppendCycle, cycle-2's
                // FlipWait was current ON cycle-1's deposit frame: it leaked
                // through, the return move-thru + queued return fired while
                // Y3 was standing at the hatchery, and the book blew through
                // to the pool leg at f139-140 with Y3 still CARRYING (the
                // owner's "goes to the pool with a mineral" failure) — and
                // Y1's GateWait never saw Y3's 1184, freezing Y1 at the
                // press. The loop tail's re-gather GatherRow (a COMMAND row,
                // immune to the edge) absorbs the cascade; cycle-2's
                // FlipWait then becomes current a frame later and blocks to
                // the true pickup edge. Spacing admits the re-attach at
                // ~pickup+45, so the kicked cycle keeps its f210 flip.
                w12Book.Add(GatherRow(yaTag, 2, noCondition: false));   // cycle-2 re-gather, deposit edge +2 (loop-tail idiom)
                AppendCycle(w12Book, yaTag, ya, hatchery.Position.X, hatchery.Position.Y);
                var y3DepDx = ya.Position.X - hatchery.Position.X;     // the kicked cycle's deposit stand = the hatchery rim
                var y3DepDy = ya.Position.Y - hatchery.Position.Y;     // on the YA bearing (measured (130.34,24.50), rim 3.0 est.)
                var y3DepLen = (float)Math.Sqrt(y3DepDx * y3DepDx + y3DepDy * y3DepDy);
                var y3DepositX = hatchery.Position.X + y3DepDx / y3DepLen * 3.0f;
                var y3DepositY = hatchery.Position.Y + y3DepDy / y3DepLen * 3.0f;
                AppendYellowPoolBuildTail(w12Book, yaTag, chainPoolX, chainPoolY, y3DepositX, y3DepositY);

                // W10: W3's EXACT job in the inverted-mirror direction (owner
                // spec 2026-11-25 16:10: "W10 goes North ... W10 needs to do
                // the same thing W3 does in a different direction"). W3's
                // rows: stage 3u outward (west) f0, reposition f8 toward its
                // mineral's lane, walk to its SMH rf24, SMART flip-5.
                // COMPASS: the owner's screen renders game +y UP (the north
                // row shows at the bottom of his screen — verified 16:22
                // screenshot), so his "north" = +y. W10's stage: 3u toward
                // his north = (130.5,28.5) — NOT 22.5 (pasplit11 went the
                // opposite way). W10's rotation: stage, reposition toward
                // BA's lane, BA SMH rf24, SMART 65 — same BA second-miner
                // role it always had. Supersedes the bumper cell.
                var w10StageX = 130.5f;
                var w10StageY = 28.5f;                                 // 3u toward the owner's north (screen-up = +y game; W3Start analog, rotated)
                var w10BaSmhX = ba.SmHarvestPoint.X;
                var w10BaSmhY = ba.SmHarvestPoint.Y;
                w10Book = new List<WorkerInstruction>
                {
                    MoveRow(w10StageX, w10StageY, 0),                      // 0: NORTH staging (W3's west staging)
                    MoveRow(w10StageX + (w10BaSmhX - w10StageX) * 0.55f, w10StageY + (w10BaSmhY - w10StageY) * 0.55f, 8), // 1: f8 reposition toward BA's lane (W3Reposition analog)
                    MoveRow(w10BaSmhX, w10BaSmhY, 24),                     // 2: walk to BA's SMH stand and park
                    GatherRow(baTag, SplitW10BaSmartFrame, noCondition: false), // 3: SMART = BA flip - 5
                };
                // owner spec 2026-11-25 17:39 (pin/burst chain): 10-B3 is the
                // BLUE burster — after its FIRST BA return (f149) it plants
                // on 8-B1's BA stand and kicks B2 toward BB at B2's f173
                // flip, then owns BA solo (STAY cell).
                AppendCycle(w10Book, baTag, ba, hatchery.Position.X, hatchery.Position.Y);
                AppendChainStayCell(w10Book, ba, baTag, chainB2BaStandX, chainB2BaStandY, chainB2SecondFlip + 8, hatchery.Position.X, hatchery.Position.Y, hatchTag);

                // owner spec 2026-11-25 17:39 (pin/burst chain) TEAL: 1-T3
                // (TA second miner, f145 deposit) plants on 2-T1's TA stand
                // and kicks T1 toward TB at T1's f170 flip, then owns TA
                // solo (STAY cell). Opening rows = the champion second-miner
                // shape (SMH f9, SMART f64 = TA flip-5), unchanged.
                w1Book = new List<WorkerInstruction>
                {
                    MoveRow(ta.SmHarvestPoint.X, ta.SmHarvestPoint.Y, 9),   // 0: f9 walk to TA SMH stand (champion)
                    GatherRow(taTag, 64, noCondition: false),               // 1: f64 SMART = TA flip f69 - 5 (champion)
                };
                AppendCycle(w1Book, taTag, ta, hatchery.Position.X, hatchery.Position.Y);   // 1-T3's TA set: pickup f115, deposit f145
                AppendChainStayCell(w1Book, ta, taTag, chainT1TaStandX, chainT1TaStandY, chainT1SecondFlip + 8, hatchery.Position.X, hatchery.Position.Y, hatchTag);

                // owner spec 2026-11-25 17:39 (pin/burst chain) TEAL: 2-T1
                // (TA first miner) is the burstee — 1-T3 kicks it off TA at
                // its f170 flip; the flip-frame MOVE to TB's SMH is the
                // kicked switch leg, the arrival-gated SMART is the level-2
                // plant on 4-T2 (chain burst of TB's incumbent). Opening
                // rows + first TA set = the champion W2 shape, unchanged, so
                // TA's f69 flip and the f99 deposit hold.
                w2Book = new List<WorkerInstruction>
                {
                    GatherRow(bbTag, 0, noCondition: false),   // 0: f0 SMART walk->BB (champion)
                    MoveRow(W2RepositionX, W2RepositionY, 7),  // 1: f7 clip reposition (champion)
                    GatherRow(taTag, 13, noCondition: false),  // 2: f13 SMART->TA (champion)
                };
                AppendCycle(w2Book, taTag, ta, hatchery.Position.X, hatchery.Position.Y);   // 2-T1's TA set: pickup f69, deposit f99
                w2Book.Add(GatherRow(taTag, 2, noCondition: false));   // second-set re-gather, deposit edge +2
                // owner spec 2026-11-26 06:00: f115 SMART on TA — mineral-walk
                // THROUGH 1-T3, who picks up TA at f115 and returns head-on
                // down the corridor 2-T1 is walking back up.
                w2Book.Add(GatherRow(taTag, 115, noCondition: false));
                w2Book.Add(FlipWait());                                // blocks until 2-T1's f170 TA pickup edge
                // owner spec 2026-11-26 08:40 (burst failing — the flip-frame
                // move leaves T1 standing f170-177, the 8-frame post-flip
                // dead window, launch first-step 0.06 = standstill, no kick,
                // deposit f194): give T1 a SMART ON the flip edge to REMAIN
                // on TA (nose-on, no dead order window) until 1-T3 — planted
                // at (126.89,19.10), stopped f167 — is in position, then the
                // launch move fires at ABSOLUTE f171 (chainT1SecondFlip+1),
                // alone the frame after the SMART. Mirrors the JIT kick
                // telemetry the owner named as the success bar.
                w2Book.Add(GatherRow(taTag, 0, noCondition: false));
                AppendChainBursteeSwitch(w2Book, taTag, ta, tbTag, tb, hatchery.Position.X, hatchery.Position.Y, hatchTag,
                    launchMoveFrame: chainT1SecondFlip + 1,
                    launchLateral: 0f,   // owner 2026-11-26 11:25 anti-bend TESTED 0.25 (pasplit39): S-curve same total length, deposit f193 unchanged, downstream -4f vs 0.15 — REVERTED to 0 (pasplit38 champion); param kept for future sweeps
                    plantRetryFrames: new[] { chainT1SecondFlip + 56, chainT1SecondFlip + 64, chainT1SecondFlip + 72, chainT1SecondFlip + 80, chainT1SecondFlip + 88 });   // owner 2026-11-26 12:00 free-window plant re-attempts (226-258) — diagnostic for the 33f admission gate

                // owner spec 2026-11-25 17:39 (pin/burst chain) SALMON: 5-S1
                // (SA first miner) is the burstee — 4-T2 kicks it off SA at
                // its f177 flip; the switch leg goes to SB where the
                // arrival-gated SMART plants on 6-S2 (chain burst of SB's
                // incumbent). Opening rows + first SA set = the champion
                // shape, unchanged, so SA's f72 flip and the f104 deposit
                // hold.
                // owner spec 2026-11-25 19:03 "W5 5-S1 Frame 0 needs to go
                // straight to the mineral and Mine SA asap": the starting
                // line + contact-frame staging is gone — f0 straight
                // move-thru to SA's SMH-ray point (the 6-S2 direct model),
                // onset-1 SMART. NOTE: 4-T2's chain-visit floor
                // (chainS1SecondFlip-3 = f174) is absolute and was tuned to
                // the old f177 second pickup — it will lag the earlier flip;
                // the burstee switch itself is edge-latched and follows.
                w5Book = new List<WorkerInstruction>
                {
                    MoveRow(s1ThruX, s1ThruY, 0),              // 0: f0 straight move-thru to SA SMH-ray point
                    GatherRow(saTag, 16, noCondition: false),  // 1: SMART = onset-1 (6-S2 direct model)
                };
                AppendCycle(w5Book, saTag, sa, hatchery.Position.X, hatchery.Position.Y);   // 5-S1's SA set: pickup f72, deposit f104
                w5Book.Add(GatherRow(saTag, 2, noCondition: false));   // second-set re-gather, deposit edge +2
                // owner spec 2026-11-26 06:00: f121 SMART on SA — mineral-walk
                // THROUGH the SA role-3 (3-S3's f121 pickup edge), returning
                // head-on down the corridor 5-S1 walks back up.
                w5Book.Add(GatherRow(saTag, 121, noCondition: false));
                w5Book.Add(FlipWait());                                // blocks until 5-S1's f177 SA pickup edge
                AppendChainBursteeSwitch(w5Book, saTag, sa, sbTag, sb, hatchery.Position.X, hatchery.Position.Y, hatchTag);
            }

            SeedBook(w2.UnitTag, w2Book, relativeFrame, "W2/canon-T1");
            SeedBook(w3.UnitTag, w3Book, relativeFrame, "W3/canon-T2");
            SeedBook(w1.UnitTag, w1Book, relativeFrame, "W1/canon-T3");
            SeedBook(w4.UnitTag, w4Book, relativeFrame, "W4/canon-S3");
            SeedBook(w5.UnitTag, w5Book, relativeFrame, "W5/5-S1");
            SeedBook(w6.UnitTag, w6Book, relativeFrame, "W6/6-S2");
            SeedBook(w7.UnitTag, w7Book, relativeFrame, "W7/7-B2");
            SeedBook(w8.UnitTag, w8Book, relativeFrame, "W8/8-B1");
            SeedBook(w9.UnitTag, w9Book, relativeFrame, "W9/9-Y2");
            SeedBook(w10.UnitTag, w10Book, relativeFrame, "W10/10-B3");
            SeedBook(w11.UnitTag, w11Book, relativeFrame, "W11/11-Y1");
            SeedBook(w12.UnitTag, w12Book, relativeFrame, "W12/12-Y3");

            // The mining manager resolves Gather points and Return town halls
            // from AssignedWorkers[startIndex].MiningTargets, so the
            // choreographed workers get exact routes for the minerals their
            // books touch. 5-S1's assignment already targets SA and 7-B2's
            // already targets BA, so only the books whose minerals differ
            // from the assignment (or add a second mineral) need rewrites.
            // owner spec 2026-11-23 17:40: stop bump reverted — back to the
            // v1 route lists (1-T3 = TA second miner, 2-T1 = BB walk + TA
            // miner with the f126 freeze).
            RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
            RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, ta });
            RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { tb });
            RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { sa });
            RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb });
            RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { sa, bb });
            RewriteTargets(assigned, w9.UnitTag, hatchTag, new[] { yb });
            RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { bb, ya });
            RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { ba });
            RewriteTargets(assigned, w12.UnitTag, hatchTag, new[] { ya });
            if (UseSplitFormation)
            {
                // owner spec 2026-11-25 05:30 (split formation): the seven
                // rebuilt books resolve their gather/return routes from
                // THEIR OWN minerals — W4 TB, W7 BB, W8 BA, W3 SA (cross),
                // W10 BB walk + BA mining, W11 SB walk + YA mining.
                RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { sa });
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { tb });
                RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { bb });
                RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { ba });
                RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { bb, ba });
                RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { sb, ya });
                // owner spec 2026-11-25 17:39 (pin/burst chain): the switchers
                // resolve their new B-mineral gather/return routes from their
                // OWN targets — 2-T1 gains TB, 5-S1 gains SB, 8-B1 gains BB
                // (same contract as AlternateAbMinerals: the arrival-gated
                // SMART's TargetId must be in MiningTargets, manager ~4383).
                RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, ta, tb });
                RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { ba, bb });
            }
            if (AlternateAbMinerals)
            {
                // owner spec 2026-11-19: JIT alternates each worker between
                // its team's A and B mineral, so every team worker's rewrite
                // must carry BOTH team minerals (the mining manager resolves
                // gather/return routes from these targets).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta, tb });
                RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, ta, tb });
                RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { tb, ta });
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb, sa });
                RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba, bb });
                RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { sa, bb, ba });
                RewriteTargets(assigned, w9.UnitTag, hatchTag, new[] { yb, ya });
                RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { bb, ya, yb });
                RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { ba, bb });
                RewriteTargets(assigned, w12.UnitTag, hatchTag, new[] { ya, yb });
            }
            if (Role3BurstSwap)
            {
                // owner spec 2026-11-23 06:55: the swapped role-3 workers
                // (1-T3, 4-T2, 11-Y1) resolve their B-mineral gather/return
                // routes from their OWN targets — each carries BOTH team
                // minerals (same contract as AlternateAbMinerals above).
                // owner spec 2026-11-23 17:52: 12-Y3 keeps { ya } and is a
                // plain YA speed miner now — no pool build (see its book).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta, tb });
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { ba, bb });
            }
            if (Role1SecondSetBSwap)
            {
                // owner spec 2026-11-23 23:03: the swapped role-1 workers
                // (2-T1, 5-S1, 7-B2, 10-B3) resolve their new B-mineral
                // gather/return routes from their OWN targets — each carries
                // both team minerals (same contract as AlternateAbMinerals).
                // w2 keeps bb (its f0 mineral-walk opening row resolves
                // against it) and gains tb; w10 likewise keeps bb and gains
                // yb.
                RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, ta, tb });
                RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba, bb });
                RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { bb, ya, yb });
            }
            if (UseStayPairUpSwap)
            {
                // owner spec 2026-11-27 12:52 (stay pair-up): 6-S2 gains TB
                // (pairs with 3-T2 after its one SB set) and 8-B2 gains YB
                // (pairs with 9-Y2 after its one BB set) — same contract as
                // the swap builds above: the swap gather's TargetId must be
                // in MiningTargets or its Harvest point resolves null and
                // the worker stands idle forever (paswap7 lesson, repeated
                // in pjitstay3 before this rewrite).
                RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb, tb });
                RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { sa, bb, yb });
            }
            if (UseB1BaCoordinate)
            {
                // owner spec 2026-11-27 15:38 (7-B1 coordinates with 11-B3 on
                // BA): same MiningTargets contract — the park-and-pounce
                // pounce is ARRIVAL-gated (rf=-1), so its Harvest point must
                // resolve or the row holds forever. pjitstay7: B1 parked
                // orderless 0.1u off the BA face for 1300+ frames, tp=null —
                // w7's assigned targets lack BA (its old harvest-thru loop
                // gathers were frame-gated and never needed the point).
                RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba });
            }
            if (UseStayParkPounceLoops)
            {
                // owner spec 2026-11-27 16:06: the seven park-and-pounce
                // conversions carry their home mineral (+ any mineral their
                // opening rows cite) — the arrival-gated pounce's Harvest
                // point resolves by TargetId from MiningTargets (the
                // pjitstay7 tp=null lesson; frame-gated gathers hide a
                // missing target, arrival-gated ones expose it).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, ta });
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa, sb });
                RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { bb, ya, yb });
                RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { ba, bb });
                RewriteTargets(assigned, w12.UnitTag, hatchTag, new[] { ya });
            }
            if (UseS1PinS3BbLaunch)
            {
                // owner spec 2026-11-28 06:27 (BB launch): 4-S3's f0 mineral
                // walk cites BB, then it mines SA — same MiningTargets
                // contract (walk mineral first, like W8's { sa, bb }); the
                // arrival-gated SMART SA resolves its Harvest point from
                // this list (the pjitstay7 tp=null lesson). 12:05: BA is the
                // walk mineral under --s3walkba.
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { s3WalkMineral, sa });
            }
            if (Role2ASwapAfterThirdSet)
            {
                // owner spec 2026-11-23 23:36: the trading role-2 workers
                // (3-S3, 6-S2, 8-B1, 9-Y2) resolve their new A-mineral
                // gather/return routes from their OWN targets — each carries
                // both team minerals (same contract as AlternateAbMinerals).
                // w8's swap target is BA — NOT in its base { sa, bb } list
                // (paswap7: the swap gather's Harvest point never resolved,
                // target null, and 8-B1 stood idle for 13,700 frames).
                RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { sa, bb, ba });
                RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { tb, ta });
                RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb, sa });
                RewriteTargets(assigned, w9.UnitTag, hatchTag, new[] { yb, ya });
            }

            // Fallback for any seat not choreographed above (currently none:
            // all 12 workers have books as of owner spec 2026-11-18 07:10).
            var tealTags = new HashSet<ulong> { w1.UnitTag, w2.UnitTag, w3.UnitTag, w4.UnitTag, w5.UnitTag, w6.UnitTag, w7.UnitTag, w8.UnitTag, w9.UnitTag, w10.UnitTag, w11.UnitTag, w12.UnitTag };
            foreach (var assignedWorker in assigned)
            {
                if (assignedWorker == null || assignedWorker.UnitID == 0 || tealTags.Contains(assignedWorker.UnitID))
                {
                    continue;
                }
                var firstTarget = assignedWorker.MiningTargets?.FirstOrDefault(t => t != null && t.ResourceUnitId != 0);
                if (firstTarget == null)
                {
                    Console.WriteLine($"[FLIP68] WARN frame={frame} worker={assignedWorker.UnitID} role={assignedWorker.Role} has no mining target — no book seeded (no invention: assignment data missing)");
                    continue;
                }
                var mineralTag = firstTarget.ResourceUnitId;
                var book = new List<WorkerInstruction>
                {
                    GatherRow(mineralTag, 0, noCondition: false),  // 0: f0 SMART onto the assigned mineral
                    // The ENGINE owns the steady gather->return->resume cycle
                    // from here — no flip waits, no return rows, no loop
                    // jumps, no handoff waits (runs 20261117062849 /
                    // 20261117070620 / 20261117072134: every book-driven
                    // cycle re-issue fizzled eventually — zombie queued
                    // returns, missed deposit edges, heal cooldowns — and
                    // parked the worker). Vanilla auto-resume keeps the
                    // worker on this mineral; the only book job left is the
                    // bank-200 suicide.
                    BankGateWait(),                               // 1: hold until bank 200
                    AttackRow(hatchTag),                          // 2
                };
                SeedBook(assignedWorker.UnitID, book, relativeFrame, $"{assignedWorker.Role}");
            }

            _seeded = true;
            Console.WriteLine($"[FLIP68] seeded 12 worker books at frame={frame} relative={relativeFrame} startIndex={startIndex} hatch={hatchTag} TA={taTag} TB={tbTag} BB={bbTag} BA={baTag} SA={saTag} YA={yaTag} YB={ybTag} SB={sbTag} W1wait=({waitX:F4},{waitY:F4}) S1start=({s1StartX:F2},{s1StartY:F2}) W7start=({w7StartX:F2},{w7StartY:F2}) W8move=({w8MoveX:F2},{w8MoveY:F2}) W9start=({w9StartX:F2},{w9StartY:F2}) W9thru=YB-SMH({w9ThruX:F2},{w9ThruY:F2}) W10move=({w10MoveX:F2},{w10MoveY:F2}) W10thru=YA-SMH({w10ThruX:F2},{w10ThruY:F2})");
        }

        private void SeedBook(ulong unitTag, List<WorkerInstruction> book, int relativeFrame, string label)
        {
            var state = new RuntimeWorkerState { UnitTag = unitTag };
            state.LoadInstructions(Set, book, relativeFrame);
            Settings.RuntimeWorkers[unitTag] = state;
            Console.WriteLine($"[FLIP68] book {label}: worker={unitTag} rows={book.Count}");
            // owner spec 2026-11-20 13:22 rerun diagnosis: dump every seeded row
            // (command / relative frame / target / point / flags) so a booked
            // delay can be verified against what the executor actually holds.
            for (var i = 0; i < book.Count; i++)
            {
                var r = book[i];
                Console.WriteLine($"[FLIP68] row {label} [{i}] cmd={r.Command} rf={r.RelativeFrame} tgt={r.TargetId} pt={r.Point} lx={r.LiteralX} ly={r.LiteralY} tol={r.PositionTolerance} nc={r.NoCondition} q={r.Queue} gate={r.GateWorkerTag} reqBump={r.RequirePriorBumpFrame}");
            }
        }

        // owner spec 2026-11-19 19:25 "a little stair step test" — 6-S2 mines
        // SB, BB, BA, YB from three stopped stand points per mineral; the
        // other 11 park out of the way (one move each, nothing after). Per
        // step: move to the stand point, let the worker come to a FULL STOP
        // (generous 90-frame gate on the SMART — "the test is not about
        // speed"), SMART the mineral, then a plain Wait row passes on the
        // game's auto-return deposit edge (cargoHandedOff) before the next
        // step's move fires. The [DRONE PICKED UP] position of each of the
        // 12 mines is the resolved stand — measure hatchery distance.
        private void SeedStairStepBooks(
            int frame,
            int relativeFrame,
            List<AssignedWorkerDto> assigned,
            ulong hatchTag,
            float hatchX,
            float hatchY,
            OrderedMineral sb, ulong sbTag,
            OrderedMineral bb, ulong bbTag,
            OrderedMineral ba, ulong baTag,
            OrderedMineral yb, ulong ybTag,
            WorkerEntryDto w1, WorkerEntryDto w2, WorkerEntryDto w3, WorkerEntryDto w4,
            WorkerEntryDto w5, WorkerEntryDto w6, WorkerEntryDto w7, WorkerEntryDto w8,
            WorkerEntryDto w9, WorkerEntryDto w10, WorkerEntryDto w11, WorkerEntryDto w12)
        {
            const int stepSmartDelay = 90; // move-issue -> SMART; worker is stopped long before this fires
            var steps = new (float West, float North)[] { (1.5f, 0.25f), (1.25f, 0.5f), (1.0f, 0.75f) };
            var testMinerals = new (OrderedMineral M, ulong Tag)[]
            {
                (sb, sbTag), (bb, bbTag), (ba, baTag), (yb, ybTag),
            };

            var stair = new List<WorkerInstruction>();
            foreach (var (mineral, tag) in testMinerals)
            {
                foreach (var (west, north) in steps)
                {
                    stair.Add(MoveRow(mineral.Position.X - west, mineral.Position.Y + north, 0));
                    stair.Add(GatherRow(tag, stepSmartDelay, noCondition: false));
                    stair.Add(DepositWaitRow());
                }
            }
            // After the 12th deposit the worker must get an ORDER on the
            // deposit frame: a holding row alone leaves it idle for one
            // frame and the game auto-resumes it back to the last mineral
            // (run stairstep2_20261119193913: 27 extra unprompted pickups,
            // bank hit 200, parked books released). Park move + bank gate.
            stair.Add(MoveRow(hatchX - 2.5f, hatchY - 1.0f, 0));
            stair.Add(BankGateWait());
            SeedBook(w6.UnitTag, stair, relativeFrame, "STAIR/6-S2 SB-BB-BA-YB x 3 stopped steps");

            // Park the other 11 out of the way: one move each to a compact
            // grid SW of the hatchery (west of every mineral, off the
            // test worker's hatchery -> east-column path), then nothing.
            var parked = new (WorkerEntryDto W, string Label)[]
            {
                (w1, "W1/canon-T3"), (w2, "W2/canon-T1"), (w3, "W3/canon-T2"), (w4, "W4/canon-S3"),
                (w5, "W5/5-S1"), (w7, "W7/7-B1"), (w8, "W8/8-B2"), (w9, "W9/9-Y2"),
                (w10, "W10/10-Y1"), (w11, "W11/11-B3"), (w12, "W12/12-Y3"),
            };
            for (var i = 0; i < parked.Length; i++)
            {
                var px = hatchX - 2.5f - (i % 4) * 0.8f;
                var py = hatchY - 1.0f - (i / 4) * 0.8f;
                SeedBook(parked[i].W.UnitTag,
                    new List<WorkerInstruction> { MoveRow(px, py, 0), BankGateWait() },
                    relativeFrame, $"PARK/{parked[i].Label} ({px:F2},{py:F2})");
            }

            RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb, bb, ba, yb });
            Console.WriteLine($"[STAIR] seeded at frame={frame}: 6-S2 stair rows={stair.Count} (12 mines), 11 parked");
        }

        // Plain ungated Wait: holds the book until the next cargo deposit
        // edge (the executor's cargoHandedOff pass), i.e. until the game's
        // auto-return after a mine completes.
        private static WorkerInstruction DepositWaitRow()
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
            };
        }

        private static void RewriteTargets(
            List<AssignedWorkerDto> assigned,
            ulong unitTag,
            ulong hatchTag,
            IEnumerable<OrderedMineral> minerals)
        {
            var entry = assigned.FirstOrDefault(w => w != null && w.UnitID == unitTag);
            if (entry == null)
            {
                return;
            }
            entry.TownHallUnitID = hatchTag;
            entry.Mti = 0;
            entry.MiningTargets = minerals
                .Where(m => m != null && m.UnitTag != 0)
                .Select(m => new MiningTargetDto
                {
                    ResourceLabel = m.FinalLabel ?? string.Empty,
                    ResourceUnitId = m.UnitTag,
                    TownHallUnitId = hatchTag,
                    ResourcePosition = m.Position,
                    HarvestPoint = m.HarvestPoint,
                    SmHarvestPoint = m.SmHarvestPoint,
                    ReturnPoint = m.ReturnPoint,
                    SmReturnPoint = m.SmReturnPoint,
                    IsInitialMineralAssignment = true,
                })
                .ToList();
        }

        private void LogPending(int frame, string why)
        {
            if (!_seedPendingLogged)
            {
                _seedPendingLogged = true;
                Console.WriteLine($"[FLIP68] seed pending frame={frame}: {why}");
            }
        }

        private static WorkerInstruction GatherRow(ulong mineralTag, int relativeFrame, bool noCondition)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Gather,
                Point = WorkerInstructionPoint.Harvest,
                TargetId = mineralTag,
                RelativeFrame = relativeFrame,
                NoCondition = noCondition,
                AbilityIdOverride = (int)Abilities.SMART,
            };
        }

        private static WorkerInstruction MoveRow(float x, float y, int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Move,
                Point = WorkerInstructionPoint.None,
                LiteralX = x,
                LiteralY = y,
                RelativeFrame = relativeFrame,
            };
        }

        // owner spec 2026-11-20 10:40 (JIT first-return stop bump, final
        // shape): role 1 flips and gets its OWN move to the return move-thru
        // from its own book (nothing removed, nothing re-issued cross-book);
        // role 3 is STOPPED at its position — the exact SMH stand it parked
        // at, i.e. role 1's position — so role 1's outbound walk collides
        // with the planted role 3 and moves faster than without the bump
        // (the CCA stop-bump physics: the moving worker bounces off the
        // planted one at cruise). The row is a plain ability-0 Stop on ROLE
        // 3 ITSELF at the flip frame. (The 10:00 engine-stop-on-role-1
        // variant was tested and reverted — run 20261120101159: it stranded
        // role 1 ~20f on a dangling queued return, to-B +6..+16f.)
        // Point stays JitBumpRole1Live so the row resolves on role 1's live
        // position (viz) and the recorded bump frame still gates the
        // post-bump SMART to the NEXT frame.
        private static WorkerInstruction BumpStopRow(int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Stop,
                Point = WorkerInstructionPoint.JitBumpRole1Live,
                RelativeFrame = relativeFrame,
            };
        }

        // owner spec 2026-11-20 12:59: the bump must make ROLE 1 move faster —
        // a Stop on a stationary role 3 exerts no force (measured: T1's f76
        // position identical to 0.003u with and without the stop bump). The
        // push variant: role 3 MOVES onto role 1's live position at the flip
        // frame so the collision accelerates role 1 toward the hatchery.
        // Point = JitBumpRole1Live (resolves role 1's live position); the
        // recorded bump frame still gates the post-bump SMART to the NEXT
        // frame. FIRST return only.
        private static WorkerInstruction BumpMoveRow(int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Move,
                Point = WorkerInstructionPoint.JitBumpRole1Live,
                RelativeFrame = relativeFrame,
            };
        }

        // owner spec 2026-11-20 11:14 (JIT first-return stop bump): role 3's
        // park point nudged from the SMH toward the mineral center by
        // `step` units — "a tiny bit closer to the mineral before the stop".
        // The four teams test slightly increasing steps in one run. If the
        // nudged point is inside the mineral footprint the worker stands at
        // the closest legal cell, i.e. pressed against the face — still
        // closer than the SMH.
        private static (float X, float Y) CloserToMineral(OrderedMineral m, float step)
        {
            var sx = m.SmHarvestPoint.X;
            var sy = m.SmHarvestPoint.Y;
            var dx = m.Position.X - sx;
            var dy = m.Position.Y - sy;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f)
            {
                return (sx, sy);
            }
            return ((float)(sx + dx / len * step), (float)(sy + dy / len * step));
        }

        // owner spec 2026-11-20 17:02: the JIT return point for a mineral
        // pair — the ONE hatchery-rim point P minimizing the two-leg total
        // (A -> P -> B and B -> P -> A): P sits on the hatchery ->
        // midpoint(A,B) ray at the closest-legal-stand radius. Both workers
        // of the pair return cargo at THIS point; never the hatchery center
        // (an in-footprint point — run 20261120132907's +27f deposit slip).
        private static (float X, float Y) JitPairReturnPoint(OrderedMineral a, OrderedMineral b, float hatchX, float hatchY, float radius)
        {
            var mx = (a.Position.X + b.Position.X) / 2f;
            var my = (a.Position.Y + b.Position.Y) / 2f;
            var dx = mx - hatchX;
            var dy = my - hatchY;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f)
            {
                return (hatchX, hatchY - radius);
            }
            return ((float)(hatchX + dx / len * radius), (float)(hatchY + dy / len * radius));
        }

        // owner spec 2026-11-20 13:08: a point on the mineral -> SMH ray at
        // `dist` units out from the mineral center (toward the hatchery).
        // The 13:08 chase park: role 3 stands BETWEEN the mineral and the
        // SMH so its flip-frame move to the SMH chases role 1 from behind.
        private static (float X, float Y) MineralRayPoint(OrderedMineral m, float dist)
        {
            var cx = m.Position.X;
            var cy = m.Position.Y;
            var dx = m.SmHarvestPoint.X - cx;
            var dy = m.SmHarvestPoint.Y - cy;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f)
            {
                return (cx, cy);
            }
            return ((float)(cx + dx / len * dist), (float)(cy + dy / len * dist));
        }

        // Moving-pass test (run 20261120164800): a point on the SMH ->
        // hatchery ray at `dist` units out from the SMH (toward the
        // hatchery) — the north staging point for 1-T3's timed southbound
        // walk. South staging is impossible: TA's footprint (1.125u radius)
        // covers every hatchery-line point behind 2-T1's flip stand.
        private static (float X, float Y) HatchRayPoint(OrderedMineral m, float hatchX, float hatchY, float dist)
        {
            var sx = m.SmHarvestPoint.X;
            var sy = m.SmHarvestPoint.Y;
            var dx = hatchX - sx;
            var dy = hatchY - sy;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f)
            {
                return (sx, sy);
            }
            return ((float)(sx + dx / len * dist), (float)(sy + dy / len * dist));
        }

        // Moving-pass test (run 20261120164800): an un-gated Wait holding
        // the book until an ABSOLUTE frame (RequireFrame), then passing and
        // anchoring InstructionStartFrame — the timed-walk start latch.
        private static WorkerInstruction FrameWait(int requireFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireFrame = requireFrame,
            };
        }

        // owner spec 2026-11-20 09:37: the post-bump harvest SMART — gated on
        // the bump move having executed on a STRICTLY EARLIER frame (the
        // engine's RequirePriorBumpFrame), not on a relative frame, so pass
        // interleaving can never fire it same-frame as the stop bump.
        private static WorkerInstruction PostBumpGatherRow(ulong mineralTag)
        {
            var row = GatherRow(mineralTag, 0, noCondition: false);
            row.RequirePriorBumpFrame = true;
            return row;
        }

        // owner spec 2026-11-20 13:38 (chase bump correction): the 13:08
        // chase move is "3 to the SMH" — the SMART may not cancel the walk.
        // rf=-1 (no frame gate) + a literal SMH point + a tight tolerance:
        // the row can only pass on positionSatisfied, i.e. 1-T3 has ARRIVED
        // at the SMH. The tolerance (0.07u) sits strictly inside the
        // measured 0.102u park->SMH gap so the SMART can never fire before
        // the chase completes, and RequirePriorBumpFrame keeps it off the
        // bump frame itself. The orderless-on-arrival self-heal converges
        // on the same frame if the worker's move order drops first.
        private static WorkerInstruction ChaseArrivalGatherRow(ulong mineralTag, float x, float y)
        {
            var row = GatherRow(mineralTag, -1, noCondition: false);
            row.LiteralX = x;
            row.LiteralY = y;
            row.PositionTolerance = 0.07f;
            row.RequirePriorBumpFrame = true;
            return row;
        }

        // owner spec 2026-11-24 17:58: 4-S3/11-B3/12-Y3 learn 1-T3's champion
        // press-pin (owner sweep 2026-11-20 20:27-20:38, Worker Mining
        // Knowledge.md). Stack = role 1's measured flip stand at flip-42;
        // press = 0.25u toward the mineral center with the -0.16 lateral
        // champion offset at flip-38 — an unreachable, in-footprint point, so
        // the engine grinds role 3 to a halt nose-on-mineral and the press
        // itself is the freeze (no stop row). SMART at flip+11 with
        // PositionTolerance = 0 (REQUIRED: the press cell is within 0.25u of
        // the harvest point — the default tolerance would fire it early).
        // Book is TERMINAL after the SMART, same as 1-T3's champion: the
        // engine owns role 3's steady cycle afterward. Lateral -0.16 is the
        // TA champion; the per-mineral sweep (20:27-20:38) starts from it —
        // mirrored spots may want the opposite sign.
        private static void AppendJitPinCells(List<WorkerInstruction> book, OrderedMineral mineral, ulong mineralTag, float standDx, float standDy, int role1FlipFrame)
        {
            var standX = mineral.Position.X + standDx;
            var standY = mineral.Position.Y + standDy;
            var pdx = mineral.Position.X - standX;
            var pdy = mineral.Position.Y - standY;
            var plen = Math.Sqrt(pdx * pdx + pdy * pdy);
            const double pinPressLateral = -0.16;  // jitplant champion lateral
            var pressX = (float)(standX + pdx / plen * 0.25 - pdy / plen * pinPressLateral);
            var pressY = (float)(standY + pdy / plen * 0.25 + pdx / plen * pinPressLateral);
            book.Add(MoveRow(standX, standY, role1FlipFrame - 42));              // stack onto role 1's flip stand
            book.Add(MoveRow(pressX, pressY, role1FlipFrame - 38));              // press 0.25u toward center — natural freeze
            var pinSmart = GatherRow(mineralTag, role1FlipFrame + 11, noCondition: false);  // SMART flip+11 (kick preserved, earliest safe)
            pinSmart.PositionTolerance = 0f;
            book.Add(pinSmart);
        }

        // owner spec 2026-11-25 17:39 (pin/burst chain): the burster's press
        // cell — the burstee's MEASURED flip stand + 0.25u toward the mineral
        // center with the jitplant champion lateral (-0.16, owner sweep
        // 2026-11-20 20:27-20:38). In-footprint: the engine grinds the burster
        // to a halt nose-on-mineral between the burstee and the mineral (the
        // 19:16 blocked-path mechanic), so when the burstee's flip-frame move
        // (its own book) drives into the planted burster, the separation
        // force kicks the burstee along its move line. The lateral is the
        // sweep dimension for the new B-direction exits (the -0.16 champion
        // was tuned for the hatchery-direction exit).
        private static (float X, float Y) ChainPressPoint(OrderedMineral mineral, float standX, float standY)
        {
            const double chainPressLateral = -0.16;  // jitplant champion lateral — v1 for all four kicks
            var dx = mineral.Position.X - standX;
            var dy = mineral.Position.Y - standY;
            var len = Math.Sqrt(dx * dx + dy * dy);
            return ((float)(standX + dx / len * 0.25 - dy / len * chainPressLateral),
                    (float)(standY + dy / len * 0.25 + dx / len * chainPressLateral));
        }

        // owner spec 2026-11-25 17:39 (pin/burst chain) STAY variant, ORDERLESS
        // PRESS revision owner 2026-11-26 09:13 "change what is different":
        // the burster's own A-mineral deposit edge fires the plant walk (rf0)
        // and NOTHING ELSE until the post-bump SMART. The timed self-stop
        // (RecordBumpFrame, the 10:40 final shape) was REMOVED — pasplit37
        // per-frame WPOS proved a STOPPED burster absorbs the separation
        // impulse as its own displacement (1-T3 shoved W f179, T1 left from
        // standstill 0.122/f) instead of converting it into the burstee's
        // launch. The JIT champion kicks (jitplant1 orderless, jitpress1
        // press-grind-halt with NO stop row) launched 2-T1 at 0.175-0.178/f
        // cruise-from-step-one; the one stopped JIT variant (jitplant2)
        // hooked west and lost 2-3f. Here the press point is unreachable and
        // in-footprint, so the ENGINE grinds the orderless burster to a halt
        // nose-on-mineral as a MOVABLE body — the impulse then ejects the
        // burster and the burstee keeps the momentum. RecordBumpFrame moved
        // onto the press MoveRow itself: it executes on the deposit edge,
        // long before the SMART's RequireFrame floor, so the
        // RequirePriorBumpFrame gate is satisfied without any stop command.
        // The kick itself is physical: the burstee's flip-frame return move
        // (manifestation lag ~8f, pasplit13) collides with the planted,
        // NOT-YET-HARVESTING burster — owner lesson 2026-11-20 20:51: a
        // pre-manifest burster SMART anchors it and kills the kick (the
        // burster must be an un-anchored obstacle), and pasplit13 confirmed
        // it: 1-T3/10-Y1 SMARTed 2-9f BEFORE the burstee's move manifested
        // and both burstees slid through the burster with zero impulse. The
        // burster then owns the A mineral solo (AppendCycle + standard loop
        // tail). No PickupAtTargetWait for the burst gate: the pickup latch
        // is per (worker, mineral) and one-shot — it would release on the
        // burstee's FIRST pickup (~f69), 100f early; the absolute RequireFrame
        // floors replace it. Press geometry: the press sits on the MINERAL
        // side of the burstee's stand (toward the mineral center) — the
        // separation impulse then pushes the burstee AWAY from the mineral,
        // i.e. onto its return line (the jitplant champion geometry, owner
        // 19:16).
        private void AppendChainStayCell(
            List<WorkerInstruction> book, OrderedMineral aMineral, ulong aTag,
            float standX, float standY, int smartFrame,
            float hatchX, float hatchY, ulong hatchTag)
        {
            var (pressX, pressY) = ChainPressPoint(aMineral, standX, standY);
            var press = MoveRow(pressX, pressY, 0);   // plant walk, fires on the burster's deposit edge
            press.RecordBumpFrame = true;             // records the bump frame for the post-bump SMART gate (was the stop row's job)
            book.Add(press);
            var postBump = PostBumpGatherRow(aTag); // harvest SMART — held OFF the kick window
            postBump.RequireFrame = smartFrame;     // absolute floor ~ burstee flip + 8 (after the move manifests)
            book.Add(postBump);
            var flipIdx = book.Count;
            AppendCycle(book, aTag, aMineral, hatchX, hatchY);
            AppendChainLoopTail(book, aTag, aMineral, flipIdx, hatchTag, hatchX, hatchY);
        }

        // owner spec 2026-11-26 05:09 (yellow builder maneuver): the POOL
        // BUILD TAIL for the kicked yellow worker (12-Y3 in this test).
        // Called with the book parked at the kicked cycle's HandoffWait —
        // the deposit edge — so every row here fires with the builder
        // EMPTY (5 minerals already delivered).
        // owner spec 2026-11-26 05:09 (yellow builder maneuver, POOL LEG):
        // after the builder DEPOSITS its 5 minerals it takes the SHORTEST
        // walk to the pool — a move-THRU 1.5u PAST the pool along the
        // DEPOSIT→POOL line, and a move-thru point is NOT a destination:
        // the worker cruises at speed and is never allowed to decelerate
        // into it. One frame before it would pass by the pool it gets the
        // move to the pool: IdleWait (pool, tol ~0.3 — ≈1 frame of cruise)
        // passes just before the pool and the pool move fires rf1 ALONE
        // (the pasplit25-27 cascade law — same-frame MOVE+MOVE fights
        // unpredictably). The thru point MUST extend the deposit→pool
        // bearing: pasplit29 aimed it straight north from the pool instead,
        // the path from the hatchery's east rim missed the pool by 0.5u
        // laterally, the 0.25 IdleWait never passed, and the builder froze
        // AT the thru point. Then the bank wait ("the shortest amount of
        // time that can be coordinated by all 12 workers to reach bank
        // 200") and the build. Chains off AppendCycle's terminal
        // HandoffWait — the deposit edge — so the builder walks to the
        // pool EMPTY (no miner goes to the pool holding a mineral).
        private static void AppendYellowPoolBuildTail(
            List<WorkerInstruction> book, ulong aTag,
            float poolX, float poolY, float depositX, float depositY)
        {
            var thruDx = poolX - depositX;                                   // the deposit→pool bearing, extended 1.5u PAST the pool
            var thruDy = poolY - depositY;
            var thruLen = (float)Math.Sqrt(thruDx * thruDx + thruDy * thruDy);
            var thruX = poolX + thruDx / thruLen * 1.5f;
            var thruY = poolY + thruDy / thruLen * 1.5f;
            book.Add(MoveRow(thruX, thruY, 1));      // move-THRU past the pool — cruise through, never a destination
            book.Add(IdleWait(poolX, poolY));        // ~1 frame before passing the pool (the path crosses the pool point)
            book.Add(MoveRow(poolX, poolY, 1));      // the pool move — fires ALONE, no deceleration
            book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireMinerals = BabySharkMiningManager.SpawningPoolBuildMinerals,
            });
            book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.BuildSpawningPool,
                TargetId = aTag,
                NoCondition = true,
            });
        }

        // owner spec 2026-11-25 17:39 (pin/burst chain) VISIT variant: same
        // plant, but the burster does NOT harvest the burstee's A mineral —
        // it holds the press until `leaveFrame` (~ burstee flip - 3) and
        // walks back to its own B mineral (an absolute RequireFrame floor on
        // the Move row holds the book; the 10-22 jitRMFineTune floor idiom),
        // then an arrival-gated in-place SMART (the paswap one-shot-gather
        // shape, tolerance 0.75) re-engages. The kick is likewise physical.
        private void AppendChainVisitCell(
            List<WorkerInstruction> book, OrderedMineral aMineral,
            float standX, float standY, int leaveFrame,
            ulong backTag, OrderedMineral backMineral,
            float hatchX, float hatchY, ulong hatchTag)
        {
            var (pressX, pressY) = ChainPressPoint(aMineral, standX, standY);
            book.Add(MoveRow(pressX, pressY, 0));   // plant walk, fires on the burster's deposit edge
            var (backThruX, backThruY) = UseHarvestMoveThru
                ? HarvestThruPoint(backMineral, HarvestThruOffset)
                : (backMineral.SmHarvestPoint.X, backMineral.SmHarvestPoint.Y);
            var leave = MoveRow(backThruX, backThruY, 0);   // owner 2026-11-26 08:07: move-thru home leg under UseHarvestMoveThru
            leave.RequireFrame = leaveFrame;        // hold the press until just before the burstee's flip
            book.Add(leave);
            var backGather = GatherRow(backTag, -1, noCondition: false);  // arrival-gated in-place SMART
            backGather.PositionTolerance = 0.75f;
            book.Add(backGather);
            var flipIdx = book.Count;
            AppendCycle(book, backTag, backMineral, hatchX, hatchY);
            AppendChainLoopTail(book, backTag, backMineral, flipIdx, hatchTag, hatchX, hatchY);
        }

        // owner spec 2026-11-25 17:39 (pin/burst chain) BURSTEE variant.
        // pasplit13 post-mortem (this exact shape, v1): the burstee is
        // CARRYING at its flip — a Gather SMART issued while carrying
        // auto-converts to a return trip (observed: 2-T1's TB SMART at f224
        // manifested as ability 1184, the FlipWait false-passed on it, and
        // T1's whole TB engagement slipped +60f, deposit f254 vs champion
        // f200). The switch must therefore RETURN FIRST, exactly like the
        // proven JIT A/B switch (flip -> return move-thru -> deposit -> B
        // leg). Bonus: the kick now accelerates the RETURN leg — the
        // jitplant-proven direction — so the champion -0.16 press lateral
        // applies as-is. The B-leg arrival-gated in-place SMART (tol 0.75,
        // paswap shape) is the level-2 plant on the incumbent B worker: it
        // holds the burstee on the incumbent's stand, send-gated while the
        // incumbent mines, and fires at the incumbent's flip (the owner's
        // "the worker that switches to the B mineral then bursts the
        // current B worker back to the hatchery — a chain burst").
        private void AppendChainBursteeSwitch(
            List<WorkerInstruction> book, ulong aTag, OrderedMineral aMineral, ulong bTag, OrderedMineral bMineral,
            float hatchX, float hatchY, ulong hatchTag,
            int launchMoveFrame = -1, float launchLateral = 0f, int[] plantRetryFrames = null)
        {
            var (retX, retY, _) = ReturnMoveThru(aMineral, hatchX, hatchY);
            if (launchLateral != 0f)
            {
                // owner spec 2026-11-26 11:25 "if it is traveling faster then
                // the next leg needs to be as short as possible": the kicked
                // burstee leaves with eastward lateral drift from the
                // separation impulse (pasplit38 WPOS: x peaks 127.353 vs the
                // aim line's 127.130 mid-leg, ~0.28u out and back — a
                // ~0.35u path penalty). Shift the launch move-thru WEST
                // (perpendicular to the stand→thru line) so the drift lands
                // ON the shortest stand→hatchery line instead of bending off
                // it. Sign convention: launchLateral > 0 = west.
                var (sx, sy) = ReturnLegStartPoint(aMineral);
                var dx = retX - sx;
                var dy = retY - sy;
                var len = Math.Sqrt(dx * dx + dy * dy);
                var px = -dy / len;
                var py = dx / len;
                if (px > 0) { px = -px; py = -py; }   // force the west-pointing normal
                retX += (float)(px * launchLateral);
                retY += (float)(py * launchLateral);
            }
            var launchMove = MoveRow(retX, retY, 0);   // fires ON the flip edge — the kicked return move-thru
            // owner spec 2026-11-26 08:40 (teal burst fix): with the burstee
            // given a remain-SMART on the flip edge, hold the launch move to
            // an ABSOLUTE floor (T1: chainT1SecondFlip+1 = f171) so it fires
            // ALONE the frame after the SMART instead of stacking on the
            // pickup edge (the stack left T1 standing the 8-frame post-flip
            // window and killed the kick). Default -1 = the old flip-edge
            // shape for the other burstees.
            if (launchMoveFrame >= 0)
            {
                launchMove.RequireFrame = launchMoveFrame;
            }
            book.Add(launchMove);
            book.Add(ReturnRow(aTag));                 // queued SMART return
            book.Add(HandoffWait());                   // deposit edge (~200, champion timing)
            // owner spec 2026-11-26 08:07: the B leg is a move-THRU to the
            // SMH-ray point under UseHarvestMoveThru (cruise through, never a
            // destination deceleration) — the arrival-gated plant SMART below
            // still fires at the face and parks nose-on when B is busy.
            if (UseHarvestMoveThru)
            {
                var (bThruX, bThruY) = HarvestThruPoint(bMineral, HarvestThruOffset);
                book.Add(MoveRow(bThruX, bThruY, 0));          // fires on the deposit edge — the B-leg move-thru
            }
            else
            {
                book.Add(MoveRow(bMineral.SmHarvestPoint.X, bMineral.SmHarvestPoint.Y, 0));  // fires on the deposit edge — the B leg
            }
            // owner spec 2026-11-25 19:27 "park on the busy worker, wait for
            // the Smart" — IMPLEMENTATION NOTE (pasplit19/20 post-mortem):
            // an explicit RequireHarvestFrames=32 wait HOLDS THROUGH THE
            // FREE WINDOW: the mineral's ACTIVE-harvester frame count reads
            // 0 for the entire incumbent return walk (pickup -> re-attach,
            // ~79 frames on this build), so the SMART landed ~9 frames
            // AFTER the incumbent's re-attach, was spacing-rejected, and the
            // pickups slipped 54-95 frames (363/344/351 vs champion
            // 268/290/274). The proven plant is the champion's
            // arrival-gated in-place SMART: the position gate keeps the row
            // (and the worker parked at the stand) until the incumbent's
            // flip-window physics admit the attach. The send gate
            // (noCondition:false = the owner's 32-frame release lead) stays.
            var plant = GatherRow(bTag, -1, noCondition: false);  // arrival-gated in-place SMART on B
            plant.PositionTolerance = 0.75f;
            book.Add(plant);
            if (plantRetryFrames != null)
            {
                // owner spec 2026-11-26 12:00 (metric = role-1 on B ASAP):
                // pasplit38 telemetry showed the parked burstee's pending
                // harvest is NOT admitted when the mineral physically clears
                // (TB free from ~f204) — it attaches only ~7f AFTER the
                // incumbent RETURNS and re-claims the stand (T1 parked f223,
                // T2 returned f262, attach f269). Re-attempt the plant SMART
                // at fixed absolute floors inside the free window to learn
                // WHICH side gates admission: if the retries ISSUE but the
                // attach stays put, the ENGINE admission is incumbent-gated;
                // if a retry is admitted early, the attach moves and the
                // pickup gains ~40f. Same-mineral re-SMARTs are the owner's
                // 2026-11-23 16:31 proven idiom (per-frame re-harvest), so an
                // accidental fire after attach is a no-op, not a harvest
                // reset. T1 only (one leg at a time).
                foreach (var f in plantRetryFrames)
                {
                    var retry = GatherRow(bTag, -1, noCondition: false);
                    retry.PositionTolerance = 0.75f;
                    retry.RequireFrame = f;
                    book.Add(retry);
                }
            }
            var flipIdx = book.Count;
            AppendCycle(book, bTag, bMineral, hatchX, hatchY);
            AppendChainLoopTail(book, bTag, bMineral, flipIdx, hatchTag, hatchX, hatchY);
        }

        // owner spec 2026-11-25 17:39: the standard post-cycle loop tail —
        // one-shot re-gather (rf2, deposit edge +2), the bank-200 suicide
        // gate IN the loop path (owner 2026-11-24 07:24), the loop back to
        // `flipIdx` (the last AppendCycle's FlipWait — blocks ~90f on the
        // pickup edge, no re-fire storm), and the terminal attack row (LAST,
        // owner 2026-11-19: nothing after the attack).
        // owner spec 2026-11-26 08:07 (owner's diagnosis "you are not doing
        // Move thru commands to make the legs as fast as possible and that is
        // why the workers are not in position to burst"): with
        // UseHarvestMoveThru the loop re-gather becomes the proven 11-19
        // champion shape — outbound MOVE-thru to the SMH-ray point (cruise
        // through, never a destination) + onset-1 SMART harvest (the same
        // shape as AppendPatternTail's harvest-thru branch), so every
        // re-engage leg is leg-maximized, not a bare SMART the engine walks
        // in from the hatchery.
        private void AppendChainLoopTail(List<WorkerInstruction> book, ulong xTag, OrderedMineral xMineral, int flipIdx, ulong hatchTag, float hatchX, float hatchY)
        {
            if (UseHarvestMoveThru)
            {
                var (thruX, thruY) = HarvestThruPoint(xMineral, HarvestThruOffset);
                book.Add(MoveRow(thruX, thruY, 2));                    // outbound move-thru, deposit edge +2
                var aimLen = Math.Sqrt((thruX - hatchX) * (thruX - hatchX) + (thruY - hatchY) * (thruY - hatchY));
                var delay = Math.Max(2, (int)((aimLen - ClosestStandOffset) / DroneCruisePerFrame) - 1);
                book.Add(GatherRow(xTag, delay, noCondition: false));  // SMART harvest, onset-1 of the thru arrival
            }
            else
            {
                book.Add(GatherRow(xTag, 2, noCondition: false));   // loop re-gather, deposit edge +2
            }
            var gateIndex = book.Count;
            book.Add(GateJump(gateIndex + 2));                  // bank-200 suicide gate -> attack
            book.Add(LoopJump(flipIdx));                        // normal cycle -> FlipWait
            book.Add(AttackRow(hatchTag));                      // gateIndex + 2: terminal suicide, LAST row
        }

        // owner spec 2026-11-20 06:15 (JIT first-return stop bump): holds the
        // book until the gate worker's PICKUP EDGE at the row's TargetId
        // mineral — the physical flip moment, the same frame the gate
        // worker's own book gives it the move to the hatchery. The proximity
        // filter (executor, 2u of the mineral) keeps a JIT role 1's earlier
        // B-mineral pickup from latching the gate.
        private static WorkerInstruction PickupAtTargetWait(ulong gateWorkerTag, ulong mineralTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                GateWorkerTag = gateWorkerTag,
                GateWorkerPickupAtTarget = true,
                TargetId = mineralTag,
            };
        }

        // CASCADE SAFETY (pasplit25): a bare Wait row (no gates) passes on
        // ANY frame — it cannot serialize two move rows (rf is ABSOLUTE from
        // InstructionStartFrame=0, not relative to the row in front), and
        // the ability gate cannot see a halt either: an orderless worker
        // reads CurrentAbilityId = -1 (ObservationManager: no orders → -1,
        // never 0 — the first IdleWait revision stalled 11-Y1 frozen at the
        // approach from f270 on, pool never built). The serializer that
        // DOES work is the generic position check (BabySharkMiningManager
        // positionSatisfied): a Wait carrying LiteralX/LiteralY + a
        // PositionTolerance passes when the worker arrives WITHIN tol of
        // the point. Each leg's move is bracketed by IdleWait(its target):
        // the following move's rf=1 then fires ALONE in its own cascade
        // step. The owner's "1 frame before the halt, no deceleration"
        // micro-redirect (same-frame MOVE+MOVE, last wins) is engine-unsafe
        // (pasplit23/24) — sacrificed.
        private static WorkerInstruction IdleWait(float x, float y)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                Point = WorkerInstructionPoint.None,
                LiteralX = x,
                LiteralY = y,
                PositionTolerance = 0.25f,
            };
        }

        private static WorkerInstruction FlipWait()
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                PreviousAbilityId = GatherDrone,
                TargetAbilityId = ReturnDrone,
            };
        }

        // owner sweep 2026-11-23 12:51 "cobra kai sweep the leg": passes once
        // the mineral's ACTIVE harvester has accumulated `frames` harvest
        // frames (HarvestFrameTracker.DefaultCycleFrames = the flip). Lets a
        // cycle pre-issue the return move-thru QUEUED before the pickup edge.
        private static WorkerInstruction HarvestFramesWait(ulong mineralTag, int frames)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = mineralTag,
                RequireHarvestFrames = frames,
            };
        }

        private static WorkerInstruction HandoffWait()
        {
            // No gates: passes on the cargo-handed-off edge after the Return.
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
            };
        }

        private static WorkerInstruction GateWait(ulong gateWorkerTag)
        {
            // Holds the book until the gate worker shows the 1184 return ability.
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                GateWorkerTag = gateWorkerTag,
                GateWorkerAbilityId = ReturnDrone,
            };
        }

        private static WorkerInstruction ReturnRow(ulong mineralTag, int relativeFrame = -1)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.None,
                TargetId = mineralTag,
                RelativeFrame = relativeFrame,
                NoCondition = true,
                Queue = true,
            };
        }

        // owner spec 2026-11-27 20:43 (speed-mining returns): the exact
        // staymin SMR return rows (BuildManager 2543-2565) as flip68 rows.
        // SmrThruPoint = the mineral's SmReturnPoint + 1u along the
        // mineral-center -> SMR bearing (the cruise-THRU aim); the
        // invert-gate jump loops the second thru move until one frame from
        // the SMR; SmrPoint = the SMR itself; the queued SMART Return docks.
        private static WorkerInstruction SmrThruMoveRow(ulong mineralTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Move,
                Point = WorkerInstructionPoint.SmrThruPoint,
                TargetId = mineralTag,
                RelativeFrame = 0,
                PositionTolerance = 0f,
                Queue = false,
            };
        }

        private static WorkerInstruction SmrArrivalGateJumpRow(ulong mineralTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                Point = WorkerInstructionPoint.SmrArrivalGate,
                TargetId = mineralTag,
                InvertGate = true,
                JumpToPreviousRow = true,
            };
        }

        // owner spec 2026-11-27 21:19 (S1/S2 + S2/T2 return crossings):
        // InvertGate jump holding the outbound SMART mineral walk (the
        // previous row) until the worker has crossed the inbound partner —
        // see WorkerInstructionPoint.WorkerCrossOutGate.
        private static WorkerInstruction CrossOutGateJumpRow(ulong mineralTag, ulong crossPartnerTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                Point = WorkerInstructionPoint.WorkerCrossOutGate,
                TargetId = mineralTag,
                CrossPartnerTag = crossPartnerTag,
                InvertGate = true,
                JumpToPreviousRow = true,
            };
        }

        private static WorkerInstruction SmrPointMoveRow(ulong mineralTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Move,
                Point = WorkerInstructionPoint.SmrPoint,
                TargetId = mineralTag,
                RelativeFrame = 0,
                Queue = false,
            };
        }

        // owner spec 2026-11-19 21:24 (team corridor): the ONE return
        // move-thru point shared by the whole team — the closest legal
        // stand on the hatchery -> midpoint(team A mineral, team B
        // mineral) ray. Live positions, so the NW mirror needs no
        // overrides. Leg onset is measured from the leg's actual harvest
        // stand (the SMH, the best known harvest point), not the mineral
        // center — center-based onsets fire up to ~0.9u late on the east
        // column (the 19:33 ReturnLegStartPoint note).
        private (float X, float Y) TeamCorridorPoint(OrderedMineral home, OrderedMineral alt, float hatchX, float hatchY)
        {
            var mx = (home.Position.X + alt.Position.X) / 2f;
            var my = (home.Position.Y + alt.Position.Y) / 2f;
            var dx = mx - hatchX;
            var dy = my - hatchY;
            var len = Math.Sqrt(dx * dx + dy * dy);
            var ux = (float)(dx / len);
            var uy = (float)(dy / len);
            return (hatchX + ux * ReturnThruStandOffset, hatchY + uy * ReturnThruStandOffset);
        }

        private (float X, float Y, int Delay) CorridorReturnMoveThru(OrderedMineral m, (float X, float Y) corridor)
        {
            var sx = m.SmHarvestPoint.X;
            var sy = m.SmHarvestPoint.Y;
            var dx = corridor.X - sx;
            var dy = corridor.Y - sy;
            var len = Math.Sqrt(dx * dx + dy * dy);
            var delay = Math.Max(1, (int)(len / DroneCruisePerFrame) - ReturnSmartLeadFrames); // onset-lead, same as ReturnMoveThru
            return (corridor.X, corridor.Y, delay);
        }

        // owner spec 2026-11-19: one full book-driven mining cycle on one
        // mineral — flip wait (pickup edge), return move-thru, SMART return
        // at onset-1 while cruising, handoff wait (deposit edge). The
        // proven W2/W3 loop row pattern.
        private void AppendCycle(List<WorkerInstruction> book, ulong mineralTag, OrderedMineral mineral, float hatchX, float hatchY, (float X, float Y)? corridorPoint = null, bool moveToHatch = false, int returnDelay = -1, int returnLeadFrames = 0, int returnSmartDelay = 0)
        {
            if (UseSpeedMiningReturns)
            {
                // owner spec 2026-11-27 20:43 "change the returns to the
                // Speed mining returns": the proven staymin SMR return leg
                // (BuildManager 2535-2565) — the flip-edge Move THRU the
                // mineral's SmReturnPoint keeps the worker at cruise (no rim
                // decel), the arrival-gate jump loops the thru move until one
                // frame out, then Move to the SMR + queued SMART Return
                // docks. Supersedes the corridor/ReturnMoveThru aim point.
                book.Add(FlipWait());
                book.Add(SmrThruMoveRow(mineralTag));
                book.Add(SmrThruMoveRow(mineralTag));       // loop-back target of the gate jump
                book.Add(SmrArrivalGateJumpRow(mineralTag));
                book.Add(SmrPointMoveRow(mineralTag));
                book.Add(ReturnRow(mineralTag));            // queued SMART Return — chains behind the SMR move
                book.Add(HandoffWait());
                return;
            }
            var (srcX, srcY, srcDelay) = corridorPoint.HasValue
                ? CorridorReturnMoveThru(mineral, corridorPoint.Value)
                : ReturnMoveThru(mineral, hatchX, hatchY);
            // owner spec 2026-11-20 13:08: the move may aim at the hatchery,
            // but the SMART-return onset keeps the ORIGINAL leg timing — a
            // longer booked delay just delays the queued return's manifest
            // (chase run 20261120131237: onset f97 -> deposit f124, +27f).
            // owner report 2026-11-21 07:52: the rf-delayed return leaves a
            // window after the flip where the book's only hold on the worker
            // is the one move-thru row — external code re-gathers the mineral
            // in that window (3-T2 re-mined TB after its f79 flip). The
            // proven W2 champion shape chains the queued return ON the flip
            // frame (rf=-1): no uncommanded window, and the 13:08 law says
            // the earlier issue can only move the manifest earlier.
            var retX = moveToHatch ? hatchX : srcX;
            var retY = moveToHatch ? hatchY : srcY;
            if (returnLeadFrames > 0)
            {
                // owner sweep 2026-11-23 12:51 "cobra kai sweep the leg": the
                // leg audit showed an 8-frame post-flip stand on every return
                // (the flip-frame non-queued MOVE never manifests; the queued
                // SMART return drives the leg from zero speed). Pre-issue the
                // return move-thru QUEUED when the active harvester reaches
                // cycle-N frames: a queued order sits behind the in-progress
                // harvest and manifests the INSTANT it completes, so the
                // worker starts cruising at the flip with no stand. The
                // FlipWait stays as the exact pickup-edge gate for the
                // queued return SMART behind the move.
                book.Add(HarvestFramesWait(mineralTag, HarvestFrameTracker.DefaultCycleFrames - returnLeadFrames));
                var leadMove = MoveRow(retX, retY, 0);
                leadMove.Queue = true;
                book.Add(leadMove);
            }
            else
            {
                book.Add(FlipWait());
                book.Add(MoveRow(retX, retY, 0));              // return move-thru, fires on the pickup edge
                if (returnSmartDelay > 0)
                {
                    // owner sweep 2026-11-23 (retlead post-mortem): the flip-frame
                    // MOVE issued in the SAME ACTION as the queued SMART Return is
                    // silently dropped (one order per unit per step keeps the last),
                    // and the retlead pre-issue proved the 8-frame post-pickup
                    // window cannot be beaten by issue timing. Split the issue:
                    // the MOVE gets the flip frame ALONE, the SMART Return queues
                    // behind it M frames later — tests whether the window was the
                    // same-action overwrite (MOVE manifests instantly, big win).
                    var splitRet = ReturnRow(mineralTag, -1);
                    splitRet.RelativeFrame = returnSmartDelay;
                    book.Add(splitRet);
                }
                else
                {
                    book.Add(ReturnRow(mineralTag, returnDelay));  // queued SMART return — chains on the flip frame unless a delay override is given
                }
            }
            if (returnLeadFrames > 0)
            {
                // The lead branch above added the HarvestFramesWait + queued
                // lead MOVE but no return row of its own; the else branch
                // already added its ReturnRow (a second one here would
                // duplicate the queued SMART at defaults — freeze126 books
                // ran one row fat on every worker until this guard).
                book.Add(ReturnRow(mineralTag, returnDelay));
            }
            book.Add(HandoffWait());
        }

        // owner spec 2026-11-23 06:55 (Pattern A burst swap): after the
        // role-3 worker's FIRST A-mineral cargo return it swaps permanently
        // to the team's B mineral. The tail fires off the A cycle's
        // HandoffWait (the deposit edge): the move row walks to the B SMH
        // stand — role 3 arrives while role 2 is mid-cycle and stands solid
        // against it (the press); the rf2 B gather is never in the
        // deposit-edge frame-chain and the send gate holds it while role 2
        // mines. Role 2's flip-frame move + the press is the kick toward
        // the hatchery (the measured rim-press mechanic: T1 reached the
        // hatchery 13f earlier). Then plain B cycles, loop forever.
        private int AppendRole3BurstSwapTail(List<WorkerInstruction> book, ulong bTag, OrderedMineral b, ulong hatchTag, float hatchX, float hatchY, bool appendLoopJump = true, int gatherRf = 2)
        {
            book.Add(MoveRow(b.SmHarvestPoint.X, b.SmHarvestPoint.Y, 0)); // fires on the A deposit edge
            var bGatherIdx = book.Count;
            // gatherRf default 2 (the AlternateAbMinerals load-bearing rf2).
            // The team-member-switch branch passes 1: paswap2 proved the swap
            // SMART must land ON deposit+1 — the same frame the engine's
            // harvest auto-renew re-transits the worker to its OLD mineral.
            // At rf2 the SMART lands at deposit+2, one frame BEHIND the
            // auto-renew, and the old mineral wins (3-T2 oscillated TB/TB);
            // at rf1 it ties on deposit+1 and the book's command lands last
            // (2-T1's swap won exactly this way). rf1 is also the earliest
            // SAFE frame: the chain reaches the alt FlipWait at deposit+1,
            // when the deposit edge is already stale (the 202611190847
            // deadlock rule — rf0 would let the live edge reach the FlipWait).
            book.Add(GatherRow(bTag, gatherRf, noCondition: false)); // the send gate holds it while role 2 mines = the press
            AppendCycle(book, bTag, b, hatchX, hatchY);
            if (appendLoopJump)
            {
                book.Add(LoopJump(bGatherIdx));
            }
            return bGatherIdx;
        }

        // owner spec 2026-11-23 06:55: 12-Y3 is the burst build's pool
        // builder — after its FIRST YA cargo return it walks to the pool
        // placement, waits for the bank, and builds the spawning pool. Zerg
        // physics consume the drone in the morph, so the resume loop row is
        // unreachable (kept so the book stays well-formed). The bank gate
        // (GateJump fires when bank >= 200) skips the one-shot pool rows on
        // later cycles; the Wait row holds the worker at the placement until
        // the bank reaches SpawningPoolBuildMinerals (the proven B2 pool-book
        // shape in BabySharkBuildManager, executed here by the mining
        // manager).
        private void AppendRole3PoolBuilderTail(List<WorkerInstruction> book, int resumeGatherIdx, ulong resumeTag)
        {
            book.Add(GateJump(book.Count + 4)); // bank>=200 -> straight to the resume loop (pool rows are one-shot while bank<200)
            book.Add(new WorkerInstruction { InstructionSet = Set, Command = WorkerInstructionCommand.Move, Point = WorkerInstructionPoint.PoolPlacement, TargetId = resumeTag, RelativeFrame = 0 });
            book.Add(new WorkerInstruction { InstructionSet = Set, Command = WorkerInstructionCommand.Wait, RequireMinerals = BabySharkMiningManager.SpawningPoolBuildMinerals });
            book.Add(new WorkerInstruction { InstructionSet = Set, Command = WorkerInstructionCommand.BuildSpawningPool, TargetId = resumeTag, NoCondition = true });
            book.Add(LoopJump(resumeGatherIdx));
        }

        // owner spec 2026-11-19: tail for the Pattern A / Pattern JIT
        // copies — one cycle on the home mineral (plus, when
        // AlternateAbMinerals, a second cycle on the team's other mineral),
        // then the bank-200 suicide gate, the loop back to the book's first
        // Gather row, and the terminal attack row.
        private List<WorkerInstruction> AppendPatternTail(
            List<WorkerInstruction> book, int loopGatherIndex,
            ulong homeTag, OrderedMineral home,
            ulong altTag, OrderedMineral alt,
            ulong hatchTag, float hatchX, float hatchY,
            bool firstReturnMoveToHatch = false,
            int firstReturnDelay = -1,
            int returnLeadFrames = 0,
            int returnSmartDelay = 0,
            int freezeFrame = -1,
            int swapToAltAfterSets = -1,
            bool swapMineralWalkThru = false,
            int stageAfterSets = -1,
            ulong stageGateWorkerTag = 0)
        {
            (float X, float Y)? teamCorridor = null;
            if (UseTeamCorridor)
            {
                teamCorridor = TeamCorridorPoint(home, alt, hatchX, hatchY);
            }
            AppendCycle(book, homeTag, home, hatchX, hatchY, teamCorridor, firstReturnMoveToHatch, firstReturnDelay, returnLeadFrames, returnSmartDelay);
            if (swapToAltAfterSets < 2 && stageAfterSets >= 2)
            {
                // owner spec 2026-11-24 16:25 (interim Test-3 stage): role 2
                // (staying on B per Test 2) runs its home sets untouched, then
                // after the stageAfterSets-th home return it parks at the
                // hatchery and waits until the CROSSED-OVER role 1 is the
                // active home harvester with >= 32 harvest frames (owner: "S2
                // waiting on S1, waiting for at least frame 32 of harvesting,
                // perhaps wait to frame 280" — S1's SB harvest starts ~f244,
                // 32 frames lands ~f276). Pre-crossover the gate reads 0 active
                // frames (nobody on the mineral after role 2's own return), so
                // it holds from the Nth return until role 1's takeover — which
                // is exactly what stops role 2 anchoring early beside role 1,
                // getting displaced onto the NEIGHBOR mineral, and stealing the
                // A mineral from role 3. When it releases, role 2 walks back
                // and takes over as the incumbent just after role 1's flip.
                for (var set = 1; set < stageAfterSets; set++)
                {
                    book.Add(GatherRow(homeTag, 2, noCondition: false));            // one-shot home re-gather
                    AppendCycle(book, homeTag, home, hatchX, hatchY, teamCorridor); // next home set
                }
                if (stageGateWorkerTag != 0)
                {
                    // owner spec 2026-11-24 16:59: the stage park is COMMANDED,
                    // not engine-chosen. pat3b left S2's position to the
                    // post-deposit engine auto-resume; arbitration parked it
                    // 1.09u WSW of 5-S1's stand at (130.918,19.354), floating
                    // OFF SB's face toward SA (owner screenshot f270) — the
                    // "wanders away" bug. Champion freeze mechanic from the
                    // jitplant pin (owner sweep 2026-11-20 20:27-20:38): ONE
                    // move to a point 0.25u INSIDE the face along the
                    // stand->center line with the -0.16 lateral champion
                    // offset — unreachable, so the engine grinds the worker
                    // to a halt nose-on-mineral and the press itself is the
                    // freeze (no stop row). Stand = 5-S1's measured SB stand
                    // (WPOS anchor f245-f289). Tolerance 0.3: the grind halt
                    // lands ~0.2u short of the press point, so the row passes
                    // at the halt and the tread reaches the flip gate.
                    const float sbStandDx = -1.315f;  // 5-S1 SB stand, measured
                    const float sbStandDy = 0.690f;
                    var stX = home.Position.X + sbStandDx;
                    var stY = home.Position.Y + sbStandDy;
                    var qdx = home.Position.X - stX;
                    var qdy = home.Position.Y - stY;
                    var qlen = Math.Sqrt(qdx * qdx + qdy * qdy);
                    const double stagePressLateral = -0.16;  // jitplant champion lateral
                    var parkPressX = (float)(stX + qdx / qlen * 0.25 - qdy / qlen * stagePressLateral);
                    var parkPressY = (float)(stY + qdy / qlen * 0.25 + qdx / qlen * stagePressLateral);
                    var parkRow = MoveRow(parkPressX, parkPressY, 0);
                    parkRow.PositionTolerance = 0.3f;
                    book.Add(parkRow);
                    // owner spec 2026-11-24 16:40: role 2 waits for the CROSSED-OVER
                    // role 1's PICKUP EDGE at the home mineral — the physical flip
                    // (owner: S2 waits for S1 to flip SB on f289), not a harvest-
                    // frame count. Same PickupAtTargetWait row shape as the JIT
                    // takeover gates (proximity-filtered, latched per worker+mineral).
                    book.Add(PickupAtTargetWait(stageGateWorkerTag, homeTag));
                }
                else
                {
                    book.Add(new WorkerInstruction
                    {
                        InstructionSet = Set,
                        Command = WorkerInstructionCommand.Wait,
                        TargetId = homeTag,
                        RequireHarvestFrames = 32,
                    });
                }
            }
            if (swapToAltAfterSets >= 2)
            {
                // owner spec 2026-11-23 23:03 + 23:36 (team member switch):
                // after swapToAltAfterSets LINEAR home sets the worker
                // returns cargo and switches permanently to the team's other
                // mineral, looping there forever. Role 1 = 2 home sets
                // (second-set swap, owner 23:03); role 2 = 3 home sets
                // (owner 23:36: "after role 1 takes over on the B minerals,
                // role 2 trades places" — role 1's takeover f278-289 lands
                // inside role 2's THIRD home set on all four teams). The
                // swap tail mirrors the proven AlternateAbMinerals (JIT)
                // alternation shape — see the NO-MoveRow lesson below.
                // PASSED EXPLICITLY per call site — paswap1 taught that a
                // build-flag read here swaps EVERY book (role-2/role-3
                // included), because they all share this helper.
                for (var set = 1; set < swapToAltAfterSets; set++)
                {
                    book.Add(GatherRow(homeTag, 2, noCondition: false));            // one-shot home re-gather, deposit edge +2
                    AppendCycle(book, homeTag, home, hatchX, hatchY, teamCorridor); // next (maybe last) home set
                }
                // THE SWAP (owner specs 23:03 + 23:36): a clean MOVE walks to
                // the alt SMH stand (fires on the last home deposit edge —
                // a MOVE order, so no SMART piggyback), then an
                // ARRIVAL-GATED gather: rf -1 means NO frame gate, so the
                // row passes only on POSITION — the SMART issues IN PLACE
                // at the stand, the role-3 pre-position mechanism (palegs4:
                // 1-T3 stood 60f at the TA stand and stuck) generalized into
                // the swap. The gather-send gate (owner spec 2026-10-16)
                // holds the row while the alt mineral is busy beyond the
                // 32f release lead, so the Smart lands exactly when the
                // mineral frees — "an early gather is what strands the
                // worker on a busy mineral and gets it re-pathed to a random
                // one" (the exact paswap2/3/4 failure: a frame-gated SMART
                // fires ~30f before arrival, the en-route order waits on
                // the occupied mineral, and after ~25f the engine
                // re-resolves it to the 1.4u-neighbor — 3-T2 TA->TB at
                // f390, 9-Y2's SB excursion).
                if (swapMineralWalkThru)
                {
                    // owner spec 2026-11-24 05:33: role 1 switches to B via a
                    // MINERAL WALK through role 2 (parked on the B mineral
                    // mid-3rd-set) instead of a plain MOVE — the MOVE stalls
                    // against role 2's body short of the stand (5-S1 landed
                    // ~5f behind T1/B1/Y1). A NoCondition Gather is the book's
                    // mineral-walk idiom (same row shape as the f0 BB walks):
                    // the walk phases through role 2 to the B mineral; the
                    // arrival-gated gather below re-anchors the wait in place.
                    book.Add(GatherRow(altTag, -1, noCondition: true));              // mineral walk thru role 2 to B, fires on the last home deposit edge
                }
                else
                {
                    var swapMove = MoveRow(alt.SmHarvestPoint.X, alt.SmHarvestPoint.Y, 0);  // walk to the alt stand, fires on the last home deposit edge
                    // paswap6: the MOVE row needs the SAME tolerance — a Move row
                    // blocked short never passes its own position gate (Move has
                    // no self-heal; only Gather/Return do, manager 2797), so the
                    // tread never reached the tolerant gather and 8-B2 got no
                    // commands for 6900 frames. With tol the blocked-short walk
                    // passes and the arrival-gated gather below takes over.
                    swapMove.PositionTolerance = 0.75f;
                    book.Add(swapMove);
                }
                var altGatherIdx = book.Count;
                var altGather = GatherRow(altTag, -1, noCondition: false);          // arrival-gated in-place SMART (send gate holds while busy)
                // paswap5 (8-B2 stall): role 2's A-target stand is PERMANENTLY
                // occupied by role 3's body, so the swap MOVE can stop the
                // worker idle ~0.7u short of the stand. Default tolerance 0
                // never passes and the idle worker got no further commands
                // for 1500+ frames. 0.75u covers the blocked-short standoff,
                // and >0 also arms the lost-tread self-heal
                // (BabySharkMiningManager 2797: idle + tol>0 + send-gate ->
                // game walks the worker into range itself).
                altGather.PositionTolerance = 0.75f;
                book.Add(altGather);
                AppendCycle(book, altTag, alt, hatchX, hatchY);                     // alt cycles
                // owner spec 2026-11-24 07:24 "for this series suicide at 200":
                // the bank-200 gate sits IN the loop path (checked every alt
                // cycle); met -> terminal attack on the own hatchery, unmet ->
                // loop the alt mineral. (The old bare LoopJump here made any
                // gate rows dead code — the tread never falls through an
                // unconditional jump.)
                var swapGateIdx = book.Count;
                book.Add(GateJump(swapGateIdx + 2));                                // bank-200 suicide gate -> attack
                book.Add(LoopJump(altGatherIdx));                                   // normal cycle: loop the alt mineral
                book.Add(AttackRow(hatchTag));                                      // terminal suicide, LAST row (owner 2026-11-19: nothing after the attack)
                return book;
            }
            if (AlternateAbMinerals)
            {
                // The alt mineral needs its OWN gather row: the loop jump
                // only re-serves the HOME mineral's gather (owner spec:
                // "initially switch back and forth between A and B"). rf=2
                // is load-bearing: the home HandoffWait passes ON the
                // deposit-edge frame (cargoHandedOff edge lasts exactly one
                // frame), and a NoCondition/rf0 alt gather would let the
                // same frame-chain reach the alt FlipWait while that edge
                // is still live — the FlipWait consumes the deposit edge,
                // the return SMART fizzles (worker not carrying), and the
                // book parks at the alt HandoffWait (run 202611190907:
                // all 12 workers deadlocked with exactly one pickup each).
                book.Add(GatherRow(altTag, 2, noCondition: false));  // alt-mineral gather, deposit edge +2
                AppendCycle(book, altTag, alt, hatchX, hatchY, teamCorridor);
            }
            if (UseHarvestMoveThru && !AlternateAbMinerals)
            {
                AppendHarvestThruLoop(book, homeTag, home, loopGatherIndex + 1, hatchTag, hatchX, hatchY);
                return book;
            }
            if (Role3BurstSwap)
            {
                // owner spec 2026-11-23 16:08: the T1/S1/B1 books get a
                // terminal STOP at absolute frame 126 — RequireFrame holds
                // the walk on that row until f126, the stop freezes the
                // worker wherever it is, and end-of-book parks it for the
                // rest of the game (executor "instruction list ended" path,
                // no take-over). Their full first set (approach/pickup/
                // return, burst swaps for the role-3 teammates) is
                // untouched; f126 just catches each of them mid-cycle.
                if (freezeFrame >= 0)
                {
                    book.Add(new WorkerInstruction
                    {
                        InstructionSet = Set,
                        Command = WorkerInstructionCommand.Stop,
                        RequireFrame = freezeFrame,
                        NoCondition = true,
                        // The stop action is tag-only (CreateInstructionStopAction),
                        // but the executor treats a Move/Stop whose point resolves
                        // to null as WAITING, not failing (BabySharkMiningManager
                        // "point could not resolve" break) — run freeze126: the
                        // f126 stop never fired and the engine's harvest-order
                        // auto-renew re-mined TA. A literal point (the home
                        // mineral's, unused by the stop) satisfies the resolver.
                        Point = WorkerInstructionPoint.None,
                        LiteralX = home.Position.X,
                        LiteralY = home.Position.Y,
                    });
                    return book;
                }
                // owner spec 2026-11-23 06:55 (Pattern A burst build): the
                // game continues past bank 200 (12-Y3 builds the spawning
                // pool instead of the bank-200 suicide) — the plain tail
                // loops forever: no gate, no terminal attack row.
                book.Add(LoopJump(loopGatherIndex));
                return book;
            }
            // owner sweep 2026-11-23 (one-shot loop re-gather, owner "try one
            // shot gate" 22:13): the loop re-gather gets its OWN rf2 row so
            // the worker turns around 2f after deposit instead of standing
            // at the hatchery through the opening row's rf13 gate (palegs1:
            // T1 deposit f100 -> regather SMART f113, ~11f stand every
            // cycle). palegs2 taught the layout rule the hard way: a
            // re-fire storm (SMART every 2f) happens when the re-gather row
            // is followed by gate/loop rows that jump BACK to it — the
            // executor re-walks the chain whenever every intermediate row
            // passes, and the frame gate is a floor, not a latch. The fix:
            // the re-gather flows FORWARD into an explicit jump to the
            // cycle's FlipWait (loopGatherIndex + 1 — the same target the
            // harvest-thru branch uses), which blocks ~45f on the pickup
            // edge. One SMART per cycle, 11f earlier.
            book.Add(GatherRow(homeTag, 2, noCondition: false)); // loop re-gather, deposit edge +2
            // owner spec 2026-11-24 07:24 "suicide at 200": the gate must sit
            // IN the loop path, between the re-gather and the loop jump. The
            // old layout had the gate rows AFTER an unconditional LoopJump —
            // dead code: the tread jumped back to the FlipWait every cycle and
            // never reached the gate (paswap8/9: bank 200 from f349, ZERO
            // attack commands in 14k frames). Every cycle now passes the gate
            // once; met -> attack, unmet -> the FlipWait.
            var gateIndex = book.Count;
            book.Add(GateJump(gateIndex + 2));   // bank-200 suicide gate -> attack
            book.Add(LoopJump(loopGatherIndex + 1)); // normal cycle -> FlipWait (blocks until the pickup edge)
            book.Add(AttackRow(hatchTag));       // gateIndex + 2: terminal suicide, LAST row
            return book;
        }

        // owner spec 2026-11-19 12:30: Pattern A harvest-leg move-thru
        // (JIT alternation keeps the plain loop gather for now). The
        // branch rows sit between the gate and the attack row, and the
        // attack row stays the LAST row of the book — terminal, exactly
        // like the non-harvest tail. Run 202611191240 taught the hard
        // way: with any row after the attack, the walk continues past
        // it after the bank-200 latch and every cycle became
        // attack+move+gather (orders 1184<->1183<->16<->23 oscillating,
        // cycles +16f, game never ending). Layout:
        //   i+0 GateJump -> attack (met) / fall through (unmet)
        //   i+1 LoopJump -> branch move (normal cycle)
        //   i+2 MOVE to the SMH-ray point
        //   i+3 SMART harvest at onset-1
        //   i+4 LoopJump back to the FlipWait after the opening gather
        //   i+5 AttackRow (terminal suicide, last row)
        // Extracted 2026-11-27 so the stay pair-up tail loops the partner
        // mineral with the identical shape; flipIdx = the FlipWait row of
        // the looped mineral's cycle (gather index + 1).
        private void AppendHarvestThruLoop(List<WorkerInstruction> book, ulong mineralTag, OrderedMineral mineral, int flipIdx, ulong hatchTag, float hatchX, float hatchY)
        {
            // owner experiment 2026-11-19 15:06 (SMART-frame drift):
            // HarvestAimOffset shifts the move-thru AIM off the natural
            // center->SMH ray — the approach angle is what picks which
            // mineral face the worker slides to, so aiming slightly
            // OPPOSITE the desired drift steers the harvest stand
            // without (hopefully) changing the harvest frame.
            var (ax, ay) = HarvestAimOffset(mineral);
            float hx, hy;
            if (HarvestAimUsesWestPoint(mineral))
            {
                hx = mineral.Position.X - HarvestThruOffset;
                hy = mineral.Position.Y;
            }
            else
            {
                (hx, hy) = HarvestAimUsesHatcheryRay
                    ? HatcheryRayPoint(mineral, hatchX, hatchY, HarvestThruOffset)
                    : HarvestThruPoint(mineral, HarvestThruOffset);
            }
            hx += ax;
            hy += ay;
            // owner spec 2026-11-19 15:24: onset measured from the ACTUAL
            // aim point (the west-vertex aim for the east column is
            // up to ~0.7u closer to the hatchery than the center-ray
            // point, so the old center-based onset would fire late).
            var aimLen = Math.Sqrt((hx - hatchX) * (hx - hatchX) + (hy - hatchY) * (hy - hatchY));
            var delay = Math.Max(2, (int)((aimLen - ClosestStandOffset) / DroneCruisePerFrame) - 1);
            var gateIdx = book.Count;
            book.Add(GateJump(gateIdx + 5));     // bank-gate suicide -> attack
            book.Add(LoopJump(gateIdx + 2));     // normal cycle -> harvest-thru branch
            book.Add(MoveRow(hx, hy, 0));        // gateIdx + 2: outbound move-thru
            if (HarvestAimUsesWestPoint(mineral))
            {
                // owner spec 2026-11-19 15:33: the unit-SMART aims at the
                // mineral CENTER x,y (not the closest part of the
                // irregularly shaped mineral) and slides the stand off
                // the west vertex — measured 0.34-0.79u NE of it even
                // with the due-west aim, because the SMART re-steers to
                // center on resolve. YA (due east, pure east-west
                // approach) is the only mineral that lands on the west
                // vertex naturally. A literal POINT-SMART at the
                // west-vertex stand (center-1.0 vertex-1.375 with the
                // worker radius, YA's natural stand) makes the worker
                // walk to that exact point and harvest from it.
                book.Add(PointSmartRow(
                    mineral.Position.X - (1.0f + DroneRadius),
                    mineral.Position.Y,
                    delay));
            }
            else
            {
                book.Add(GatherRow(mineralTag, delay, noCondition: false)); // SMART harvest, onset-1
            }
            book.Add(LoopJump(flipIdx));         // back to the FlipWait
            book.Add(AttackRow(hatchTag));       // gateIdx + 5: terminal, last row
        }

        // owner spec 2026-11-27 12:52 (stay-f166 pair-up): "On the first
        // return Mineral returns for 6-S2 and 8-B2 Have them Pair up with
        // the Teal and Yellow B workers" — 6-S2 mines SB ONCE, returns
        // cargo, then joins 3-T2 on TB forever; 8-B2 does likewise (BB once,
        // then YB with 9-Y2). "S2 and T2 will need to coordinate waiting to
        // mine if TB is busy so that no worker wonders away from it's
        // mineral" — the swap uses the proven arrival-gated gather from the
        // swap branch: the MOVE walks to the partner stand on the home
        // deposit edge, and the gather's send gate holds the SMART while the
        // partner mineral is busy beyond the release lead, so it lands
        // exactly when the mineral frees (the paswap2/3/4 wander fix).
        // owner spec 2026-11-27 14:39 ("Absolutely not allowed to leave the
        // minerals ... No wandering ... Do not issue multiple conflicting
        // commands"): the LOOP is park-and-pounce, not harvest-thru —
        // pjitstay4 traced the harvest-thru loop's failure: the send gate
        // released the gather SMART 18-20f of walking from the face, the
        // engine's ~15f unserved-order re-path timer (started at issue while
        // the face was busy) expired mid-walk and bounced the worker to the
        // freed home mineral (6-S2 399P@SB, 3-T2 735P@SB). Park-and-pounce
        // has no post-release walk at all, so the order always lands inside
        // the re-path window. Stay-build only.
        protected virtual bool UseStayPairUpSwap => false;

        private void AppendStayPairUpTail(
            List<WorkerInstruction> book,
            ulong homeTag, OrderedMineral home, (float X, float Y)? homeCorridor,
            ulong partnerTag, OrderedMineral partner, (float X, float Y)? partnerCorridor,
            ulong hatchTag, float hatchX, float hatchY,
            (ulong Tag, int WalkFrame, int ReturnFrame)? nwWalkReturn = null,
            ulong crossPartnerTag = 0,
            bool pinBurst = false,
            int extraHomeCycles = 0,
            ulong outboundCrossTag = 0)
        {
            if (nwWalkReturn.HasValue)
            {
                // owner spec 2026-11-27 15:17 + 19:00 (6-S2): the ONE home
                // set's return leg STARTS ON A LINE TO THE TB RETURN-CARGO
                // POINT (the partner corridor point T2 deposits at — NOT the
                // engine's default SB return line, owner 19:00: "for some
                // reason you changed the line"). The line move fires on the
                // SB pickup edge; where that line crosses S3 and S1, S2
                // mineral-walks west to NW TA to avoid the collision — f92
                // SMART on the live NW TA (phases the cargo-carrying worker
                // through the crossing, from just before to just after),
                // f100 NON-queued SMART Return to our hatchery (cancels the
                // walk — the known failure is the worker pathing to the NW
                // ramp/base instead, the 9-Y2 06:23 note), HandoffWait holds
                // the book to the walk-cancel deposit so the swap move cannot
                // cancel the in-flight return SMART. Then the swap move
                // toward TB fires on that deposit edge — SB -> TB rim point
                // -> TB is one straight line (the 11-22 lesson).
                // FRAMES ARE ABSOLUTE (owner: "Frame 92 ... until frame
                // 102"): RelativeFrame on a command row anchors to the last
                // Wait pass (the FlipWait passes at the SB pickup edge), so
                // both rows carry the RequireFrame absolute floor instead —
                // the jitRMFineTune mechanism (manager 2818).
                book.Add(FlipWait());                                                       // home pickup edge
                // rf=0 frame-satisfies immediately (manager 2826/2869): the
                // move fires on the pickup edge and never gates the chain on
                // arrival — the f92 walk interrupts it mid-cruise by design.
                (float X, float Y) tbLinePoint;
                if (UseSpeedMiningReturns)
                {
                    // owner spec 2026-11-27 20:43: with the returns on the
                    // speed-mining points, "the TB-Return Cargo Point" (the
                    // 19:00 line spec) IS the partner mineral's SmReturnPoint.
                    tbLinePoint = (partner.SmReturnPoint.X, partner.SmReturnPoint.Y);
                }
                else if (partnerCorridor.HasValue)
                {
                    tbLinePoint = partnerCorridor.Value;
                }
                else
                {
                    var rp = ReturnMoveThru(partner, hatchX, hatchY);
                    tbLinePoint = (rp.X, rp.Y);
                }
                book.Add(MoveRow(tbLinePoint.X, tbLinePoint.Y, 0));                         // start on the line to the TB return-cargo point
                var nwWalk = GatherRow(nwWalkReturn.Value.Tag, 0, noCondition: false);      // SMART mineral walk -> live NW TA
                nwWalk.RequireFrame = nwWalkReturn.Value.WalkFrame;                         // f92 absolute
                book.Add(nwWalk);
                var nwReturn = ReturnRow(homeTag);                                          // SMART Return -> our hatchery
                nwReturn.Queue = false;                                                     // non-queued: cancels the walk
                nwReturn.RequireFrame = nwWalkReturn.Value.ReturnFrame;                     // f100 absolute (owner 21:19)
                book.Add(nwReturn);
                book.Add(HandoffWait());                                                    // the walk-cancel deposit edge
            }
            else
            {
                AppendCycle(book, homeTag, home, hatchX, hatchY, homeCorridor);   // the ONE home set
            }
            for (var extra = 0; extra < extraHomeCycles; extra++)
            {
                // owner spec 2026-11-29 15:20: "lets try a run with SB and BB
                // being mined twice before those workers move to TB and YB"
                // — each extra home set is one deposit-edge outbound (move to
                // the home stand + arrival-gated gather, the swap-approach
                // shape) plus one speed-mining return cycle.
                if (outboundCrossTag != 0)
                {
                    // owner spec 2026-11-29 17:30 (f221 screenshot): "S2 and
                    // B1 need to be mineral walking to allow B2 to return
                    // cargo" — the extra-set outbound opens as a SMART
                    // mineral walk (phases through the inbound carrier); the
                    // cross gate holds it until crossed, then the book falls
                    // through to the stand move. The gate passes instantly
                    // whenever the cross worker is not carrying (manager
                    // WorkerCrossOutGate no-crossing clause), so later cycles
                    // are untouched.
                    book.Add(GatherRow(homeTag, 0, noCondition: true));
                    book.Add(CrossOutGateJumpRow(homeTag, outboundCrossTag));
                }
                var extraMove = MoveRow(home.SmHarvestPoint.X, home.SmHarvestPoint.Y, 0);
                extraMove.PositionTolerance = 0.75f;   // paswap6 lesson: blocked-short standoff + self-heal arm
                book.Add(extraMove);
                var extraGather = GatherRow(homeTag, -1, noCondition: false);
                extraGather.PositionTolerance = 0.75f; // paswap5 lesson: idle-short standoff + send-gate self-heal
                book.Add(extraGather);
                AppendCycle(book, homeTag, home, hatchX, hatchY, homeCorridor);
            }
            if (crossPartnerTag != 0)
            {
                // owner spec 2026-11-27 21:19: the outbound leg STARTS on the
                // deposit edge as a SMART mineral walk on the partner mineral
                // ("mineral walk thru T2" — the harvest order phases the
                // worker through the inbound partner's cargo line) and the
                // cross gate holds it until they have crossed — worker closer
                // to the partner mineral, partner closer to the hatchery —
                // then the book falls through to the swap move. NoCondition:
                // the partner mineral is BUSY (the partner is mining it), so
                // a condition-gated gather would be held by the send gate
                // instead of walking (the CrossBumpGate precedent).
                // rf=0 (not -1) so the transition-frame suppression sees this
                // row — on the pass frame the park/swap Move fires alone
                // instead of double-issuing with the walk (the pjitstay29
                // Gather+Move coalesce, Y3 f248).
                book.Add(GatherRow(partnerTag, 0, noCondition: true));        // mineral walk thru the inbound partner
                book.Add(CrossOutGateJumpRow(partnerTag, crossPartnerTag));   // hold the walk until crossed
            }
            var swapMove = MoveRow(partner.SmHarvestPoint.X, partner.SmHarvestPoint.Y, 0);  // walk to the partner stand, fires on the home deposit edge
            // paswap6 tolerance lesson: a Move row blocked short never
            // passes its own position gate; 0.75 covers the blocked-short
            // standoff and arms the lost-tread self-heal (manager 2797).
            swapMove.PositionTolerance = 0.75f;
            book.Add(swapMove);
            var partnerGatherIdx = book.Count;
            var partnerGather = GatherRow(partnerTag, -1, noCondition: false);  // arrival-gated in-place SMART — the busy-mineral coordination
            // paswap5 tolerance lesson: 0.75 covers the idle-short standoff
            // and arms the send-gate self-heal.
            partnerGather.PositionTolerance = 0.75f;
            book.Add(partnerGather);
            AppendCycle(book, partnerTag, partner, hatchX, hatchY, partnerCorridor);   // first partner set
            // 2026-11-29 08:03: the cross partner also rides the loop — every
            // later deposit edge opens with the predictive mineral walk.
            AppendParkPounceLoop(book, partnerTag, partner, partnerGatherIdx + 1, hatchTag, crossPartnerTag,
                pinBurst ? PinBurstPoint(partner, hatchX, hatchY) : ((float X, float Y)?)null);
        }

        // owner spec 2026-11-27 14:39 (stay-f166 pair loop): park at the
        // face ORDERLESS (a plain MOVE — the engine's unserved-gather-order
        // re-path timer only touches workers carrying a gather order, so a
        // parked orderless worker is never sent wandering; pjitstay3 sat on
        // the partner stand 500+ frames untouched), then ONE arrival-gated
        // SMART whose send gate releases at the incumbent's 32nd harvest
        // frame (StagedReleaseHarvestFrames=32) — <=13f before the flip, so
        // the order lands inside the engine's ~15f re-path window with the
        // worker already on the face when it fires. One move + one gather
        // per cycle; nothing else issues commands to this worker.
        // owner spec 2026-11-29 10:22 ("T2 and B2 Pin and Burst S2 and Y2 off
        // TB and YB... until they burst at full speed"): the pin stand IS the
        // departing partner's exact stand (the SmHarvestPoint). pjitstay33
        // measured the exit-lane variant (0.5u past the SMH): 0.41u
        // separation is the WEAK-kick zone — S2 deflected east around the
        // pin and paid a 13-frame ramp, and the orderless pin got shoved
        // 0.31u backwards. The verified full-speed launch is the jitplant1
        // stack (Worker Mining Knowledge, 2026-11-20): stacker ORDERLESS and
        // ~coincident with the harvester at the stand — a worker holding a
        // live 1183 is PHASED (pjitstay30: Y2's return Move passed straight
        // through B2's body), so the pinner's Move drives THROUGH the
        // harvesting partner and parks on the same cell; when the partner's
        // return Move manifests at flip+8 both workers are suddenly
        // collision-solid in one cell and the repulsion launches the
        // departing partner at full cruise from the FIRST manifest frame
        // (0.175-0.178 u/f, no ramp) while the pinner takes the counter-eject
        // TOWARD the mineral — landing closer to the stand for its pounce.
        // Frames the pin stays rooted after the partner's 1184 flip: the
        // engine's gather wind-down stalls the departing worker ~8 frames
        // (measured pjitstay30: S2 f301->f309, Y2 f309->f317), then its
        // return Move manifests and the stack explodes. Hold past the
        // manifest so the pinner is still collision-solid for the burst —
        // pouncing earlier would make the pinner PHASED (live 1183) at the
        // manifest frame and the partner would walk through it.
        private const int PinBurstHoldAfterFlipFrames = 10;
        private (float X, float Y) PinBurstPoint(OrderedMineral m, float hatchX, float hatchY)
        {
            return (m.SmHarvestPoint.X, m.SmHarvestPoint.Y);
        }

        private void AppendParkPounceLoop(List<WorkerInstruction> book, ulong mineralTag, OrderedMineral mineral, int flipIdx, ulong hatchTag, ulong crossPartnerTag = 0, (float X, float Y)? pinBurstPoint = null, float pinBurstDx = 0f)
        {
            var gateIdx = book.Count;
            if (crossPartnerTag != 0 && pinBurstPoint.HasValue)
            {
                // owner spec 2026-11-29 10:22 (pin & burst): same crossing
                // walk, but the park STACKS the pinner on the partner's
                // exact stand (see PinBurstPoint) and the pounce holds —
                // orderless — until the partner has flipped AND its return
                // Move has manifested, so the stack explosion launches the
                // partner at full cruise.
                // Rows: gate jump, walk, cross gate, pin move, free wait,
                // hold wait, pounce, loop jump, attack.
                book.Add(GateJump(gateIdx + 8));                          // bank-gate suicide -> attack
                book.Add(GatherRow(mineralTag, 0, noCondition: true));    // mineral walk thru the inbound partner (rf=0: the transition-suppression lesson)
                book.Add(CrossOutGateJumpRow(mineralTag, crossPartnerTag)); // hold the walk until crossed
                WorkerInstruction pinMove;
                if (pinBurstDx != 0f)
                {
                    // owner spec 2026-11-29 19:58 ("S1 should be a little
                    // West") + the 20:19 diagram: the press target TRACKS the
                    // partner's live position with the west bias, so the press
                    // order can never complete (the aim stays inside the
                    // partner's body) and the stack survives the wind-down —
                    // a reachable fixed offset lets the pinner settle and
                    // separation drifts the pair apart before the manifest
                    // (pjitstay47: 0.74u apart at the manifest, no burst).
                    pinMove = new WorkerInstruction
                    {
                        InstructionSet = Set,
                        Command = WorkerInstructionCommand.Move,
                        Point = WorkerInstructionPoint.PinBurstPartnerLive,
                        TargetId = mineralTag,
                        CrossPartnerTag = crossPartnerTag,
                        LiteralX = pinBurstDx,                  // DELTA (west bias), not an absolute point
                        LiteralY = 0f,
                        RelativeFrame = 0,
                        PositionTolerance = 0.75f,              // paswap6 blocked-short lesson
                    };
                }
                else
                {
                    pinMove = MoveRow(pinBurstPoint.Value.X, pinBurstPoint.Value.Y, 0);  // park ON the exit lane, orderless
                    pinMove.PositionTolerance = 0.75f;
                }
                book.Add(pinMove);
                book.Add(new WorkerInstruction                            // hold until the partner's flip frees the mineral
                {
                    InstructionSet = Set,
                    Command = WorkerInstructionCommand.Wait,
                    TargetId = mineralTag,
                    HarvestReleaseGate = true,
                    HarvestReleaseFreeOnly = true,
                    PositionTolerance = 0f,                               // gate-only pass: never the position clause
                });
                book.Add(new WorkerInstruction                            // stay rooted through the partner's wind-down + the burst contact
                {                                                         // anchored to the FLIP, not this row: an
                    InstructionSet = Set,                                 // already-free mineral pays no hold
                    Command = WorkerInstructionCommand.Wait,
                    TargetId = mineralTag,
                    RequireFramesSinceCycleEnd = PinBurstHoldAfterFlipFrames,
                    PositionTolerance = 0f,                               // gate-only pass: never the position clause
                });
                var pinPounce = GatherRow(mineralTag, -1, noCondition: false);  // pounce once the burst is done
                pinPounce.PositionTolerance = 0.75f;
                book.Add(pinPounce);
                book.Add(LoopJump(flipIdx));         // back to the FlipWait
                book.Add(AttackRow(hatchTag));       // terminal, LAST row
                return;
            }
            if (crossPartnerTag != 0)
            {
                // owner spec 2026-11-29 08:03: EVERY return-to-mineral leg of a
                // shared pair starts as a SMART mineral walk (phasing through
                // the inbound partner); the cross gate holds it — now
                // predictively (partner on the mineral with fewer harvest
                // frames left than our walk ETA) — until we have crossed, then
                // the book falls through to the park move (collision back on)
                // which bumps the partner forward toward the hatchery. Rows:
                // gate jump, walk, cross gate, park, pounce, loop jump, attack.
                book.Add(GateJump(gateIdx + 6));                          // bank-gate suicide -> attack
                // rf=0 (frame-satisfies immediately, the manager 2826/2869
                // pattern) so the row reaches the transition-frame
                // suppression (manager ~3688): on the frame the cross gate
                // PASSES, the walk is skipped and the park Move fires alone.
                // With rf=-1 the row executes via the early-return path and
                // the suppression never sees it — Gather+Move double-issued
                // on one frame, the engine kept the gather order, and the
                // worker slot-drifting past the stand cost ~8f (Y3 f248,
                // pjitstay29).
                book.Add(GatherRow(mineralTag, 0, noCondition: true));    // mineral walk thru the inbound partner
                book.Add(CrossOutGateJumpRow(mineralTag, crossPartnerTag)); // hold the walk until crossed
                var crossParkMove = MoveRow(mineral.SmHarvestPoint.X, mineral.SmHarvestPoint.Y, 0);  // park at the face, orderless
                // paswap6 tolerance lesson: a Move row blocked short never
                // passes its own position gate; 0.75 covers the blocked-short
                // standoff and arms the lost-tread self-heal (manager 2797).
                crossParkMove.PositionTolerance = 0.75f;
                book.Add(crossParkMove);
                var crossPounce = GatherRow(mineralTag, -1, noCondition: false);  // arrival-gated, send-gate timed — fires at the incumbent's 32nd harvest frame
                // paswap5 tolerance lesson: 0.75 covers the idle-short standoff
                // and arms the send-gate self-heal.
                crossPounce.PositionTolerance = 0.75f;
                book.Add(crossPounce);
                book.Add(LoopJump(flipIdx));         // back to the FlipWait
                book.Add(AttackRow(hatchTag));       // terminal, LAST row
                return;
            }
            book.Add(GateJump(gateIdx + 5));     // bank-gate suicide -> attack
            book.Add(LoopJump(gateIdx + 2));     // normal cycle -> park branch
            var parkMove = MoveRow(mineral.SmHarvestPoint.X, mineral.SmHarvestPoint.Y, 0);  // park at the face, orderless
            // paswap6 tolerance lesson: a Move row blocked short never
            // passes its own position gate; 0.75 covers the blocked-short
            // standoff and arms the lost-tread self-heal (manager 2797).
            parkMove.PositionTolerance = 0.75f;
            book.Add(parkMove);
            var pounce = GatherRow(mineralTag, -1, noCondition: false);  // arrival-gated, send-gate timed — fires at the incumbent's 32nd harvest frame
            // paswap5 tolerance lesson: 0.75 covers the idle-short standoff
            // and arms the send-gate self-heal.
            pounce.PositionTolerance = 0.75f;
            book.Add(pounce);
            book.Add(LoopJump(flipIdx));         // back to the FlipWait
            book.Add(AttackRow(hatchTag));       // terminal, LAST row
        }

        // owner spec 2026-11-27 14:39: the INCUMBENT half of a stay pair-up
        // (3-T2 on TB, 9-Y2 on YB) — the champion opening rows already end
        // on the mineral's first gather (loopGatherIndex); this appends its
        // first cycle (FlipWait at loopGatherIndex + 1) and the same
        // park-and-pounce loop the joining partner runs, so both members of
        // the pair share one shape: zero face idle, zero re-paths.
        private void AppendPairHomeTail(List<WorkerInstruction> book, int loopGatherIndex, ulong homeTag, OrderedMineral home, (float X, float Y)? corridor, ulong hatchTag, float hatchX, float hatchY, ulong crossPartnerTag = 0, bool pinBurst = false, ulong openingCrossTag = 0, float pinBurstDx = 0f)
        {
            AppendCycle(book, homeTag, home, hatchX, hatchY, corridor);
            if (openingCrossTag != 0)
            {
                // owner spec 2026-11-29 17:30 (f221 screenshot): "S2 and B1
                // need to be mineral walking to allow B2 to return cargo" —
                // every deposit edge of this loop opens with a SMART mineral
                // walk held by a cross gate vs the THIRD-PARTY carrier (8-B2,
                // whose cargo lane crosses this worker's outbound leg); the
                // loop's own cross gate only watches the share partner. The
                // gate passes instantly whenever the carrier is not inbound
                // (manager WorkerCrossOutGate no-crossing clause), so cycles
                // outside the carrier's return windows are untouched. The
                // GateJump preserves the bank-gate-before-gather ordering
                // (the pjitstay18 post-mortem) ahead of the walk.
                var loopAttackOffset = pinBurst ? 8 : (crossPartnerTag != 0 ? 6 : 5);
                book.Add(GateJump(book.Count + 3 + loopAttackOffset));   // bank-gate suicide -> the loop's attack row
                book.Add(GatherRow(homeTag, 0, noCondition: true));      // mineral walk thru the inbound carrier
                book.Add(CrossOutGateJumpRow(homeTag, openingCrossTag)); // hold the walk until crossed
            }
            // 2026-11-29 08:03 (owner: "anytime a worker is approaching a
            // mineral that a teammate is on"): the crossing walk + gate now
            // lives INSIDE AppendParkPounceLoop so it runs on EVERY cycle's
            // deposit edge, not just the first — the loop rows follow the
            // first cycle's HandoffWait directly, so the first deposit edge
            // gets the same shape. The bank-gate-before-gather ordering (the
            // pjitstay18 post-mortem) is preserved by the loop's own GateJump.
            var pinPoint = pinBurst ? PinBurstPoint(home, hatchX, hatchY) : ((float X, float Y)?)null;
            AppendParkPounceLoop(book, homeTag, home, loopGatherIndex + 1, hatchTag, crossPartnerTag, pinPoint, pinBurstDx);
        }

        // owner spec 2026-11-29 19:19 (stay-f166): the 200-bank pin&burst
        // cascade. S3's sets 1-2 and 4+ run the unchanged park-and-pounce SA
        // loop; set 3 (the f281 flip) replaces the SMR return with a DETOUR
        // onto SB's stand — S1's pin bursts S3 at the flip, the detour move
        // manifests at the wind-down end and the stack explosion launches S3
        // at cruise "into SB's Return line" — where S3 stacks on 6-S2 through
        // S2's f299 flip (the SB free gate + flip+10 hold keep S3 rooted
        // through S2's wind-down), so the stack explosion launches S2's third
        // SB return — the deposit that crosses the 200 bank — at full cruise.
        // S3 then returns its own cargo ("S3 will either return 200 bank or
        // pin and burst S2 at SB": if S2 already left, the SB gates pass
        // immediately and S3 simply returns; the pin costs S3's deposit
        // ~25f either way).
        private void AppendStayS3SbCascadeTail(
            List<WorkerInstruction> book,
            ulong saTag, OrderedMineral sa, (float X, float Y)? saCorridor,
            ulong sbTag, OrderedMineral sb,
            ulong hatchTag, float hatchX, float hatchY,
            ulong crossPartnerTag)
        {
            var bankGates = new List<WorkerInstruction>();
            // set 1 (the f71 flip): S1 is still in its own opening harvest —
            // no pinner on the stand, so the burst-east leg would pay the
            // detour with no burst (pjitstay49: 42f vs 32f direct). Plain
            // SMR return.
            AppendCycle(book, saTag, sa, hatchX, hatchY, saCorridor);
            AppendSaPounceOutbound(book, saTag, sa, crossPartnerTag, bankGates);
            // set 2 (the f176 flip): S1's pinBurst loop presses the stand —
            // burst east onto SB's SMR line (owner spec 2026-11-29 19:58).
            AppendSaBurstEastReturn(book, saTag, sa, sb);
            AppendSaPounceOutbound(book, saTag, sa, crossPartnerTag, bankGates);
            // set 3 — the f281 flip with the SB pin detour
            book.Add(FlipWait());                                            // third SA pickup edge
            var detour = MoveRow(sb.SmHarvestPoint.X, sb.SmHarvestPoint.Y, 0);   // pin stand = SB's SMH (the stack-on-stand law)
            detour.PositionTolerance = 0.75f;   // paswap6 blocked-short lesson
            book.Add(detour);
            book.Add(new WorkerInstruction                                   // hold until S2's flip frees SB
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = sbTag,
                HarvestReleaseGate = true,
                HarvestReleaseFreeOnly = true,
                PositionTolerance = 0f,                                      // gate-only pass: never the position clause
            });
            book.Add(new WorkerInstruction                                   // stay rooted through S2's flip+manifest so the stack explosion launches S2
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = sbTag,
                RequireFramesSinceCycleEnd = PinBurstHoldAfterFlipFrames,
                PositionTolerance = 0f,                                      // gate-only pass
            });
            var cascadeReturn = ReturnRow(saTag);                            // SMART Return home with S3's cargo
            cascadeReturn.Queue = false;                                     // non-queued: nothing ahead of it
            book.Add(cascadeReturn);
            book.Add(HandoffWait());                                         // the deposit edge
            // set 4 onward: the unchanged park-and-pounce loop
            AppendSaPounceOutbound(book, saTag, sa, crossPartnerTag, bankGates);
            var loopFlipIdx = book.Count;
            AppendCycle(book, saTag, sa, hatchX, hatchY, saCorridor);
            AppendParkPounceLoop(book, saTag, sa, loopFlipIdx, hatchTag, crossPartnerTag);
            foreach (var gate in bankGates)
            {
                gate.JumpToInstructionIndex = book.Count - 1;                // the loop's terminal attack row
            }
        }

        // owner spec 2026-11-29 19:58: "Can you queue a Facing command on S3
        // to face east and turn in the correct direction ... burst S3 to SB's
        // SMR — the Burst was a total failure" (f186 screenshot: the centered
        // stack threw S3 WEST, off SB's return line) + the 20:19 diagram
        // (S3 circled on SA, the arrow drawn NE into SB's return corridor
        // east of the hatchery). The set 1-2 return leg mirrors the SMR loop
        // shape with a literal aim = the nearest point of SB's SMR line (SB
        // SmHarvestPoint -> SmReturnPoint): the flip-edge facing move is
        // RE-ISSUED every frame by the literal arrival gate jump until it
        // manifests out of the ~8-frame gather wind-down — a single or
        // QUEUED issue cannot work (pjitstay45: the queued facing move was
        // overridden same-frame by the next non-queued row, and in this
        // executor a Move row with rf=0 passes the frame it issues). S3
        // turns clockwise off its mineral-facing toward SB's line, S1's pin
        // (parked a little west — pinBurstDx at the w5Book call) bursts it
        // onto the line, then the leg cruises NW along SB's corridor to SB's
        // SmReturnPoint and the queued SMART return docks.
        private void AppendSaBurstEastReturn(List<WorkerInstruction> book, ulong saTag, OrderedMineral sa, OrderedMineral sb)
        {
            var aim = ClosestPointOnSegment(sa.SmHarvestPoint, sb.SmHarvestPoint, sb.SmReturnPoint);
            // Second-segment thru aim (pjitstay48: the plain dock Move
            // decelerated into SB's SMR from 2.5u out — 24f for 2.7u): 1u
            // PAST the SMR along the aim -> SMR bearing, the SMR
            // cruise-thru shape, so the exact dock move only ever covers
            // the last frame of travel.
            var dx = sb.SmReturnPoint.X - aim.X;
            var dy = sb.SmReturnPoint.Y - aim.Y;
            var len = (float)Math.Sqrt(dx * dx + dy * dy);
            var thruX = sb.SmReturnPoint.X + dx / len * 1.0f;
            var thruY = sb.SmReturnPoint.Y + dy / len * 1.0f;
            book.Add(FlipWait());                               // the pickup edge
            book.Add(MoveRow(aim.X, aim.Y, 0));                 // the facing command — flip-edge issue (the wind-down eats it)
            book.Add(MoveRow(aim.X, aim.Y, 0));                 // loop-back target: re-issued until it manifests
            book.Add(LiteralArrivalGateJumpRow(aim.X, aim.Y));  // loops until one frame's travel from the aim
            book.Add(MoveRow(thruX, thruY, 0));                 // cruise THRU SB's SMR along its return line
            book.Add(MoveRow(thruX, thruY, 0));                 // loop-back target
            book.Add(LiteralArrivalGateJumpRow(sb.SmReturnPoint.X, sb.SmReturnPoint.Y));   // until one frame from the SMR
            book.Add(MoveRow(sb.SmReturnPoint.X, sb.SmReturnPoint.Y, 0));    // the exact dock move — last frame only
            book.Add(ReturnRow(saTag));                         // queued SMART return — chains behind the dock move
            book.Add(HandoffWait());                            // the deposit edge
        }

        private static WorkerInstruction LiteralArrivalGateJumpRow(float x, float y)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                Point = WorkerInstructionPoint.LiteralArrivalGate,
                LiteralX = x,
                LiteralY = y,
                InvertGate = true,
                JumpToPreviousRow = true,
            };
        }

        private static (float X, float Y) ClosestPointOnSegment(Vector2Dto p, Vector2Dto a, Vector2Dto b)
        {
            var abx = b.X - a.X;
            var aby = b.Y - a.Y;
            var len2 = abx * abx + aby * aby;
            var t = len2 > 0f ? ((p.X - a.X) * abx + (p.Y - a.Y) * aby) / len2 : 0f;
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            return (a.X + abx * t, a.Y + aby * t);
        }

        // The park-pounce outbound leg (deposit edge -> next harvest) without
        // the loop jump — the cascade cycles run it one-shot. The bank gate's
        // attack target is fixed up by the caller once the loop's terminal
        // attack row exists (the pjitstay18 bank-gate-before-gather ordering).
        private void AppendSaPounceOutbound(List<WorkerInstruction> book, ulong saTag, OrderedMineral sa, ulong crossPartnerTag, List<WorkerInstruction> bankGates)
        {
            var gate = GateJump(0);   // target fixed up after the loop's attack row exists
            bankGates.Add(gate);
            book.Add(gate);
            book.Add(GatherRow(saTag, 0, noCondition: true));                // mineral walk thru the inbound partner
            book.Add(CrossOutGateJumpRow(saTag, crossPartnerTag));           // hold the walk until crossed
            var park = MoveRow(sa.SmHarvestPoint.X, sa.SmHarvestPoint.Y, 0); // park at the face, orderless
            park.PositionTolerance = 0.75f;   // paswap6 blocked-short lesson
            book.Add(park);
            var pounce = GatherRow(saTag, -1, noCondition: false);           // arrival-gated, send-gate timed
            pounce.PositionTolerance = 0.75f;   // paswap5 idle-short lesson
            book.Add(pounce);
        }

        // owner spec 2026-11-17 06:20 "change the suicide to Bank 200": the
        // suicide rows gate on the mineral bank reaching 200 (latched event,
        // the "spawning pool at 200 bank" model) instead of W3's 1184 flip.
        // Virtual since 2026-11-27 (owner 12:02 "Change the suicide to 350
        // bank"): the stay-f166 copy overrides it to 350; every other build
        // in the family keeps 200.
        protected virtual int SuicideBankMinerals => 200;

        private WorkerInstruction GateJump(int attackIndex)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                GateBankMinerals = SuicideBankMinerals,
                JumpToInstructionIndex = attackIndex,
            };
        }

        private static WorkerInstruction LoopJump(int targetIndex)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                JumpToInstructionIndex = targetIndex,
            };
        }

        private WorkerInstruction AttackRow(ulong hatcheryTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Attack,
                TargetId = hatcheryTag,
                GateBankMinerals = SuicideBankMinerals,
                // NoCondition: the terminal suicide row must execute the frame
                // the book walk reaches it — it has no frame/ability/position
                // signature of its own, and without this flag it would hold at
                // the main-loop pass gate forever (run 20261116203903: zero
                // attacks issued).
                NoCondition = true,
            };
        }

        // Bank-gated hold (owner spec 2026-11-17 06:20): W4 parks and waits
        // for the bank-200 suicide gate instead of W3's flip.
        private WorkerInstruction BankGateWait()
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                GateBankMinerals = SuicideBankMinerals,
            };
        }

        // owner spec 2026-11-17 06:00: 4-T2's Spray (EFFECT_SPRAY 3684, the
        // command-card "C") at a literal point — its park point, right after
        // the Move row. RelativeFrame 1 so it issues the frame AFTER the Move
        // (same-frame unqueued commands coalesce and the spray would swallow
        // the move — run 20261117060926). NoCondition is moot with the frame
        // gate set; kept for clarity.
        private const int EffectSpray = 3684;

        // owner spec 2026-11-19 15:33: literal point-SMART (right-click at
        // exact coordinates) — the only mechanism that pins a harvest stand
        // to a chosen point, because a unit-SMART re-aims at the mineral
        // center on resolve. Same frame-gate shape as GatherRow (rf delay,
        // conditioned) so the book walk treats it identically.
        private static WorkerInstruction PointSmartRow(float x, float y, int rf)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.RawAbility,
                RawAbilityId = (int)Abilities.SMART,
                LiteralX = x,
                LiteralY = y,
                RelativeFrame = rf,
                NoCondition = false,
            };
        }

        private static WorkerInstruction SprayRow(float x, float y)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.RawAbility,
                RawAbilityId = EffectSpray,
                LiteralX = x,
                LiteralY = y,
                RelativeFrame = 1,
                NoCondition = true,
            };
        }

        private static float DistanceSquared(Vector2Dto a, Vector2Dto b)
        {
            if (a == null || b == null)
            {
                return float.MaxValue;
            }
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }
    }
}
