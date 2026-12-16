using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SC2APIProtocol;
using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "BlackRockAIE-SW-Teal" S3-MH + WORKER-1083 + MH-STEADY build order
    /// (owner law 2026-12-13 18:01: "Once the Hatchery Starts the book
    /// end"). The Worker1083 build verbatim PLUS: the frame the Macro
    /// Hatchery is observed morphing (a self ZERG_HATCHERY with
    /// BuildProgress &lt; 1 — the opening books' terminal event), every
    /// remaining worker's opening book is REPLACED by its steady-state book
    /// — the standard champion speed-mining loop on its standing seat, one
    /// pounce row in front:
    ///
    ///   [0] the send — the plain opening-book gather (GatherRow verbatim:
    ///       "sent to a mineral ordered to harvest", owner 2026-12-14 08:39).
    ///       NoCondition fires it from ANYWHERE, taking over the engine's
    ///       persistent harvest loop onto the seat mineral — the
    ///       distance-gated pounce it replaced could never send to a
    ///       worker auto-mining elsewhere ("when the MH starts the books
    ///       stop and they auto mine", owner 2026-12-14 09:35). The send
    ///       arms the wait-nudge net, which re-Smarts every 14 frames while
    ///       the book parks at the hf45 wait until the harvest is ours;
    ///   [1+] the exact loop the opening seeded for that seat (the
    ///       AppendSpeedLoopTail tail / T1's -30deg TA loop / S2's custom
    ///       SB loop — same depths, same gates, same partner triggers):
    ///       the hf45 flip wait, the move, the return cargo, the move back
    ///       to the mineral, the loop jump — the owner's pattern
    ///       (2026-12-14 08:39): "sent to a mineral ordered to harvest,
    ///       they flip 45 frames later, then they are given a move, some
    ///       relative frame later they are given a return cargo then a
    ///       move to the mineral and the pattern repeats."
    ///
    /// NO STOP, NO DRAIN (owner law 2026-12-14 08:39 "Do not issue a
    /// stop"): the seed issues no STOP and no queue-clearing of any kind.
    /// The engine's harvest order is a persistent loop, so the book's
    /// pattern rows RIDE it — the row-0 gather SMART re-targets the loop
    /// onto the seat mineral (run 20261214061404: the pounce SMART at
    /// f1056 put T2/B3/Y1 into real 45-frame harvest episodes on their
    /// seats the very next frame), and the queued move/return/move rows
    /// replace the dying opening book's cycle as they fire. A carrying
    /// worker's return leg is never touched — it completes naturally,
    /// the deposit lifts the cargo veto, and the pounce fires. The
    /// earlier STOP-based attempts (single seed-time STOP, then a
    /// STOP-every-frame drain) are repealed: STOP cancels only the head
    /// order, orphaning return legs (run 20261214045635's freeze) and
    /// leaving the ~9-deep old-queue backlog replaying under the new
    /// book (run 20261214061404's "same series of moves").
    ///
    /// Seats (the standing plan — "all other workers continue Speed
    /// mining", owner 2026-12-08 13:32, 2026-12-11 16:43, 2026-12-13
    /// 16:43): 1-T1/2-T2 on TA, 5-S1/14-S4 on SA, 6-S2/15-S5 on SB,
    /// 7-B1/12-B3 on BA, 4-B2 on BB, 10-Y1/9-Y3 on YA, 11-Y2 on YB,
    /// 13-T4 on TB. NOT rebooked: 3-T3 (its pool hold row keeps it booked
    /// at the pool site by design) and 8-S3 (it IS the morphing hatchery —
    /// its tag is dying into the building; the manager's morph guard owns
    /// it). A seat whose label has no live tag yet (15-S5 before its f1083
    /// morph hatches) is skipped AT THAT FRAME and RETRIED every frame
    /// until the tag resolves, then rebooked like the rest (run
    /// 20261215093740: the old one-shot latch abandoned 15-S5 to its
    /// opening tail, which deadlocked under post-MH contention — S5's book
    /// parked at its loop gather from f1490 to the end of the run while the
    /// engine and the wait-nudge net owned the worker).
    ///
    /// WHY (owner report 2026-12-13 17:17 — the Hatchery reads 12/16 and
    /// never changes because every worker ended up under default engine
    /// control): the freeze runs (20261213165505 / 20261213171426) show
    /// every book going silent between f1023 and f1150 while the engine
    /// cycles the workers at ~105f. The owner's law settles the design: the
    /// opening book ENDS at the hatchery start — so that moment is where
    /// the follow-on books MUST begin, or the never-default law (owner
    /// 2026-12-13 16:57) is violated by construction.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the Worker1083 build and
    /// overrides exactly one method (OnFrame, calling base first); the
    /// base book is untouched.
    /// </summary>
    public class BlackrockSwTealOpeningS3MhSteadyBuild : BlackrockSwTealOpeningS3MhWorker1083Build
    {
        // The seat-table tail kinds: which exact loop geometry the opening
        // seeded for that seat (AppendSpeedLoopTail options / the custom
        // loops) — transcribed from TrySeed / SeedWorkerOpeningBook.
        private const int TaLoop = 0;        // T1/T2: the -30deg TA champion loop (EggReturn rows)
        private const int TailA = 1;         // AppendSpeedLoopTail @ TaThruChainDepth, defaults
        private const int TailB = 2;         // AppendSpeedLoopTail @ TbThruChainDepth, defaults
        private const int TailHoldFreeA = 3; // AppendSpeedLoopTail @ A-depth, gateTol 1.5, holdReturnForCargo, hfPartnerTrigger OFF, waitForFree
        private const int TailHoldFreeB = 4; // same @ B-depth
        private const int TailCalcFlipB = 5; // AppendSpeedLoopTail @ B-depth, calcFlipThru (T4)
        private const int S2LoopKind = 6;    // S2's custom SB loop (1.2u @ 0deg thru, 1.6 gate)

        private bool _steadySeeded;
        // Seats already rebooked (run 20261215093740 15-S5): the latch is
        // all-or-nothing per seat now — a seat skipped because its label had
        // no live tag yet (15-S5 morph hatches late) is RETRIED on every
        // frame until its tag resolves, instead of being permanently
        // sentenced to its opening tail (which measured deadlocked at its
        // loop gather under post-MH contention: S5's book parked at its
        // row-7 gather from f1490 to the end of the run while the engine and
        // the wait-nudge net owned the worker — the exact never-default
        // violation this build exists to prevent).
        private readonly HashSet<ulong> _steadySeededTags = new();

        public BlackrockSwTealOpeningS3MhSteadyBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            var actions = base.OnFrame(observation)?.ToList() ?? new List<SC2APIProtocol.Action>();
            if (!_steadySeeded
                && observation?.Observation?.RawData?.Units != null
                && observation.Observation.RawData.Units.Any(u => u != null
                    && u.Alliance == Alliance.Self
                    && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY
                    && u.BuildProgress < 1f))
            {
                // The owner's law: once the Hatchery starts, the book ends —
                // so the follow-on books begin HERE, never default.
                SeedSteadyStateBooks((int)observation.Observation.GameLoop, observation);
            }
            return actions.Count > 0 ? actions : Array.Empty<SC2APIProtocol.Action>();
        }

        private void SeedSteadyStateBooks(int frame, ResponseObservation observation)
        {
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var minerals = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex);
            OrderedMineral ProbeByLabel(string label) => minerals?.FirstOrDefault(m => m != null
                && string.Equals(m.FinalLabel, label, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var probeSa = ProbeByLabel("SA");
            var hatch = probeSa == null
                ? null
                : observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY && u.BuildProgress >= 1f)
                    .OrderBy(u => (u.Pos.X - probeSa.Position.X) * (u.Pos.X - probeSa.Position.X) + (u.Pos.Y - probeSa.Position.Y) * (u.Pos.Y - probeSa.Position.Y))
                    .FirstOrDefault();
            if (minerals == null || hatch == null)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} MH started but minerals/hatch unresolved (minerals={minerals != null} hatch={hatch != null}) — retrying next frame");
                return;
            }
            var hatchPos = new Vector2Dto(hatch.Pos.X, hatch.Pos.Y, hatch.Pos.Z);

            OrderedMineral ByLabel(string label) => minerals.FirstOrDefault(m => m != null
                && string.Equals(m.FinalLabel, label, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);

            var ta = ByLabel("TA");
            var tb = ByLabel("TB");
            var sa = ByLabel("SA");
            var sb = ByLabel("SB");
            var ba = ByLabel("BA");
            var bb = ByLabel("BB");
            var ya = ByLabel("YA");
            var yb = ByLabel("YB");
            if (ta == null || tb == null || sa == null || sb == null || ba == null || bb == null || ya == null || yb == null)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} MH started but minerals incomplete — retrying next frame");
                return;
            }

            // LABEL BUG FIX (run 20261213215426 postmortem, owner report
            // 21:58 "workers stop Speed Mining and go to default engine
            // behavior with no book"): the seat labels are the
            // WorkerLabelService labels, and the canon twelve are SHORT —
            // "T1", "S1", "B2" (TeamLabelRegistrationHelper.AssignFinalLabel
            // verbatim); only the post-pool pending roles carry the W-number
            // prefix ("13-T4", "14-S4", "15-S5", the opening build's
            // _pendingWorkerRoles). The 1-T1/2-T2/... form is the DISPLAY
            // prefix from the mineral chain (mineral.Label = "{Index}-{label}",
            // TeamLabelRegistrationHelper.SetFinalLabel) — it is NOT a worker
            // label. The telemetry proves the damage: at the f1055 latch only
            // 13-T4 and 14-S4 resolved (their instruction pointers reset to 0
            // at f1055) — the other eleven seats were skipped as "no live
            // label" and kept their frozen opening books, so 11 workers went
            // engine-default while 2 were rebooked.
            var seats = new (string Label, OrderedMineral Mineral, int Kind)[]
            {
                ("T1", ta, TaLoop),
                ("T2", ta, TaLoop),
                ("B2", bb, TailB),
                ("S1", sa, TailA),
                ("S2", sb, S2LoopKind),
                ("B1", ba, TailHoldFreeB),
                ("Y3", ya, TailHoldFreeA),
                ("Y1", ya, TailHoldFreeA),
                ("Y2", yb, TailB),
                ("B3", ba, TailHoldFreeB),
                ("13-T4", tb, TailCalcFlipB),
                ("14-S4", sa, TailA),
                ("15-S5", sb, TailB),
            };

            var labelService = BabySharkAI.Instance?.MiningManager?.WorkerLabelService;
            var relativeFrame = Settings.GetRelativeFrame(frame);
            var seeded = 0;
            var skipped = 0;
            foreach (var (label, mineral, kind) in seats)
            {
                var tag = labelService?.GetTag(label) ?? 0;
                if (tag != 0 && _steadySeededTags.Contains(tag))
                {
                    continue; // already rebooked by an earlier retry pass
                }
                if (tag == 0)
                {
                    skipped++;
                    // Per-seat, not just the count: run 20261213215426 latched
                    // with 11 silent skips ("seeded 2 (skipped 11)") and the
                    // console gave no hint WHICH seats died — the fix is to
                    // name every skipped seat so a label mismatch is visible
                    // the first frame it happens.
                    Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} seat {label}: no live tag in the label service — SKIPPED");
                    continue; // no live worker under this label yet (15-S5 pre-hatch) — retried next frame until it resolves
                }
                // THE SEND (owner law 2026-12-14 08:39 — the pattern — and 09:35
                // "when the MH starts the books stop and they auto mine... I
                // want them to continue speed mining"): the rebook must TAKE
                // OVER the worker, not wait for it to walk into gate range.
                // Row 0 is the plain opening-book gather (GatherRow verbatim —
                // "sent to a mineral ordered to harvest"): NoCondition fires
                // it from ANYWHERE on its frame (the GatherRow law: a
                // condition-gated gather onto a mineral never fires as a
                // walk), re-targeting the engine's persistent harvest loop
                // onto the seat mineral. The send arms the wait-nudge net
                // (manager ~line 3503: every blackrockswteal gather send
                // arms it), which re-Smarts the mineral every 14 frames
                // while the book parks at the tail's hf45 wait (the
                // parkedOnBrsHfWait case exists for exactly this) until the
                // harvest is ours. The distance-gated pounce this replaces
                // could never send to a worker auto-mining elsewhere — its
                // 1.5u literal gate failed, no SMART ever went out, the
                // nudge never armed, and the book sat silent while the
                // engine mined (runs 2026121410xx: "the books stop and they
                // auto mine").
                // skipFlipWait: true on EVERY steady seat (owner law 2026-12-14
                // 18:51) — the hf43 wait cannot pass under the engine's
                // pre-takeover rotation (measured: T2 parked 4200 frames);
                // the cargo-gated flip move paces the loop on the pickup edge.
                // Carrying at seed (run 20261215122455, S2/Y2/B2/13-T4): OMIT
                // the send. A carrier rebooked with the send sits with the
                // send held by the gather-while-carrying guard (NoCondition
                // break) while every row behind it — the flip move, the
                // LastFrameReturn that deposits — is unreachable; the engine
                // 1184 then died at the hatchery rim (orderless while
                // carrying f1057/1079/1082/1087) and the worker froze with
                // cargo for the rest of the game. Without the send the loop
                // starts at the cargo-gated flip move: it fires queued
                // immediately, the return row fires at the face, the deposit
                // lands, and the loop gather (which arms the nudge net like
                // any blackrockswteal gather send) takes over after.
                var unit = observation.Observation.RawData.Units.FirstOrDefault(u => u != null && u.Tag == tag);
                var carryingAtSeed = unit != null && unit.BuffIds != null && unit.BuffIds.Any(b => b == 271 || b == 272);
                var book = new List<WorkerInstruction>();
                if (!carryingAtSeed)
                {
                    book.Add(GatherRow(mineral.UnitTag, 0)); // [0] the send
                }
                switch (kind)
                {
                    case TaLoop:
                        AddTaLoop(book, ta, hatchPos, skipFlipWait: true);
                        break;
                    case TailA:
                        AppendSpeedLoopTail(book, mineral, hatchPos, TaThruChainDepth, skipFlipWait: true);
                        break;
                    case TailB:
                        AppendSpeedLoopTail(book, mineral, hatchPos, TbThruChainDepth, skipFlipWait: true);
                        break;
                    case TailHoldFreeA:
                        AppendSpeedLoopTail(book, mineral, hatchPos, TaThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true, skipFlipWait: true);
                        break;
                    case TailHoldFreeB:
                        AppendSpeedLoopTail(book, mineral, hatchPos, TbThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true, skipFlipWait: true);
                        break;
                    case TailCalcFlipB:
                        AppendSpeedLoopTail(book, mineral, hatchPos, TbThruChainDepth, calcFlipThru: true, skipFlipWait: true);
                        break;
                    case S2LoopKind:
                        AddS2Loop(book, sb, hatchPos, skipFlipWait: true);
                        break;
                }
                SeedBook(tag, book, relativeFrame, $"steady {label} on {mineral.FinalLabel}");
                _steadySeededTags.Add(tag);
                seeded++;
            }
            if (_steadySeededTags.Count == 0)
            {
                // Never latch a total miss (run 20261213215426's real-world
                // case: every seat skipped on a label mismatch and the latch
                // fired anyway, permanently sentencing all twelve to their
                // dying opening books — the never-default law violated by
                // construction). No steady book seeded -> retry next frame;
                // the per-seat skip lines above name the failing lookups.
                Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} MH started but ZERO steady books seeded (skipped {skipped}) — NOT latching, retrying next frame");
                return;
            }
            // Latch ONLY when every seat is rebooked (run 20261215093740
            // 15-S5): a seat skipped for a not-yet-live tag used to be
            // abandoned at the latch — its opening tail then deadlocked
            // under post-MH contention and the worker spent the rest of the
            // game under engine + wait-nudge control. While any seat is
            // still pending, keep retrying (the per-seat skip line above
            // names it every frame so a permanently missing label is
            // visible immediately).
            if (skipped > 0)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} seeded {seeded} steady books, still waiting on {skipped} seat(s) — NOT latching, retrying next frame");
                return;
            }
            _steadySeeded = true;
            Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY] frame={frame} the Hatchery started — the opening books END here; seeded {seeded} steady-state books (no STOP — the pattern rides the harvest loop; all seats rebooked)");
        }

        // T1/T2's TA champion loop (TrySeed W3 rows 3-8 verbatim: the
        // -30deg chain, the EggReturn last-frame return, the hf43 partner
        // trigger on the gather). skipFlipWait (owner 2026-12-14 18:51): the
        // steady rebook omits the hf43 wait — see AppendSpeedLoopTail; the
        // cargo-gated flip move paces the loop on the pickup edge.
        private static void AddTaLoop(List<WorkerInstruction> book, OrderedMineral ta, Vector2Dto hatchPos, bool skipFlipWait = false)
        {
            var (rpX, rpY) = HatcheryReturnPoint(ta.Position, hatchPos);
            var theta = TaThruDeg * Math.PI / 180.0;
            var ux = (double)(hatchPos.X - ta.Position.X);
            var uy = (double)(hatchPos.Y - ta.Position.Y);
            var len = Math.Sqrt(ux * ux + uy * uy);
            ux /= len;
            uy /= len;
            var chainX = (float)(ta.Position.X + TaThruChainDepth * (ux * Math.Cos(theta) - uy * Math.Sin(theta)));
            var chainY = (float)(ta.Position.Y + TaThruChainDepth * (ux * Math.Sin(theta) + uy * Math.Cos(theta)));
            var loopStart = book.Count;
            if (!skipFlipWait)
            {
                book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames));
            }
            var flip = MoveRow(rpX, rpY, -1);
            flip.Queue = true;
            flip.NoCondition = true;
            flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            book.Add(flip);
            book.Add(LastFrameReturnRow(ta, hatchPos)); // TA -> EggReturn gate (owner law 2026-12-13 09:31)
            var chain = MoveRow(chainX, chainY, -1);
            chain.Queue = true;
            chain.NoCondition = true;
            book.Add(chain);
            var gather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + GatherGateTol);
            gather.RequireHarvestFrames = GatherHarvestFrames;
            book.Add(gather);
            book.Add(JumpRow(loopStart));
        }

        // S2's custom SB loop (TrySeed W6 rows 2-7 verbatim: the 1.2u @
        // 0deg on-line thru, the 1.6 gather gate, the hf43 partner trigger
        // while 15-S5 shares SB). skipFlipWait (owner 2026-12-14 18:51):
        // the steady rebook omits the hf43 wait — see AppendSpeedLoopTail.
        private void AddS2Loop(List<WorkerInstruction> book, OrderedMineral sb, Vector2Dto hatchPos, bool skipFlipWait = false)
        {
            var (rpX, rpY) = HatcheryReturnPoint(sb.Position, hatchPos);
            var theta = S2ThruDeg * Math.PI / 180.0;
            var ux = (double)(hatchPos.X - sb.Position.X);
            var uy = (double)(hatchPos.Y - sb.Position.Y);
            var len = Math.Sqrt(ux * ux + uy * uy);
            ux /= len;
            uy /= len;
            var thruX = (float)(sb.Position.X + S2ThruDepth * (ux * Math.Cos(theta) - uy * Math.Sin(theta)));
            var thruY = (float)(sb.Position.Y + S2ThruDepth * (ux * Math.Sin(theta) + uy * Math.Cos(theta)));
            var loopStart = book.Count;
            if (!skipFlipWait)
            {
                book.Add(HarvestFramesWaitRow(sb.UnitTag, FaceHarvestFrames));
            }
            var flip = MoveRow(rpX, rpY, -1);
            flip.Queue = true;
            flip.NoCondition = true;
            flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            book.Add(flip);
            book.Add(LastFrameReturnRow(sb, hatchPos));
            var chain = MoveRow(thruX, thruY, -1);
            chain.Queue = true;
            chain.NoCondition = true;
            book.Add(chain);
            var gather = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, S2GatherGate);
            if (S2SbPartnerTrigger)
            {
                gather.RequireHarvestFrames = GatherHarvestFrames;
            }
            book.Add(gather);
            book.Add(JumpRow(loopStart));
        }
    }
}
