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
    /// "BlackRockAIE-SW-Teal" OPENING — the SIMPLE BOOK (owner spec
    /// 2026-12-12 02:05/02:19): "A build order has ONE STARTING LIST of
    /// commands for workers to follow which the mining manager executes. A
    /// new test or idea is a new build order. Every profile should be a
    /// separate build order list of commands that the build manager loads
    /// on frame zero." Conditions: Frame, Position, Bank — for the first 30
    /// seconds (672 frames) the enemy cannot reach our base, so the opening
    /// book is exact frames.
    ///
    /// This class is the frame-0 state of the champion profile
    /// "Blackrock SW Teal 14-T4 SA (step)" with the 42-flag pile
    /// collapsed into inline constants — NO flags, NO per-frame state
    /// latches, NO flag-gated behavior branches, NO scan blocks beyond the
    /// owner's standing rules. What the old build computed through
    /// --brswalk/--brsmove/--brst2walk/--brst2burst/--brsloop/--brspool388/
    /// --brspool388t3late/--brspool388stay/--brs13morph/--brs13t4keep/
    /// --brss2sb/--brslabeltest and a dozen more, this class states once,
    /// verbatim, at the point of use. Every row below was transcribed from
    /// BlackrockSwTealBuild.cs (the old file keeps its flags and stays
    /// untouched for the old profiles).
    ///
    /// Scope = the OPENING only (owner's 672-frame frame): the f0 13-T4
    /// morph (kept egg, rallied to TB on observation), the 12 workers'
    /// books (the labeltest seat composition — the screen shows
    /// 3-T3/2-T2/1-T1/4-B2/5-S1/6-S2/7-B1/8-S3/9-Y3/10-Y1/11-Y2/12-B3),
    /// T3's bank-200 Spawning Pool build row. The post-opening beats
    /// (Macro Hatchery, 14-T4 onboarding, the production ladder) are the
    /// NEXT build orders, not layers on this one.
    ///
    /// Per the owner's standing rules encoded here:
    /// - NO FAKE LABELS EVER (2026-12-12 00:27): no larva/egg is labeled.
    ///   The only labeling path is the unlabeled-WORKER scan below: when
    ///   the build sees a WORKER from observation WITHOUT a label, it gives
    ///   the next role from the queue (owner 2026-12-12 09:31 simple-book
    ///   spec: W13 = 13-T4, then W14 = 14-S4; when the queue is empty the
    ///   scan labels NOTHING — no invented roles).
    /// - Worker assignment is BY BUILD ORDER: this class is the Blackrock
    ///   SW Teal opening. Magannatha and other starts/maps are different
    ///   build orders (different classes), never a consequence of this one.
    /// - The instruction-set name "blackrockswteal" is a contract with the
    ///   mining manager's book executor (keyed behaviors) — do not rename.
    /// </summary>
    public class BlackrockSwTealOpeningBuild : BabySharkBuild
    {
        protected const string Set = "blackrockswteal";

        // ---- Champion constants (the collapsed flag pile; values = the
        // active champion profile 2026-12-11, defaults verified in
        // Settings.cs). Changing one of these IS a new build order per the
        // owner — edit deliberately, not incrementally.
        protected const int FaceHarvestFrames = 43;      // --brsfacehf (hf43 = flip-3)
        protected const int GatherHarvestFrames = 43;    // --brsgatherhf (partner mineral-walk trigger)
        // Owner law 2026-12-13 08:27: "Workers do not do Smart Returns. They are
        // given a move thru point and a Last frame return. They SHALL NOT BE
        // RETURNING CARGO UNDER SMART CONTROL UNTIL THEY ARE PAST THE
        // DECELERATION ZONE." Every speed-mining Return row now gates on the
        // SAME door literal its flip move targets (DistanceReturnRowAt), at
        // one frame of cruise. The old ReturnDist=1.0 enum gate fired ~1u
        // before the hatchery face, so the worker walked its final approach
        // under 1184 in the deceleration zone, steering onto the hatchery
        // center lane early (the f402 T1/T4 corridor contact, run
        // 20261213075744). 12-01 sweep measured D=0.3 banked f99 unchanged.
        // Owner 2026-12-13 08:58: the SMART return fires 2 FRAMES away —
        // 2 x 0.176 cruise = 0.35u.
        private const float LastFrameReturnDist = 0.35f;
        protected const float GatherGateTol = 0.4f;      // --brsgatetol
        protected const float TaThruChainDepth = 0.75f;  // --brstachaindepth (A-minerals)
        protected const float TbThruChainDepth = 0.6f;   // --brstbchaindepth (B-minerals)
        protected const int TaThruDeg = -30;             // --brstachaindeg (the on-line champion)
        private const int TbThruDeg = 0;               // --brstbchaindeg
        private const float PoolReturnDist = 0.25f;    // --brspoolretd (deposit-circle gate 2.75+0.25)
        private const float SaPinDepth = 0.35f;        // --brssapindepth (interior pin grind)
        protected const float S2ThruDepth = 1.2f;        // --brss2thrudepth (SB on-line thru)
        protected const int S2ThruDeg = 0;               // --brss2thrudeg
        private const int T1TaMoveFrame = 3;           // --brsmove=3
        private const int T1TaSmartFrame = 18;         // --brstasmart=18
        private const int T3MoveFrame = 3;             // --brst3move=3
        private const int T2BurstFrame = 10;           // --brst2burst=10 (egg-burst MOVE to TB center)
        private const float T2CorridorT = 0.25f;       // --brst2t=0.25 (corridor slide toward TA)
        // S2's SMART gate rides the thru depth (row-1 gate-depth law):
        // max(0.528, depth) + tol.
        protected const float S2GatherGate = 1.6f;       // max(0.528, 1.2) + 0.4

        // The one-shot latches: the f0 morph and the frame-0 seed. Nothing
        // else is stateful.
        private bool _seeded;
        private bool _seedPendingLogged;
        private bool _morphIssued;
        private bool _morphPendingLogged;
        // The --brsdrone150 one-shot (owner 2026-12-12 14:56): the second
        // drone morph, fired once at the first frame >= f150 with bank >= 50.
        private bool _earlyDroneIssued;
        // The --brspooldrone one-shot (owner 2026-12-12 17:54): the
        // post-pool drone morph, fired once the pool is observed with
        // bank >= 50.
        private bool _poolDroneIssued;
        // The --brsworker1083 one-shot (owner spec 2026-12-13 16:28
        // "around frame 1083 at 50 bank add a worker, morph a new egg"):
        // the next-worker drone morph, fired once at the first frame >=
        // f1083 with bank >= 50 and a live larva.
        private bool _worker1083Issued;
        // The --brsopenings3mh one-shot + the pickup-edge tracker (owner
        // spec 2026-12-11 10:23 — latch S3 CARRYING on its SA pickup edge;
        // _s3MhPrevCarrying starts true so the arm frame can never be
        // mistaken for an edge when S3 happens to be mid-return).
        private bool _s3MhSeeded;
        private bool _s3MhPrevCarrying = true;
        // NO FAKE LABELS (owner 2026-12-12 00:27): the roles handed to the
        // next unlabeled WORKERs seen from observation, IN ORDER (owner
        // 2026-12-12 09:31 simple-book spec: "The next role to be handed out
        // is W13 then W14"). Queue — not an open-ended counter — so a role
        // NAME can never be invented (the old N-T4 suffix pattern) and the
        // scan goes quiet once both books are handed out.
        private readonly Queue<string> _pendingWorkerRoles = new Queue<string>(new[] { "13-T4", "14-S4" });

        private string _seedPendingLastWhy = string.Empty;
        private int _seedPendingLastFrame = -1;

        public BlackrockSwTealOpeningBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        // The --brsdrone150 build order (owner spec 2026-12-12 14:56, after
        // the T1-pool "way too early" verdict): the T3-pool opening VERBATIM
        // + a SECOND drone morph — the first frame at/after f150 where the
        // bank is back to 50 (owner screenshot: bank 50 at f155, supply
        // 13/14). Overridden true by the Drone150 build class; the hatched
        // worker takes the next role from the queue (14-S4) through the
        // unlabeled-WORKER scan exactly like the f0 morph's 13-T4.
        protected virtual bool EarlySecondDrone => false;

        // The --brst1pastegg build order (owner specs 2026-12-12): T1 gets a
        // straight MOVE to TA's exact x,y at f0 (no mineral walk), and the
        // 13-T4 egg morph is delayed from f0 to f2 (owner 18:06 "Move the
        // egg to f2", was f3 per 17:20) so T1's f0 MOVE clears the egg's
        // spawn cell before the egg exists. Overridden true by the
        // T1PastEgg build class.
        protected virtual bool T1MoveWhenPastEgg => false;

        // The --brspooldrone build order (owner spec 2026-12-12 17:54 "give
        // me a second egg at 50 after the pool starts"): on top of the
        // T1PastEgg variant, a SECOND drone morph — the first frame the
        // Spawning Pool is observed morphing with bank >= 50 and a live
        // larva. Overridden true by the T1PastEggPoolDrone build class.
        protected virtual bool SecondDroneAfterPool => false;

        // The --brsworker1083 build order (owner spec 2026-12-13 16:28
        // "around frame 1083 at 50 bank add a worker, morph a new egg" —
        // owner screenshot: f1083, bank 50, supply 12/14): on top of the
        // build it derives from, ONE more drone morph — the first frame at/
        // after f1083 with bank >= 50 and a live larva. Overridden true by
        // the Worker1083 build class; the hatched worker takes the next role
        // from the queue through the unlabeled-WORKER scan below.
        protected virtual bool WorkerAt1083 => false;

        // The 15-S5 role for the --brsworker1083 hatched worker (owner spec
        // 2026-12-13 16:43 "Start That Worker out as 15-S5"): ONE extra role
        // enqueued behind 14-S4, handed to the next unlabeled WORKER by the
        // scan. Null in every other build order (the queue stays {13-T4,
        // 14-S4} there). Overridden by the Worker1083 build class.
        protected virtual string ExtraPendingRole => null;

        // S2's SB loop gather carries the hf43 partner trigger while 15-S5
        // shares SB (owner spec 2026-12-13 16:43 "it will take turns with
        // 6-S2 on SB" — the T1/T3 TA alternation law: BOTH sides of the
        // pair carry the trigger). Flipped true ONLY by the Worker1083
        // build class; every other build keeps the solo champion S2
        // (RequireHarvestFrames stays -1 on its loop gather).
        protected virtual bool S2SbPartnerTrigger => false;

        // The --brsopenings3mh build order (owner specs 2026-12-11 10:23/
        // 10:41/11:13/13:02 — the S3 champion builds the Macro Hatchery
        // like the B1 champion did; ported from the retired --brsmh12s3
        // chain into the simple book 2026-12-12 21:24 "build it"): once the
        // Spawning Pool is observed AND the bank has re-armed to >= 170
        // (the champion's --brsmh12bank=170 — post-pool that is the climb
        // toward the 300 hatchery cost), S3's NEXT SA pickup edge replaces
        // its speed loop with the MH run book. Overridden true by the
        // BlackrockSwTealOpeningS3MhBuild class.
        protected virtual bool S3BuildsMacroHatchery => false;

        // The S3-MH constants (the retired --brsmh12s3 defaults the owner
        // championed 2026-12-11; same map, same hatchery, same SA — the
        // relative offsets transfer to the new cadence).
        private const int MhArmBank = 170;            // --brsmh12bank (champion 170)
        private const int MhBuildBank = 300;          // --brsmh12buildbank (the hatchery cost)
        private const float MhS3AimEast = 8f;         // owner 10:23 "8 East of the Hatchery"
        private const float MhS3AimNorth = 1.5f;      // owner 10:41 "1.5u N / 8u E"
        private const int MhReturnOffset = 33;        // owner f933 - f900 (the flip anchor)
        private const int MhThruOffset = 55;          // owner f955 - f900 (ramp end)
        private const float MhThruDepth = 1.584f;     // 3 x 0.528 (owner 15:15 "3 times the distance")
        private const float MhSiteGateTol = 0.35f;    // the past4 corridor lesson (0.25 missed by 0.005)

        public override void OnStart(int frame)
        {
            base.OnStart(frame);
            _seeded = false;
            _seedPendingLogged = false;
            _morphIssued = false;
            _morphPendingLogged = false;
            _earlyDroneIssued = false;
            _poolDroneIssued = false;
            _worker1083Issued = false;
            _s3MhSeeded = false;
            _s3MhPrevCarrying = true;
            _pendingWorkerRoles.Clear();
            _pendingWorkerRoles.Enqueue("13-T4");
            _pendingWorkerRoles.Enqueue("14-S4");
            if (!string.IsNullOrEmpty(ExtraPendingRole))
            {
                // The --brsworker1083 15-S5 role (owner 2026-12-13 16:43) —
                // null everywhere else, so the queue stays {13-T4, 14-S4}
                // in every other build order.
                _pendingWorkerRoles.Enqueue(ExtraPendingRole);
            }
            _seedPendingLastWhy = string.Empty;
            _seedPendingLastFrame = -1;
            Console.WriteLine("[BLACKROCK-SW-TEAL OPENING] simple book started — ONE frame-0 command list, no flags; waiting for map data + observation");
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            if (observation?.Observation?.RawData?.Units == null)
            {
                return Array.Empty<SC2APIProtocol.Action>();
            }
            var actions = new List<SC2APIProtocol.Action>();

            // (a) The f0 13-T4 morph (owner specs 2026-12-02 15:07 /
            // 2026-12-03 09:27 / 11:08): TRAIN_DRONE addressed to the LIVE
            // larva nearest S1's (W4's) f0 cell, by unit tag. The cell comes
            // from THIS game's own map data and the larva's tag from the raw
            // observation — whatever this game rolled, the addressed larva
            // is the one under S1 by construction. (Measured law: the game
            // morphs its OWN pick regardless of the addressee — the egg is
            // latched from observation below, never assumed.)
            // FIRST-EGG START f4 (owner spec 2026-12-13 16:17 "try f4" —
            // was f5 per 16:15, f2 in the --brst1pastegg variant, f0 in the
            // plain opening): the morph waits for f4 so T1's f0 MOVE clears
            // the egg's spawn cell first. The champion still morphs at the
            // first frame at/after f4 that the map data resolves.
            if (!_morphIssued && (int)observation.Observation.GameLoop >= 4)
            {
                var morphStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                var morphTeams = Globals.CurrentMapData?.TeamPatchAssignments?.ElementAtOrDefault(morphStartIndex);
                var s1Entry = morphTeams?.SelectMany(t => t?.Workers ?? new List<WorkerEntryDto>())
                    .FirstOrDefault(w => w != null && string.Equals(w.StartLabel, "W4", StringComparison.OrdinalIgnoreCase) && w.UnitTag != 0);
                var morphLarvae = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                if (s1Entry != null && morphLarvae.Count > 0)
                {
                    var s1x = s1Entry.Position.X;
                    var s1y = s1Entry.Position.Y;
                    var underS1 = morphLarvae
                        .OrderBy(u => (u.Pos.X - s1x) * (u.Pos.X - s1x) + (u.Pos.Y - s1y) * (u.Pos.Y - s1y))
                        .First();
                    _morphIssued = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING MORPH] frame={(int)observation.Observation.GameLoop} S1(W4) cell=({s1x:F3},{s1y:F3}) -> TRAIN_DRONE tag={underS1.Tag} (under S1; the GAME picks the actual larva — the egg is latched from observation)");
                    actions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { underS1.Tag },
                            },
                        },
                    });
                }
                else if (morphLarvae.Count > 0 && !_morphPendingLogged)
                {
                    // S1's cell not resolved from map data yet — say so once
                    // and keep waiting (do NOT latch, do NOT pick a
                    // substitute).
                    _morphPendingLogged = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING MORPH] frame={(int)observation.Observation.GameLoop} S1 (W4) not resolved from map data (startIndex={morphStartIndex}) — morph waiting");
                }
            }

            // (a2) The early second drone (--brsdrone150, owner spec
            // 2026-12-12 14:56 — the T1-pool variant was "way too early";
            // copy the T3 version and around f150-156 at 50 bank start
            // another drone): the first frame at/after f150 where the bank
            // is back to 50 (owner screenshot: bank 50 at f155, supply
            // 13/14). One-shot. The larva is addressed by tag; the GAME
            // picks the actual larva (the measured law from the f0 morph).
            // The hatched worker takes the next role from the queue
            // (14-S4) through the unlabeled-WORKER scan (d) below — same
            // path as the f0 morph's 13-T4.
            if (EarlySecondDrone && !_earlyDroneIssued)
            {
                var droneFrame = (int)observation.Observation.GameLoop;
                var droneLarvae = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                if (droneFrame >= 150
                    && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50
                    && droneLarvae.Count > 0)
                {
                    _earlyDroneIssued = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING EARLY DRONE] frame={droneFrame} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} larvae={droneLarvae.Count} -> TRAIN_DRONE addressed-to larva tag={droneLarvae[0].Tag} (the GAME selects the actual larva)");
                    actions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { droneLarvae[0].Tag },
                            },
                        },
                    });
                }
            }

            // (a4) The post-pool second drone (--brspooldrone, owner spec
            // 2026-12-12 17:54 "give me a second egg at 50 after the pool
            // starts"): the first frame the Spawning Pool is observed
            // morphing (self ZERG_SPAWNINGPOOL in the raw observation) with
            // bank >= 50 and a live larva, TRAIN_DRONE — the GAME selects
            // the actual larva (the measured law). One-shot. The hatched
            // worker takes the next role from the queue (14-S4) through
            // the unlabeled-WORKER scan (d) below.
            if (SecondDroneAfterPool && !_poolDroneIssued)
            {
                var poolStarted = observation.Observation.RawData.Units
                    .Any(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_SPAWNINGPOOL);
                var poolLarvae = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                if (poolStarted
                    && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50
                    && poolLarvae.Count > 0)
                {
                    _poolDroneIssued = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING POOL DRONE] frame={(int)observation.Observation.GameLoop} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} larvae={poolLarvae.Count} -> TRAIN_DRONE addressed-to larva tag={poolLarvae[0].Tag} (the GAME selects the actual larva)");
                    actions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { poolLarvae[0].Tag },
                            },
                        },
                    });
                }
            }

            // (a5) The f1083 next worker (--brsworker1083, owner spec
            // 2026-12-13 16:28 "around frame 1083 at 50 bank add a worker,
            // morph a new egg"): the first frame at/after f1083 with bank
            // >= 50 and a live larva, TRAIN_DRONE — the GAME selects the
            // actual larva (the measured law). One-shot. The hatched worker
            // takes the next role from the queue through the
            // unlabeled-WORKER scan (d) below.
            if (WorkerAt1083 && !_worker1083Issued)
            {
                var w1083Frame = (int)observation.Observation.GameLoop;
                var w1083Larvae = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                if (w1083Frame >= 1083
                    && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50
                    && w1083Larvae.Count > 0)
                {
                    _worker1083Issued = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING WORKER 1083] frame={w1083Frame} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} larvae={w1083Larvae.Count} -> TRAIN_DRONE addressed-to larva tag={w1083Larvae[0].Tag} (the GAME selects the actual larva)");
                    actions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { w1083Larvae[0].Tag },
                            },
                        },
                    });
                }
            }

            // (b) The frame-0 seed: ONE composition of 12 worker books.
            if (!_seeded)
            {
                TrySeed((int)observation.Observation.GameLoop, observation);
                return actions.Count > 0 ? actions : Array.Empty<SC2APIProtocol.Action>();
            }

            // (c) REMOVED 2026-12-12 (owner report 07:29 "I should not be
            // seeing this worker go straight for TA"): the egg latch + TB
            // rally never reached TB (RALLY_MORPHING_UNIT on the egg does
            // not stick — the unrallied hatchling auto-harvested the
            // nearest mineral, TA, in runs 040209/072328/072923) and the
            // new worker's opening is now its BOOK (mineral walk SA ->
            // position TB -> wait for a turn), seeded by the scan below.
            // The egg keeps NO label and NO rally (the no-fake-labels
            // rule); the f0 morph (a) stays.

            // (d) NO FAKE LABELS EVER (owner 2026-12-12 00:27 — "THIS NEEDS
            // TO BE THE LAST TIME"): the ONLY labeling path. When the build
            // sees a WORKER from observation WITHOUT a label, it gives the
            // next role. Larvae/eggs are NEVER labeled — the tag DIES at
            // morph/hatch and the label rots on a dead unit. The S1 probe
            // gates on the canon labels having landed (without it the scan
            // could label one of the twelve during f0 seeding); the
            // AssignedWorkers check protects a canon worker whose label
            // hasn't landed yet.
            if ((BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("S1") ?? 0) != 0)
            {
                var ruleStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                var ruleAssigned = Globals.CurrentMapData?.AssignedWorkers?.ElementAtOrDefault(ruleStartIndex);
                foreach (var ruleDrone in observation.Observation.RawData.Units.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_DRONE))
                {
                    if (_pendingWorkerRoles.Count == 0)
                    {
                        break;
                    }
                    if (!string.IsNullOrEmpty(BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetLabel(ruleDrone.Tag)))
                    {
                        continue;
                    }
                    if (ruleAssigned?.Any(a => a != null && a.UnitID == ruleDrone.Tag) == true)
                    {
                        continue;
                    }
                    var ruleRole = _pendingWorkerRoles.Dequeue();
                    Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING ROLE] frame={(int)observation.Observation.GameLoop} unlabeled worker tag={ruleDrone.Tag} @({ruleDrone.Pos.X:F3},{ruleDrone.Pos.Y:F3}) -> {ruleRole} (the NEW RULE: label the next unlabeled WORKER from observation; eggs/larvae are NEVER labeled)");
                    BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.SetLabel(ruleRole, ruleDrone.Tag);
                    SeedWorkerOpeningBook(ruleDrone.Tag, (int)observation.Observation.GameLoop, ruleRole, observation);
                }
            }

            // (e) The S3 Macro Hatchery builder (--brsopenings3mh, owner specs
            // 2026-12-11 10:23/10:41/11:13/13:02 — the S3 champion builds the
            // MH like the B1 champion did; ported from the retired --brsmh12s3
            // chain into the simple book 2026-12-12 21:24 "build it"). Arm
            // gate: the Spawning Pool observed AND the bank re-armed to >=
            // 170 (the champion's --brsmh12bank — post-pool that is the climb
            // toward the 300 hatchery cost, never the pre-pool bank). Latch:
            // S3 CARRYING on its SA pickup edge (the cargo-buff edge is the
            // physical flip — the staymin law), then SeedBook REPLACES the
            // speed loop with the MH run book (the old phase-A law):
            //   [0] carry MOVE to hatch+(8E,1.5N) — NoCondition+RequireCargo,
            //       fires on the pickup edge (owner 10:23/10:41);
            //   [1] SMART return cargo at seed+33 (owner f933-f900);
            //   [2] the deposit-edge release (the bare Wait = the
            //       CargoReturned pass);
            //   [3] the exit MOVE back to the same aim (the f936-954 ramp
            //       runs on this leg);
            //   [4] the move-thru past the MH site — the aim->site line,
            //       1.584u (3 x 0.528, owner 15:15) past the site, at
            //       seed+55 (owner f955-f900 = ramp end);
            //   [5] the run-in MOVE to the site — CONDITION-gated (tol 0.35,
            //       the past4 corridor lesson: 0.25 missed by 0.005) +
            //       RequireNoCargo, so it fires one frame before the pass
            //       and interrupts the thru at cruise — the old phase-B
            //       driver's snap expressed as a book row;
            //   [6] the bank wait — 300 (the hatchery cost);
            //   [7] the queued BUILD_HATCHERY — Point=MacroHatcherySite, the
            //       manager resolves the latched snap live (the verified
            //       zergling-gap placement from the owner's 12-10 12:51
            //       verdict).
            // 14-S4's book (TB once -> Speed Mine SA) backfills S3's SA seat
            // — owner 2026-12-11 16:43.
            if (S3BuildsMacroHatchery && !_s3MhSeeded)
            {
                var mhS3Tag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("S3") ?? 0;
                var mhS3Unit = mhS3Tag != 0
                    ? observation.Observation.RawData.Units.FirstOrDefault(u => u != null && u.Tag == mhS3Tag && u.UnitType == (uint)UnitTypes.ZERG_DRONE)
                    : null;
                if (mhS3Unit != null)
                {
                    var mhCarrying = mhS3Unit.BuffIds != null && mhS3Unit.BuffIds.Any(b => b == 271 || b == 272);
                    var mhPoolObserved = observation.Observation.RawData.Units
                        .Any(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_SPAWNINGPOOL);
                    var mhBank = observation.Observation.PlayerCommon?.Minerals ?? 0;
                    if (mhPoolObserved && mhBank >= MhArmBank && mhCarrying && !_s3MhPrevCarrying
                        && Settings.RuntimeWorkers.TryGetValue(mhS3Tag, out var mhRt)
                        && mhRt.Instructions != null && mhRt.Instructions.Count > 0)
                    {
                        var mhFrame = (int)observation.Observation.GameLoop;
                        if (TryBuildS3MhRunBook(mhFrame, observation, out var mhBook, out var mhDesc))
                        {
                            _s3MhSeeded = true;
                            SeedBook(mhS3Tag, mhBook, mhFrame, "S3-MH");
                            Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING S3-MH] frame={mhFrame} bank={mhBank} S3 (tag={mhS3Tag}) latched carrying @({mhS3Unit.Pos.X:F3},{mhS3Unit.Pos.Y:F3}) — MH run book seeded: {mhDesc}");
                        }
                        else
                        {
                            Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING S3-MH] frame={mhFrame} S3 eligible but the run book build failed — retrying next eligible edge");
                        }
                    }
                    _s3MhPrevCarrying = mhCarrying;
                }
            }

            return actions.Count > 0 ? actions : Array.Empty<SC2APIProtocol.Action>();
        }

        // The post-pool workers' opening books (owner 2026-12-12 09:31
        // simple-book spec, verbatim):
        //   W13 "13-T4": +0 assign label, +6 mineral walk SA, +12 park and
        //     wait at TB for harvest frames > 32, then Speed Mine TB.
        //   W14 "14-S4": +0 assign label, +6 mineral walk SA, +18 (longer
        //     walk) park and wait at TB for harvest frames > 32, then mine
        //     TB ONCE, return at the SA-TB return point, then Speed Mine SA.
        // Seeded the frame the hatchling is labeled; every row is relative
        // to that frame. The worker also gets its AssignedWorkerDto entry
        // at seed time (owner law 2026-12-12 14:14 — NEVER an unassigned
        // worker), so every row resolves exactly like the 12 champions'
        // rows: enum return gates at the mineral's OWN dat return point
        // (TB's and TA's are distinct — owner 2026-12-12 14:09), the
        // collision avoidance / spread / nudge machinery sees the worker,
        // and the hf43 partner trigger alternates the pair on the mineral.
        private void SeedWorkerOpeningBook(ulong droneTag, int frame, string role, ResponseObservation observation)
        {
            if (droneTag == 0)
            {
                return;
            }
            // The guard is INSTRUCTIONS-empty, not tag-presence:
            // ObservationManager auto-registers every observed worker in
            // RuntimeWorkers (managers/ObservationManager.cs ~360), so a
            // freshly hatched drone is ALREADY in the dictionary the frame
            // the scan sees it — a ContainsKey guard silently skipped every
            // seed (runs 072328/072923: 13-T4 labeled, zero commands, and
            // its unrallied default walked it onto TA).
            if (Settings.RuntimeWorkers.TryGetValue(droneTag, out var existing) && existing.Instructions.Count > 0)
            {
                return;
            }
            var bookStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var bookMinerals = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(bookStartIndex);
            var bookSa = bookMinerals?.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var bookTb = bookMinerals?.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var bookSb = bookMinerals?.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // 15-S5's book references SB only (owner 2026-12-13 16:43); the
            // TB/SA pair stays mandatory for 13-T4 / 14-S4.
            if (role == "15-S5" ? bookSb == null : (bookSa == null || bookTb == null))
            {
                return;
            }
            // The hatchery comes from LIVE observation (same resolution as
            // TrySeed — nearest own ZERG_HATCHERY to SA), not map data.
            var bookHatch = observation.Observation.RawData.Units
                .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY)
                .OrderBy(u => (u.Pos.X - bookSa.Position.X) * (u.Pos.X - bookSa.Position.X) + (u.Pos.Y - bookSa.Position.Y) * (u.Pos.Y - bookSa.Position.Y))
                .FirstOrDefault();
            if (bookHatch == null)
            {
                return;
            }
            var bookHatchPos = new Vector2Dto(bookHatch.Pos.X, bookHatch.Pos.Y, bookHatch.Pos.Z);

            // EVERY WORKER HAS AN ASSIGNMENT (owner law 2026-12-12 14:14 —
            // "NEVER NEVER NEVER does a worker have no assignment"). The
            // post-pool worker gets a REAL AssignedWorkerDto entry in the
            // current spawn's list, MiningTargets pointed at the minerals
            // its book references — the same contract RewriteTargets gives
            // 5-S1 (without the mineral in MiningTargets the Return-row
            // Point=Return resolution stalls, run 20261212030932). With
            // the entry, the book uses the STANDARD champion rows: the
            // return gates resolve the mineral's OWN dat return point
            // (TB's and TA's are distinct points — owner 2026-12-12 14:09),
            // the flip moves ride the same HatcheryReturnPoint literals
            // every champion book uses, and the collision avoidance /
            // spread / nudge machinery sees the worker like any other.
            var spawnAssignments = Globals.CurrentMapData?.AssignedWorkers?.ElementAtOrDefault(bookStartIndex);
            if (spawnAssignments == null)
            {
                return;
            }
            if (spawnAssignments.Any(a => a != null && a.UnitID == droneTag))
            {
                return;
            }
            var bookRole = role.Contains('-') ? role.Substring(role.IndexOf('-') + 1) : role;
            var book = role == "15-S5"
                ? new List<WorkerInstruction>
                {
                    GatherRow(bookSb.UnitTag, 6), // 0: +6 mineral walk SB (the initial order, 5-7f after the label)
                    MoveRow(bookSb.Position.X, bookSb.Position.Y, 12), // 1: park at SB (the stay)
                }
                : new List<WorkerInstruction>
                {
                    GatherRow(bookSa.UnitTag, 6), // 0: +6 mineral walk SA (the initial order, 5-7f after the label)
                    MoveRow(bookTb.Position.X, bookTb.Position.Y, role == "14-S4" ? 18 : 12), // 1: park at TB (S4's longer walk is +18)
                };
            if (role == "15-S5")
            {
                // owner spec 2026-12-13 16:43: "f1386 make it stay and wait
                // for SB to flip, it will take turns with 6-S2 on SB".
                // RequireFrame is ABSOLUTE (the manager's absolute-window
                // law: a row carrying RequireFrame holds until the game
                // reaches that frame), so the stay cannot fire before
                // f1386 whatever the seed frame. The hf32 + the
                // gather-send gate hold the SMART while S2's cycle is
                // busy (owner park law 2026-12-02 11:26).
                var s5Wait = DistanceGatherRow(bookSb.UnitTag, bookSb.Position.X, bookSb.Position.Y, TbThruChainDepth + GatherGateTol); // 2: f1386 stay-and-wait pounce on SB
                s5Wait.RequireHarvestFrames = 32;
                s5Wait.RequireFrame = 1386;
                book.Add(s5Wait);
            }
            else
            {
                var pounce = DistanceGatherRow(bookTb.UnitTag, bookTb.Position.X, bookTb.Position.Y, TbThruChainDepth + GatherGateTol); // 2: park-and-wait pounce on TB
                pounce.RequireHarvestFrames = 32; // owner spec: "harvest frame greater than 32"
                book.Add(pounce);
            }
            if (role == "13-T4")
            {
                spawnAssignments.Add(new AssignedWorkerDto
                {
                    UnitID = droneTag,
                    Role = bookRole,
                    TownHallUnitID = bookHatch.Tag,
                    MiningTargets = new List<MiningTargetDto> { BuildMiningTarget(bookTb, bookHatch.Tag) },
                });
                AppendSpeedLoopTail(book, bookTb, bookHatchPos, TbThruChainDepth, calcFlipThru: true); // 3+: Speed Mine TB (the standard champion tail — enum return at TB's own point, hf43 partner alternation with T2; the FLIP move resolves FlipThru, owner spec 2026-12-12 19:44: T4 can harvest off the mineral-center line, so its flip-leg thru is calculated live from its own position)
            }
            else if (role == "14-S4")
            {
                spawnAssignments.Add(new AssignedWorkerDto
                {
                    UnitID = droneTag,
                    Role = bookRole,
                    TownHallUnitID = bookHatch.Tag,
                    MiningTargets = new List<MiningTargetDto> { BuildMiningTarget(bookTb, bookHatch.Tag), BuildMiningTarget(bookSa, bookHatch.Tag) },
                });
                // Mine TB once, then Speed Mine SA. The once-only return uses
                // the ENUM row (TB's own dat return point — the walk leg
                // crosses it dead-on); the SA tail is the standard champion
                // tail (S1's partner, hf43 alternation).
                var (tbRpX, tbRpY) = HatcheryReturnPoint(bookTb.Position, bookHatchPos);
                book.Add(HarvestFramesWaitRow(bookTb.UnitTag, FaceHarvestFrames)); // 3: own hf43 (its flip-3)
                var s4Flip = MoveRow(tbRpX, tbRpY, -1);
                s4Flip.Queue = true;
                s4Flip.NoCondition = true;
                s4Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
                book.Add(s4Flip);                             // 4: queued flip move — the champion-standard TB thru point
                book.Add(LastFrameReturnRow(bookTb, bookHatchPos)); // 5: last-frame SMART return at the flip move's own door literal (owner law 2026-12-13; TA/TB -> EggReturn gate)
                var s4Ux = (double)(bookHatchPos.X - bookSa.Position.X);
                var s4Uy = (double)(bookHatchPos.Y - bookSa.Position.Y);
                var s4Len = Math.Sqrt(s4Ux * s4Ux + s4Uy * s4Uy);
                var s4Chain = MoveRow((float)(bookSa.Position.X + TaThruChainDepth * s4Ux / s4Len), (float)(bookSa.Position.Y + TaThruChainDepth * s4Uy / s4Len), -1);
                s4Chain.Queue = true;
                s4Chain.NoCondition = true;
                book.Add(s4Chain);                            // 6: queued chain move-thru toward SA (the A-mineral thru depth)
                var s4Gather = DistanceGatherRow(bookSa.UnitTag, bookSa.Position.X, bookSa.Position.Y, TaThruChainDepth + GatherGateTol); // 7: pounce onto SA
                s4Gather.RequireHarvestFrames = 32;           // park on SA's busy line until the active miner's hf > 32
                book.Add(s4Gather);
                AppendSpeedLoopTail(book, bookSa, bookHatchPos, TaThruChainDepth); // 8+: Speed Mine SA (the standard champion tail — S1's partner)
            }
            else if (role == "15-S5")
            {
                spawnAssignments.Add(new AssignedWorkerDto
                {
                    UnitID = droneTag,
                    Role = bookRole,
                    TownHallUnitID = bookHatch.Tag,
                    MiningTargets = new List<MiningTargetDto> { BuildMiningTarget(bookSb, bookHatch.Tag) },
                });
                // owner spec 2026-12-13 16:43: "Start That Worker out as
                // 15-S5 with Speed Mining instruction for SB" — the
                // standard champion tail on SB (the B-mineral thru depth);
                // the tail's gather carries the hf43 partner trigger so
                // S5 holds while S2's cycle is active and walks in on
                // S2's flip — the take-turns pair (S2's side carries the
                // trigger too via S2SbPartnerTrigger in this build order).
                AppendSpeedLoopTail(book, bookSb, bookHatchPos, TbThruChainDepth); // 3+: Speed Mine SB
            }
            else
            {
                return; // unknown role — no book, no invention
            }
            SeedBook(droneTag, book, Settings.GetRelativeFrame(frame), role);
        }

        private static MiningTargetDto BuildMiningTarget(OrderedMineral m, ulong hatchTag)
        {
            return new MiningTargetDto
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
            };
        }

        /// <summary>
        /// The ONE STARTING LIST (owner 2026-12-12 02:05). Resolves THIS
        /// game's map data, workers, minerals, hatchery and pool placement,
        /// builds the 12 books, points each worker's MiningTargets at the
        /// minerals its book references (Harvest/Return-point resolution
        /// finds the row's TargetId), and hands every book to the mining
        /// manager's executor at the current relative frame. The build
        /// issues no further worker commands after this — the executor is
        /// the only command source.
        ///
        /// Seats (owner canon 2026-12-03 18:23 + 2026-12-06 08:12
        /// labeltest): W1=3-T3 W2=2-T2 W3=1-T1 W4=4-B2 W5=5-S1 W6=6-S2
        /// W7=7-B1 W8=8-S3 W9=9-Y3 W10=10-Y1 W11=11-Y2 W12=12-B3.
        ///
        /// Books (transcribed from the champion profile's effective frame-0
        /// state, old file references in each block):
        /// - W1 (3-T3): f0 TA mineral walk, f3 onto TA, engage at T1's
        ///   flip+2, one champion cycle, the swing chain onto the pool
        ///   burst line, ONE more champion cycle (--brspool388t3late), then
        ///   the pool run at flip 4 + bank-200 BuildSpawningPool
        ///   (--brspool388stay).
        /// - W2 (2-T2): f0 BB mineral walk, f10 egg-burst MOVE to TB center,
        ///   corridor-gated SMART, the hf43 champion loop, then the
        ///   bank-200 TB/TA switch tail.
        /// - W3 (1-T1): f0 TA mineral walk, f3 onto TA, f18 SMART, the
        ///   infinite champion loop (--brspool388t3late shape).
        /// - W4 (4-B2): f0 YA walk, f7 west footprint, f11 YA walk, f13
        ///   BB+0.2 NE, f35 SMART BB + champion tail.
        /// - W5 (5-S1): f0 2u east, f7 the S1 stand, f15 SMART SA, own-hf43
        ///   flip + distance return + champion tail (RewriteTargets {SA} —
        ///   5-S1 natively lacks SA; without it the book stalls at the
        ///   loop's Return row, the stay6 law).
        /// - W6 (6-S2): f0 move-thru 1.2u on the SB line, mid-flight SMART
        ///   (gate rides the thru depth), the solo champion loop on SB.
        /// - W7 (7-B1): f0 2u north, f7 the B1 stand, f15 SMART BA +
        ///   champion tail (cargo hold, free-only release, 1.5 gate).
        /// - W8 (8-S3): f0 TA walk, f7 south footprint, f16 pin grind on the
        ///   SA line, hf43 hold, +28 pounce re-gather, champion tail on SA.
        /// - W9 (9-Y3): f0 NW hug, f23 pin grind on the YA line, hf43 hold,
        ///   +28 pounce, champion tail on YA (cargo hold, free-only, 1.5).
        /// - W10 (10-Y1): f0 SA walk, f8 YA+0.2 SE, arrival SMART, own-hf43
        ///   flip + distance return + champion tail on YA (1.5, hold, free).
        /// - W11 (11-Y2): f0 SA walk, f14 YB+0.3 SE, arrival SMART, f20
        ///   SMART walk-thru to YB + champion tail on YB.
        /// - W12 (12-B3): f0 SA walk, f18 west footprint, f26 BA walk,
        ///   free-only release wait, arrival-gated first gather (1.5, hf
        ///   off) + champion tail on BA (1.5, hold, free).
        /// </summary>
        private void TrySeed(int frame, ResponseObservation observation)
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

            OrderedMineral ByLabel(string label) => minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, label, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);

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
                LogPending($"minerals not resolved yet (TA={(ta == null ? "missing" : "ok")} TB={(tb == null ? "missing" : "ok")} SA={(sa == null ? "missing" : "ok")} SB={(sb == null ? "missing" : "ok")} BA={(ba == null ? "missing" : "ok")} BB={(bb == null ? "missing" : "ok")} YA={(ya == null ? "missing" : "ok")} YB={(yb == null ? "missing" : "ok")})");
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
                LogPending("worker labels W1-W12 not all resolved yet");
                return;
            }

            var hatchery = snapshot.SelfUnits.Values
                .Where(u => u != null && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY)
                .OrderBy(u => DistanceSquared(u.Position, ta.Position))
                .FirstOrDefault();
            if (hatchery == null || hatchery.UnitTag == 0 || hatchery.Position == null)
            {
                LogPending("own hatchery not observed yet");
                return;
            }
            var hatchTag = hatchery.UnitTag;

            var relativeFrame = Settings.GetRelativeFrame(frame);

            // ---- Pool geometry (owner spec 2026-12-01 18:49 + 2026-12-08
            // 07:19, --brspool388): G = the hatchery deposit-circle exit on
            // the hatchery->pool line; the burst line TA->G; B = 4.0u past
            // G (the move-thru never decelerates before the deposit-circle
            // return interrupts it); the swing chain-thru 0.528 past TA's
            // rim on the burst line; the pool thru 0.528 past the pool.
            var poolPlacement = mapData.SpawningPoolPlacements?.ElementAtOrDefault(startIndex);
            if (poolPlacement == null || (poolPlacement.X == 0 && poolPlacement.Y == 0))
            {
                LogPending("spawning pool placement not resolved for this spawn");
                return;
            }
            var poolPx = poolPlacement.X;
            var poolPy = poolPlacement.Y;
            var hpX = (double)(poolPx - hatchery.Position.X);
            var hpY = (double)(poolPy - hatchery.Position.Y);
            var hpLen = Math.Sqrt(hpX * hpX + hpY * hpY);
            if (hpLen < 1e-6)
            {
                LogPending("spawning pool placement coincides with the hatchery");
                return;
            }
            var poolGx = (float)(hatchery.Position.X + 2.75 * hpX / hpLen);
            var poolGy = (float)(hatchery.Position.Y + 2.75 * hpY / hpLen);
            var ldX = (double)poolGx - ta.Position.X;
            var ldY = (double)poolGy - ta.Position.Y;
            var ldLen = Math.Sqrt(ldX * ldX + ldY * ldY);
            if (ldLen < 1e-6)
            {
                LogPending("pool burst line degenerate (TA on the pool-side rim point)");
                return;
            }
            ldX /= ldLen;
            ldY /= ldLen;
            var poolBx = (float)(poolGx + 4.0 * ldX);
            var poolBy = (float)(poolGy + 4.0 * ldY);
            var poolChainThruX = (float)(ta.Position.X + (TaThruChainDepth + 0.528) * ldX);
            var poolChainThruY = (float)(ta.Position.Y + (TaThruChainDepth + 0.528) * ldY);
            var tuX = (double)(poolPx - poolGx);
            var tuY = (double)(poolPy - poolGy);
            var tuLen = Math.Sqrt(tuX * tuX + tuY * tuY);
            tuX /= tuLen;
            tuY /= tuLen;
            var poolThruX = (float)(poolPx + 0.528 * tuX);
            var poolThruY = (float)(poolPy + 0.528 * tuY);

            // Shared TA geometry (W1/W2/W3 books).
            var (taRpX, taRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
            var taTheta = TaThruDeg * Math.PI / 180.0;
            var taUx = (double)(hatchery.Position.X - ta.Position.X);
            var taUy = (double)(hatchery.Position.Y - ta.Position.Y);
            var taUlen = Math.Sqrt(taUx * taUx + taUy * taUy);
            taUx /= taUlen;
            taUy /= taUlen;
            var taChainX = (float)(ta.Position.X + TaThruChainDepth * (taUx * Math.Cos(taTheta) - taUy * Math.Sin(taTheta)));
            var taChainY = (float)(ta.Position.Y + TaThruChainDepth * (taUx * Math.Sin(taTheta) + taUy * Math.Cos(taTheta)));

            // Shared SA geometry (W5/W7/W8 books — the labeltest pin stands
            // and the champion chains).
            var (saRpX, saRpY) = HatcheryReturnPoint(sa.Position, hatchery.Position);
            var saTheta = TaThruDeg * Math.PI / 180.0;
            var saUx = (double)(hatchery.Position.X - sa.Position.X);
            var saUy = (double)(hatchery.Position.Y - sa.Position.Y);
            var saUlen = Math.Sqrt(saUx * saUx + saUy * saUy);
            saUx /= saUlen;
            saUy /= saUlen;
            var saChainX = (float)(sa.Position.X + TaThruChainDepth * (saUx * Math.Cos(saTheta) - saUy * Math.Sin(saTheta)));
            var saChainY = (float)(sa.Position.Y + TaThruChainDepth * (saUx * Math.Sin(saTheta) + saUy * Math.Cos(saTheta)));

            // The labeltest pin stands: mineral + 0.35u INTERIOR on the
            // mineral->hatchery line (pool8 orange-point law — the engine
            // parks the SOLID body on the rim ON the line).
            var s3PinX = (float)(sa.Position.X + SaPinDepth * saUx);
            var s3PinY = (float)(sa.Position.Y + SaPinDepth * saUy);
            var yaUx = (double)(hatchery.Position.X - ya.Position.X);
            var yaUy = (double)(hatchery.Position.Y - ya.Position.Y);
            var yaUlen = Math.Sqrt(yaUx * yaUx + yaUy * yaUy);
            yaUx /= yaUlen;
            yaUy /= yaUlen;
            var y3PinX = (float)(ya.Position.X + 0.35 * yaUx);
            var y3PinY = (float)(ya.Position.Y + 0.35 * yaUy);

            // Hatchery footprint rim cells (half-extent 2.5 + the 0.375
            // worker radius puts the hug flush on the rim; +Y is north).
            var southFootY = hatchery.Position.Y - 2.5f + 0.375f;
            var westFootX = hatchery.Position.X - 2.5f + 0.375f;
            var nwHugX = hatchery.Position.X - 2.5f + 0.375f;
            var nwHugY = hatchery.Position.Y + 2.5f - 0.375f;

            // Shared SB geometry (W6 book).
            var (s2RpX, s2RpY) = HatcheryReturnPoint(sb.Position, hatchery.Position);
            var s2Ux = (double)(hatchery.Position.X - sb.Position.X);
            var s2Uy = (double)(hatchery.Position.Y - sb.Position.Y);
            var s2Ulen = Math.Sqrt(s2Ux * s2Ux + s2Uy * s2Uy);
            s2Ux /= s2Ulen;
            s2Uy /= s2Ulen;
            var s2ThruTheta = S2ThruDeg * Math.PI / 180.0;
            var s2ThruX = (float)(sb.Position.X + S2ThruDepth * (s2Ux * Math.Cos(s2ThruTheta) - s2Uy * Math.Sin(s2ThruTheta)));
            var s2ThruY = (float)(sb.Position.Y + S2ThruDepth * (s2Ux * Math.Sin(s2ThruTheta) + s2Uy * Math.Cos(s2ThruTheta)));

            // T2's corridor geometry (--brst2t=0.25): the TB-SA midpoint
            // slid 0.25 of the way toward TA's center.
            var t2X = (tb.Position.X + sa.Position.X) / 2f;
            var t2Y = (tb.Position.Y + sa.Position.Y) / 2f;
            t2X += (ta.Position.X - t2X) * T2CorridorT;
            t2Y += (ta.Position.Y - t2Y) * T2CorridorT;
            var corridorGateD = Math.Sqrt(
                ((double)tb.Position.X - t2X) * ((double)tb.Position.X - t2X)
                + ((double)tb.Position.Y - t2Y) * ((double)tb.Position.Y - t2Y))
                + GatherGateTol;
            var (tbRpX, tbRpY) = HatcheryReturnPoint(tb.Position, hatchery.Position);
            var tbUx = (double)(hatchery.Position.X - tb.Position.X);
            var tbUy = (double)(hatchery.Position.Y - tb.Position.Y);
            var tbUlen = Math.Sqrt(tbUx * tbUx + tbUy * tbUy);
            tbUx /= tbUlen;
            tbUy /= tbUlen;
            var tbChainX = (float)(tb.Position.X + TbThruChainDepth * tbUx);
            var tbChainY = (float)(tb.Position.Y + TbThruChainDepth * tbUy);

            // ================= W1 = 3-T3 (the pool builder) =================
            // Transcribed from the old file's --brspool388 + --brspool388t3late
            // + --brst3walk + --brst3move=3 + --brspool388stay builder branch.
            RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
            var w1Book = new List<WorkerInstruction>
            {
                GatherRow(ta.UnitTag, 0),                        // 0: f0 TA mineral walk (--brst3walk — harvest-state, the hug's MOVE burst T3 off the morphing larva)
                MoveRow(ta.Position.X, ta.Position.Y, T3MoveFrame), // 1: f3 position on T1
                HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames), // 2: T1's hf43 = its flip-3
            };
            // 3: entry gather — fires at T1's FLIP+2 (the pool1 cascade law:
            // firing at hf43 cascades the next wait on T1's still-active
            // count; flip+2 makes T3 the active harvester first).
            var t3Entry = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0);
            t3Entry.RelativeFrame = 5;
            w1Book.Add(t3Entry);
            // Set 2 — ONE champion cycle (the one-more-mineral vs the 292
            // builder book).
            w1Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 4: T3's own hf43 (set 1)
            var t3Flip = MoveRow(taRpX, taRpY, -1);
            t3Flip.Queue = true;
            t3Flip.NoCondition = true;
            t3Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w1Book.Add(t3Flip);                              // 5: queued flip move
            w1Book.Add(LastFrameReturnRow(ta, hatchery.Position)); // 6: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t3Chain = MoveRow(taChainX, taChainY, -1);
            t3Chain.Queue = true;
            t3Chain.NoCondition = true;
            w1Book.Add(t3Chain);                             // 7: queued chain move-thru (-30deg champion)
            var t3Gather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + GatherGateTol);
            t3Gather.RequireHarvestFrames = GatherHarvestFrames;
            w1Book.Add(t3Gather);                            // 8: gated gather
            // Flip 2 legs — the SWING chain puts set 3 ON the pool burst
            // line (hf trigger -1: T1 has flipped and left TA; an early fire
            // lands the engine's N face).
            w1Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 9: set 2 -> flip 2
            var t3Flip2 = MoveRow(taRpX, taRpY, -1);
            t3Flip2.Queue = true;
            t3Flip2.NoCondition = true;
            t3Flip2.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w1Book.Add(t3Flip2);                             // 10
            w1Book.Add(LastFrameReturnRow(ta, hatchery.Position)); // 11: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t3Swing = MoveRow(poolChainThruX, poolChainThruY, -1);
            t3Swing.Queue = true;
            t3Swing.NoCondition = true;
            w1Book.Add(t3Swing);                             // 12: swing chain-thru 0.528 past TA's rim on the TA->G line
            var t3SwingGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + 0.528 + 0.1);
            t3SwingGather.RequireHarvestFrames = -1;
            w1Book.Add(t3SwingGather);                       // 13
            // --brspool388t3late: ONE more champion cycle, so the pool run
            // departs T3's FLIP 4 instead of its flip 3.
            w1Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 14: set 3 -> flip 3
            var t3LateFlip = MoveRow(taRpX, taRpY, -1);
            t3LateFlip.Queue = true;
            t3LateFlip.NoCondition = true;
            t3LateFlip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w1Book.Add(t3LateFlip);                          // 15
            w1Book.Add(LastFrameReturnRow(ta, hatchery.Position)); // 16: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t3LateChain = MoveRow(taChainX, taChainY, -1);
            t3LateChain.Queue = true;
            t3LateChain.NoCondition = true;
            w1Book.Add(t3LateChain);                         // 17
            var t3LateGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + GatherGateTol);
            t3LateGather.RequireHarvestFrames = GatherHarvestFrames;
            w1Book.Add(t3LateGather);                        // 18
            // Flip 4 — the pool run (pool8 legs verbatim): the burst move to
            // B manifests at the flip, the deposit-circle return (2.75 +
            // PoolReturnDist) deposits the very next frame, the queued thru
            // 0.528 past the pool, the snap one frame before arrival.
            w1Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 19: set 4 -> flip 4
            var t3Burst = MoveRow(poolBx, poolBy, -1);
            t3Burst.Queue = true;
            t3Burst.NoCondition = true;
            t3Burst.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w1Book.Add(t3Burst);                             // 20: the burst
            w1Book.Add(DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + PoolReturnDist)); // 21: deposit-circle gate
            var t3Thru = MoveRow(poolThruX, poolThruY, -1);
            t3Thru.Queue = true;
            t3Thru.NoCondition = true;
            w1Book.Add(t3Thru);                              // 22: thru 0.528 past the pool
            var t3Snap = MoveRow(poolPx, poolPy, -1);
            t3Snap.PositionTolerance = 0.25f;
            w1Book.Add(t3Snap);                              // 23: snap one frame before arrival
            // --brspool388stay: the real build. The bank-200 Wait parks T3
            // at the site; the build row is NoCondition (the executor's
            // build-morph pass category — a gated build row holds forever)
            // + Queue (the bank Wait passes in the snap row's same-frame
            // cascade — an interrupting q=false build fizzles,
            // brs_pool388_bank200).
            w1Book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireMinerals = 200,
            });                                              // 24: bank gate — the 200th mineral
            w1Book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.BuildSpawningPool,
                NoCondition = true,
                Queue = true,
            });                                              // 25: the real pool build
            // NEVER DEFAULT (owner law 2026-12-13 16:57 "at no point ever
            // do workers go back to default engine behavior"): the build
            // was the book's LAST row — T3 dropped off the manager's
            // tracking the frame after and engine-default mined for the
            // rest of the game (run 20261213165505: last command f490,
            // observations end f491). The hold Wait (RequireFrame far
            // future — the 999999 S1-egg-trap idiom) keeps T3 booked at
            // the pool site, under book control, until the owner assigns
            // the post-pool seat.
            w1Book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireFrame = 9999999,
            });                                              // 26: hold — never default
            SeedBook(w1.UnitTag, w1Book, relativeFrame, "W1=3-T3");

            // ================= W2 = 2-T2 (loop + TB/TA switch) =================
            // Transcribed from the old file's --brst2walk=BB + --brst2burst=10
            // + --brsloop + --brsnodecel + --brspool388stay branches.
            RewriteTargets(assigned, w2.UnitTag, hatchTag, new[] { bb, tb, ta });
            var w2Book = new List<WorkerInstruction>
            {
                GatherRow(bb.UnitTag, 0),                    // 0: f0 mineral walk BB
                MoveRow(tb.Position.X, tb.Position.Y, T2BurstFrame), // 1: f10 egg-burst MOVE to TB center (the radial eject is the burst)
            };
            // Speed-mining opener: distance-gated SMART on TB's center at D
            // = corridor-point distance + margin — fires mid-flight before
            // the move's deceleration begins.
            w2Book.Add(DistanceGatherRow(tb.UnitTag, tb.Position.X, tb.Position.Y, corridorGateD)); // 2
            // The hf43 champion loop.
            var t2LoopStart = w2Book.Count;
            w2Book.Add(HarvestFramesWaitRow(tb.UnitTag, FaceHarvestFrames)); // 3: loop start
            var t2Flip = MoveRow(tbRpX, tbRpY, -1);
            t2Flip.Queue = true;
            t2Flip.NoCondition = true;
            t2Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w2Book.Add(t2Flip);                              // 4: queued flip move
            w2Book.Add(LastFrameReturnRow(tb, hatchery.Position)); // 5: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t2Chain = MoveRow(tbChainX, tbChainY, -1);
            t2Chain.Queue = true;
            t2Chain.NoCondition = true;
            w2Book.Add(t2Chain);                             // 6: queued chain move-thru
            var t2Gather = DistanceGatherRow(tb.UnitTag, tb.Position.X, tb.Position.Y, TbThruChainDepth + GatherGateTol);
            t2Gather.RequireHarvestFrames = GatherHarvestFrames; // partner mineral-walk trigger
            w2Book.Add(t2Gather);                            // 7
            // --brspool388stay: the TB loop rides until bank 200, then the
            // TB/TA switch (owner spec 2026-12-08 13:32: "T2 on the harvest
            // after 200 bank will replace the Pool builder on TA").
            // Bank-200 gate as a GATED JUMP (owner law 2026-12-14 "never
            // engine control"; measured run 20261215071026 T2 f231 — the
            // old bare bank-200 Wait parked the book f143-429 (~290
            // frames; the engine auto-mined T2 onto another mineral and
            // the owner's flagged frame sits in that silence). While
            // bank < 200 the gated jump is NOT due (the gate skip at
            // ~3107) and the unconditional loop-back keeps T2 in the TB
            // champion loop under full book control — every flip keeps
            // its move. The frame minerals reach 200 the bank gate
            // latches (IsGateWorkerSatisfied) and the jump fires ONCE,
            // leaping over the loop-back into the TA switch — the 12-08
            // switch timing unchanged.
            var t2SwitchRow = w2Book.Count + 2; // past the gate row and the loop-back jump
            w2Book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                JumpToInstructionIndex = t2SwitchRow,
                GateBankMinerals = 200,
            });                                              // 8: bank gate — at 200, jump to the TA switch
            w2Book.Add(JumpRow(t2LoopStart));                // 9: bank < 200 — ride the TB loop again
            w2Book.Add(HarvestFramesWaitRow(tb.UnitTag, FaceHarvestFrames)); // 10: the harvest after bank 200 -> its flip
            var t2StayFlip = MoveRow(tbRpX, tbRpY, -1);
            t2StayFlip.Queue = true;
            t2StayFlip.NoCondition = true;
            t2StayFlip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w2Book.Add(t2StayFlip);                          // 11: queued flip move
            w2Book.Add(LastFrameReturnRow(tb, hatchery.Position)); // 12: the TB deposit — last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var taStayUx = (double)(hatchery.Position.X - ta.Position.X);
            var taStayUy = (double)(hatchery.Position.Y - ta.Position.Y);
            var taStayLen = Math.Sqrt(taStayUx * taStayUx + taStayUy * taStayUy);
            var taParkX = (float)(ta.Position.X + 0.35 * taStayUx / taStayLen);
            var taParkY = (float)(ta.Position.Y + 0.35 * taStayUy / taStayLen);
            var t2TaPark = MoveRow(taParkX, taParkY, -1);
            t2TaPark.Queue = true;
            t2TaPark.NoCondition = true;
            w2Book.Add(t2TaPark);                            // 13: decel-defeating transit leg to TA, queued behind the return-cargo
            var t2TaArrive = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + 0.1); // arrival-gated SMART — closes only at TA's rim (NO hf trigger — the position-less partner trigger fires from transit)
            // Owner spec 2026-12-12 14:26: fire the SMART at f483 so T2 is
            // an 1183 (transparent) while crossing T1's return corridor —
            // T1 walks THROUGH it instead of bumping the solid transit
            // body. The row passes on EITHER term: the frame fires it at
            // 483 mid-transit, the position term still fires it early if
            // T2 reaches TA's rim first. One-shot — the switch tail runs
            // once (no jump back to the TB loop).
            t2TaArrive.RelativeFrame = 483;
            w2Book.Add(t2TaArrive);                          // 14
            // First-cycle anchor (brs_pool388_stay4): the TA-loop hfWait
            // reads TA's ACTIVE harvester (T1, 43 long past), so a raw wait
            // cascades the flip/return rows DURING the inbound walk; this
            // positional Wait holds the book until T2 is actually at TA's
            // stand. RequireHarvestFrames=0 with TargetId=0: the hf gate is
            // inert — its only job is making this a GATED wait.
            w2Book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                LiteralX = taParkX,
                LiteralY = taParkY,
                PositionTolerance = 0.6f,
                RequireHarvestFrames = 0,
            });                                              // 15: first-cycle anchor
            var t2TaLoopStart = w2Book.Count;
            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 16: TA loop start
            var t2TaFlip = MoveRow(taRpX, taRpY, -1);
            t2TaFlip.Queue = true;
            t2TaFlip.NoCondition = true;
            t2TaFlip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w2Book.Add(t2TaFlip);                            // 17
            w2Book.Add(LastFrameReturnRow(ta, hatchery.Position)); // 18: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t2TaChain = MoveRow(taChainX, taChainY, -1);
            t2TaChain.Queue = true;
            t2TaChain.NoCondition = true;
            w2Book.Add(t2TaChain);                           // 19
            var t2TaGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + GatherGateTol);
            t2TaGather.RequireHarvestFrames = GatherHarvestFrames;
            w2Book.Add(t2TaGather);                          // 20
            w2Book.Add(JumpRow(t2TaLoopStart));              // 21
            SeedBook(w2.UnitTag, w2Book, relativeFrame, "W2=2-T2");

            // ================= W3 = 1-T1 (the infinite champion loop) =================
            // Transcribed from the old file's --brswalk=TA + --brsmove=3 +
            // --brstasmart=18 + --brspool388t3late branch (the t1Loop body
            // verbatim, gate = TaThruChainDepth + GatherGateTol).
            RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { ta, ta });
            var w3Book = new List<WorkerInstruction>();
            if (T1MoveWhenPastEgg)
            {
                // --brst1pastegg VARIANT (owner spec 2026-12-12 17:20 "give
                // T1 a Move on f0"): the f0 mineral walk is replaced by a
                // straight MOVE to TA's exact x,y (the egg is delayed to
                // f3, there is no walk-burst to set up).
                w3Book.Add(MoveRow(ta.Position.X, ta.Position.Y, 0)); // 0: f0 MOVE to TA x,y
            }
            else
            {
                w3Book.Add(GatherRow(ta.UnitTag, 0));                    // 0: f0 mineral walk TA
                w3Book.Add(MoveRow(ta.Position.X, ta.Position.Y, T1TaMoveFrame)); // 1: f3 move to TA's exact x,y (champion)
            }
            w3Book.Add(GatherRow(ta.UnitTag, T1TaSmartFrame));       // 2: f18 SMART TA
            var t1LoopStart = w3Book.Count;
            w3Book.Add(HarvestFramesWaitRow(ta.UnitTag, FaceHarvestFrames)); // 3: loop start
            var t1Flip = MoveRow(taRpX, taRpY, -1);
            t1Flip.Queue = true;
            t1Flip.NoCondition = true;
            t1Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w3Book.Add(t1Flip);                              // 4: queued flip move
            w3Book.Add(LastFrameReturnRow(ta, hatchery.Position)); // 5: last-frame SMART return (owner law 2026-12-13; TA/TB -> EggReturn gate)
            var t1Chain = MoveRow(taChainX, taChainY, -1);
            t1Chain.Queue = true;
            t1Chain.NoCondition = true;
            w3Book.Add(t1Chain);                             // 6: queued chain move-thru (-30deg champion)
            var t1Gather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, TaThruChainDepth + GatherGateTol);
            t1Gather.RequireHarvestFrames = GatherHarvestFrames;
            w3Book.Add(t1Gather);                            // 7: gated gather
            w3Book.Add(JumpRow(t1LoopStart));                // 8
            SeedBook(w3.UnitTag, w3Book, relativeFrame, "W3=1-T1");

            // ================= W4 = 4-B2 =================
            // Transcribed from the old file's --brslabeltest block (owner
            // spec 2026-12-06 19:33 — all the egg-attempt rows rolled back,
            // only the f0 13-T4 morph + keep stay).
            RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { ya, bb });
            var w4Book = new List<WorkerInstruction>
            {
                GatherRow(ya.UnitTag, 0),                    // 0: f0 mineral walk YA
                MoveRow(westFootX, hatchery.Position.Y, 7),  // 1: f7 west hatchery footprint
                GatherRow(ya.UnitTag, 11),                   // 2: f11 mineral walk YA
                MoveRow(bb.Position.X + 0.2f, bb.Position.Y + 0.2f, 13), // 3: f13 BB + 0.2 NE
                GatherRow(bb.UnitTag, 35),                   // 4: f35 Smart Harvest BB
            };
            AppendSpeedLoopTail(w4Book, bb, hatchery.Position, TbThruChainDepth);
            SeedBook(w4.UnitTag, w4Book, relativeFrame, "W4=4-B2");

            // ================= W5 = 5-S1 =================
            // Transcribed from the old file's --brslabeltest block. SA must
            // be in W5's MiningTargets or the book stalls at the loop's
            // Return row (curInstrIdx=5) forever — 5-S1 natively lacks SA
            // (owner-fix comment 2026-11-23 in ResolveReturnTownHallUnitId;
            // the stay6 law fixed the same stall for 7-B1 with
            // RewriteTargets). The old file's {sa} for W5 came from the
            // W5-partner block's RewriteTargets (old line ~4828), not from
            // native assignment — run 20261212030932 telemetry: S1's flip
            // move fired f68 but the distance SMART return never did, S1
            // parked at the hatchery rim still carrying (spread for role S1
            // is 0, so a resolved gate would have fired ~f97 on-path).
            RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa });
            var w5Book = new List<WorkerInstruction>
            {
                MoveRow(w5.Position.X + 2f, w5.Position.Y, 0), // 0: f0 2u east
                MoveRow(14.34f + 0.1f, 11.25f + 0.2f, 7),    // 1: f7 S1's stand + 0.1E + 0.2N (the brs_squad_restore telemetry stand)
                GatherRow(sa.UnitTag, 15),                   // 2: f15 Smart Harvest SA
                HarvestFramesWaitRow(sa.UnitTag, FaceHarvestFrames), // 3: S1's own hf43 (its flip-3)
            };
            // Pin-and-burst canon (owner 2026-12-07 13:25/13:43): S1's flip
            // MOVE is the repel move — the natural 1184 slide-out gives a pin
            // ZERO bump, so a booked MOVE at the flip is required.
            var s1Flip = MoveRow(saRpX, saRpY, -1);
            s1Flip.Queue = true;
            s1Flip.NoCondition = true;
            s1Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w5Book.Add(s1Flip);                              // 4: queued flip move — the repel move off S3's pin
            w5Book.Add(LastFrameReturnRow(sa, hatchery.Position)); // 5: last-frame SMART return (owner law 2026-12-13)
            AppendSpeedLoopTail(w5Book, sa, hatchery.Position, TaThruChainDepth);
            SeedBook(w5.UnitTag, w5Book, relativeFrame, "W5=5-S1");

            // ================= W6 = 6-S2 (solo SB) =================
            // Transcribed from the old file's --brss2sb block
            // (--brss2thrudepth=1.2 @ 0deg — every gather leg rides the same
            // on-line thru point, the brs_rotate2 re-anchor law).
            RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb });
            var w6Book = new List<WorkerInstruction>
            {
                MoveRow(s2ThruX, s2ThruY, 0),                // 0: f0 move-thru 1.2u on the SB->hatchery line (straight — no walk)
            };
            // Row 1's RelativeFrame=999999 (the S1-egg trap law): the f0
            // move leaves CurrentAbilityId=-1 the frame it fires — a
            // RelativeFrame=-1 position-gated Gather behind it trips the
            // lost-tread self-heal. The huge frame skips the heal; the
            // position gate still fires the SMART mid-flight on rim contact.
            // Gate rides the thru depth (row-1 gate-depth law): max(0.528,
            // 1.2) + 0.4 = 1.6.
            var s2Gather = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, S2GatherGate);
            s2Gather.RelativeFrame = 999999;
            w6Book.Add(s2Gather);                            // 1: mid-flight SMART
            var s2LoopStart = w6Book.Count;
            w6Book.Add(HarvestFramesWaitRow(sb.UnitTag, FaceHarvestFrames)); // 2: loop start
            var s2Flip = MoveRow(s2RpX, s2RpY, -1);
            s2Flip.Queue = true;
            s2Flip.NoCondition = true;
            s2Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w6Book.Add(s2Flip);                              // 3: queued flip move
            w6Book.Add(LastFrameReturnRow(sb, hatchery.Position)); // 4: last-frame SMART return (owner law 2026-12-13)
            var s2Chain = MoveRow(s2ThruX, s2ThruY, -1);
            s2Chain.Queue = true;
            s2Chain.NoCondition = true;
            w6Book.Add(s2Chain);                             // 5: queued chain move-thru (the same on-line thru point)
            var s2LoopGather = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, S2GatherGate); // 6: distance gather
            if (S2SbPartnerTrigger)
            {
                // owner spec 2026-12-13 16:43: 15-S5 takes turns with 6-S2
                // on SB — S2's loop gather carries the hf43 partner trigger
                // so S2's SMART walks in on S5's flip instead of barging
                // onto busy SB (the T1/T3 TA alternation law: BOTH sides
                // carry the trigger). Only the Worker1083 build order
                // flips this; every other build keeps the solo champion
                // S2 (RequireHarvestFrames stays -1 here).
                s2LoopGather.RequireHarvestFrames = GatherHarvestFrames;
            }
            w6Book.Add(s2LoopGather);
            w6Book.Add(JumpRow(s2LoopStart));                // 7
            SeedBook(w6.UnitTag, w6Book, relativeFrame, "W6=6-S2");

            // ================= W7 = 7-B1 =================
            // Transcribed from the old file's --brslabeltest block (the
            // stay6 fix RewriteTargets {BA, BB} — native B-team targets
            // resolve no usable BA ReturnPoint).
            RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba, bb });
            var w7Book = new List<WorkerInstruction>
            {
                MoveRow(w7.Position.X, w7.Position.Y + 2f, 0), // 0: f0 2u north (+Y)
                MoveRow(11.362f + 0.2f, 14.056f + 0.1f, 7),  // 1: f7 B1's stand + 0.2E + 0.1N (the brs_b1ba_ta_b12 telemetry stand)
                GatherRow(ba.UnitTag, 15),                   // 2: f15 Smart Harvest BA
            };
            AppendSpeedLoopTail(w7Book, ba, hatchery.Position, TbThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
            SeedBook(w7.UnitTag, w7Book, relativeFrame, "W7=7-B1");

            // ================= W8 = 8-S3 (the SA pin) =================
            // Transcribed from the old file's --brslabeltest block. The pin
            // is a SOLID MOVE grind — NO SMART, NO mineral walk before the
            // flip (1183/1184 is collision-free and un-burstable: the HUG
            // LAW + PIN-1183 LAW). The hf43 hold passes a few frames before
            // S1's flip and holds the pin through the flip+8 manifest; the
            // delayed re-gather (rf=28 ~= flip+19 ~= kick+10) pounces onto
            // the free mineral AFTER the kick clears.
            RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { ta, sa });
            var w8Book = new List<WorkerInstruction>
            {
                GatherRow(ta.UnitTag, 0),                    // 0: f0 mineral walk TA (transit)
                MoveRow(hatchery.Position.X, southFootY, 7), // 1: f7 south hatchery footprint
                MoveRow(s3PinX, s3PinY, 16),                 // 2: f16 pin grind — solid body on the rim ON the SA->hatchery line
                HarvestFramesWaitRow(sa.UnitTag, FaceHarvestFrames), // 3: S1's hf43 — hold the pin solid through the flip+8 manifest
            };
            var s3ReGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, 0); // 4: pounce re-gather AFTER the kick window
            s3ReGather.RelativeFrame = 28;
            s3ReGather.RequireHarvestFrames = -1;            // hf trigger OFF — the wait already passed pre-flip on S1's count
            w8Book.Add(s3ReGather);
            AppendSpeedLoopTail(w8Book, sa, hatchery.Position, TaThruChainDepth);
            SeedBook(w8.UnitTag, w8Book, relativeFrame, "W8=8-S3");

            // ================= W9 = 9-Y3 (the YA pin) =================
            // Transcribed from the old file's --brslabeltest block (owner
            // 2026-12-07 06:08 + 15:49: the NW hug, then the pool8/10 pin —
            // a SMART would make it an 1183 waiter and the engine re-paths
            // it after ~15f, the wander law).
            RewriteTargets(assigned, w9.UnitTag, hatchTag, new[] { ya });
            var w9Book = new List<WorkerInstruction>
            {
                MoveRow(nwHugX, nwHugY, 0),                  // 0: f0 to the NW corner of the footprint — the opening hug for Y1/Y2's walk lines
                MoveRow(y3PinX, y3PinY, 23),                 // 1: f23 pin grind — solid body on the rim ON the YA->hatchery line
                HarvestFramesWaitRow(ya.UnitTag, FaceHarvestFrames), // 2: Y1's hf43 — hold the pin solid through the flip+8 manifest
            };
            var y3ReGather = DistanceGatherRow(ya.UnitTag, ya.Position.X, ya.Position.Y, 0); // 3: pounce re-gather AFTER the kick window
            y3ReGather.RelativeFrame = 28;
            y3ReGather.RequireHarvestFrames = -1;
            w9Book.Add(y3ReGather);
            AppendSpeedLoopTail(w9Book, ya, hatchery.Position, TaThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
            SeedBook(w9.UnitTag, w9Book, relativeFrame, "W9=9-Y3");

            // ================= W10 = 10-Y1 =================
            // Transcribed from the old file's --brslabeltest block (owner
            // 2026-12-07 07:32/08:11: f8 move to 0.2 SE of YA, the
            // decel-defeating arrival SMART, then the pin-and-burst canon
            // flip + distance return).
            var (yaRpX, yaRpY) = HatcheryReturnPoint(ya.Position, hatchery.Position);
            RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { sa, ya });
            var w10Book = new List<WorkerInstruction>
            {
                GatherRow(sa.UnitTag, 0),                    // 0: f0 mineral walk SA
                MoveRow(ya.Position.X + 0.2f, ya.Position.Y - 0.2f, 8), // 1: f8 move to 0.2 SE of YA
                DistanceGatherRow(ya.UnitTag, ya.Position.X, ya.Position.Y, TaThruChainDepth + GatherGateTol), // 2: SMART into YA on arrival
                HarvestFramesWaitRow(ya.UnitTag, FaceHarvestFrames), // 3: Y1's own hf43 (its flip-3)
            };
            var y1Flip = MoveRow(yaRpX, yaRpY, -1);
            y1Flip.Queue = true;
            y1Flip.NoCondition = true;
            y1Flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            w10Book.Add(y1Flip);                             // 4: queued flip move — the repel move off Y3's pin
            w10Book.Add(LastFrameReturnRow(ya, hatchery.Position)); // 5: last-frame SMART return (owner law 2026-12-13)
            AppendSpeedLoopTail(w10Book, ya, hatchery.Position, TaThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
            SeedBook(w10.UnitTag, w10Book, relativeFrame, "W10=10-Y1");

            // ================= W11 = 11-Y2 =================
            // Transcribed from the old file's --brslabeltest block (owner
            // 2026-12-07 07:32/08:16/08:26: f14 move to 0.3 SE of YB, the
            // arrival SMART, then the f20 SMART walk-thru to YB — the burst
            // off Y1 at YA).
            RewriteTargets(assigned, w11.UnitTag, hatchTag, new[] { sa, yb });
            var w11Book = new List<WorkerInstruction>
            {
                GatherRow(sa.UnitTag, 0),                    // 0: f0 mineral walk SA
                MoveRow(yb.Position.X + 0.3f, yb.Position.Y - 0.3f, 14), // 1: f14 move to 0.3 SE of YB
                DistanceGatherRow(yb.UnitTag, yb.Position.X, yb.Position.Y, TaThruChainDepth + GatherGateTol), // 2: SMART into YB on arrival
                GatherRow(yb.UnitTag, 20),                   // 3: f20 SMART walk through Y1 to YB
            };
            AppendSpeedLoopTail(w11Book, yb, hatchery.Position, TbThruChainDepth);
            SeedBook(w11.UnitTag, w11Book, relativeFrame, "W11=11-Y2");

            // ================= W12 = 12-B3 =================
            // Transcribed from the old file's --brslabeltest block (owner
            // 2026-12-07 10:07: the f0 SA transit + f18 west-footprint hold
            // kept; 13:09 pin-and-burst canon: the f26 timed walk pins
            // against BA when B1 flips — NO waiting on the mineral).
            RewriteTargets(assigned, w12.UnitTag, hatchTag, new[] { sa, ba });
            var w12Book = new List<WorkerInstruction>
            {
                GatherRow(sa.UnitTag, 0),                    // 0: f0 mineral walk SA (transit)
                MoveRow(westFootX, hatchery.Position.Y, 18), // 1: f18 west hatchery footprint — hold OFF BA
                GatherRow(ba.UnitTag, 26),                   // 2: f26 mineral walk to BA — arrives ~f61 as B1 flips
            };
            // First turn on BA: the f26 mineral walk never got a SMART (the
            // 12/16 supply law — a bare walk leaves default mining). The
            // free-only release wait stands B3 ON the busy footprint (solid,
            // no SMART) until B1's flip; the arrival-gated gather (1.5 — the
            // parked-waiter standoff, hf OFF — the wander law) lands when BA
            // frees.
            var b3FreeWait = HarvestFramesWaitRow(ba.UnitTag, -1);
            b3FreeWait.HarvestReleaseGate = true;
            b3FreeWait.HarvestReleaseFreeOnly = true;
            w12Book.Add(b3FreeWait);                         // 3
            var b3FirstGather = DistanceGatherRow(ba.UnitTag, ba.Position.X, ba.Position.Y, 1.5);
            b3FirstGather.RequireHarvestFrames = -1;
            w12Book.Add(b3FirstGather);                      // 4
            AppendSpeedLoopTail(w12Book, ba, hatchery.Position, TbThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
            SeedBook(w12.UnitTag, w12Book, relativeFrame, "W12=12-B3");

            _seeded = true;
            Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING] seeded 12 worker books at frame={frame} relative={relativeFrame} startIndex={startIndex} hatch={hatchTag} TA={ta.UnitTag} TB={tb.UnitTag} SA={sa.UnitTag} SB={sb.UnitTag} BA={ba.UnitTag} BB={bb.UnitTag} YA={ya.UnitTag} YB={yb.UnitTag} pool=({poolPx:F2},{poolPy:F2})");
        }

        // The brsloop-verified champion tail (owner 2026-12-08 12/16 law:
        // every booked worker gets the steady cycle after its opening, hf43
        // wait -> queued flip move -> distance return -> queued chain
        // move-thru -> gated gather -> Jump; two workers sharing one mineral
        // alternate via the gather's RequireHarvestFrames partner trigger):
        //   holdReturnForCargo (stay7 diagnosis): the hf43 wait reads the
        //     mineral's ACTIVE harvester — for a pair it passes on the
        //     partner's count while this worker is still walking in, and a
        //     bare Return row no-ops + consumes (the brs_pool388c shape).
        //   waitForFree (owner law "12-B3 stays at BA until B1 completes"):
        //     a freeOnly release wait stands the worker ON the busy
        //     footprint (solid, no SMART) until the partner's flip — the
        //     SMART then lands on a FREE mineral and can never be re-pathed
        //     away.
        //   gateTol 1.5 (stay7): the hf<32 park rule holds the 1183 waiter
        //     at the round-footprint standoff (~1.2-1.9u), outside the
        //     default 1.0-1.15 gate.
        //   hfPartnerTrigger false (owner "12-B3 is wandering away from
        //     BA"): with the hf gate set, the engine's hf-term fires the
        //     SMART from 1.5-3u out on the chain leg and the harvest-walk
        //     re-paths onto ANOTHER mineral.
        // Every booked worker has an AssignedWorkerDto entry (owner law
        // 2026-12-12 14:14 — NEVER an unassigned worker), so the Return
        // row's Point=Return enum resolution always finds the mineral's
        // dat return point in MiningTargets.
        protected static void AppendSpeedLoopTail(List<WorkerInstruction> book, OrderedMineral mineral, Vector2Dto hatch, double depth, double gateTol = -1, bool holdReturnForCargo = false, bool hfPartnerTrigger = true, bool waitForFree = false, bool calcFlipThru = false, bool skipFlipWait = false)
        {
            var (rpX, rpY) = HatcheryReturnPoint(mineral.Position, hatch);
            var ux = (double)(hatch.X - mineral.Position.X);
            var uy = (double)(hatch.Y - mineral.Position.Y);
            var len = Math.Sqrt(ux * ux + uy * uy);
            if (len <= 0) return;
            var loopStart = book.Count;
            // skipFlipWait (owner law 2026-12-14 18:51, measured run 20261214184547):
            // the STEADY rebook must not gate its first cycle on the mineral's
            // hf43 count — under engine auto-mining (two workers rotating on
            // the mineral, the wait-nudge re-Smart restarting the handshake
            // every 14f) the count ran 4200+ frames without once reaching 43
            // (T2 parked f1056-5309), so every worker sat engine-default —
            // "the file is full of flips that are not followed by moves".
            // The steady seeding passes true: the cargo-gated flip move
            // (owner law 16:40) paces the loop on the worker's own pickup
            // edge instead. The opening books (false, the default) keep the
            // hf43 wait — they own the mineral from f0 so the count is clean.
            if (!skipFlipWait)
            {
                book.Add(HarvestFramesWaitRow(mineral.UnitTag, FaceHarvestFrames));
            }
            var flip = MoveRow(rpX, rpY, -1);
            // calcFlipThru (owner spec 2026-12-12 19:44): the flip-leg thru
            // MUST be calculated from the worker's live position when the
            // worker is not on the mineral-center line — the pinned literal
            // below is only right for a worker that harvested on that line.
            // The row then resolves Point=FlipThru live (worker -> town hall
            // slab entry + 0.528). The literals must be CLEARED: the
            // executor's literal-wins check runs before enum resolution, so
            // a kept literal would shadow the FlipThru resolver forever.
            if (calcFlipThru)
            {
                flip.Point = WorkerInstructionPoint.FlipThru;
                flip.LiteralX = null;
                flip.LiteralY = null;
            }
            flip.Queue = true;
            flip.NoCondition = true;
            flip.RequireCargo = true; // owner law 2026-12-14 16:40 "S1 flips and is not given a move command": issue the flip move ON the pickup edge, never pre-queued on the hf43 wait (manifest still anchors pickup+8 - the documented engine pickup lock)
            book.Add(flip);
            var ret = LastFrameReturnRow(mineral, hatch); // owner law 2026-12-13: last-frame SMART return gated at the slab-entry face point (13:52; TA/TB -> EggReturn gate, owner 2026-12-13 09:31)
            if (holdReturnForCargo)
            {
                ret.RequireCargo = true;
            }
            book.Add(ret);
            var chain = MoveRow((float)(mineral.Position.X + depth * ux / len), (float)(mineral.Position.Y + depth * uy / len), -1);
            chain.Queue = true;
            chain.NoCondition = true;
            book.Add(chain);
            if (waitForFree)
            {
                var freeWait = HarvestFramesWaitRow(mineral.UnitTag, -1);
                freeWait.HarvestReleaseGate = true;
                freeWait.HarvestReleaseFreeOnly = true;
                book.Add(freeWait);
            }
            var gather = DistanceGatherRow(mineral.UnitTag, mineral.Position.X, mineral.Position.Y, gateTol >= 0 ? gateTol : depth + GatherGateTol);
            gather.RequireHarvestFrames = hfPartnerTrigger
                ? GatherHarvestFrames
                : -1;
            book.Add(gather);
            book.Add(JumpRow(loopStart));
        }

        // The MH site — the retired ResolveMh12Site's two-step resolution
        // verbatim (BlackrockSwTealBuild.cs): the latched frame-0 placement
        // first, the owner-placement table as fallback (the verified
        // zergling-gap spot from the owner's 2026-12-10 12:51 verdict —
        // "the second to last one did not allow Zerglings to walk
        // underneath").
        private static Vector2Dto ResolveMhSite(int startIndex)
        {
            var placement = Globals.CurrentMapData?.MacroHatcheryPlacements?.ElementAtOrDefault(startIndex);
            if (placement != null && (placement.X != 0f || placement.Y != 0f))
            {
                return placement;
            }
            var townhall = Globals.CurrentMapData?.StartingTownHall?.ElementAtOrDefault(startIndex);
            if (townhall != null)
            {
                var tableCenter = Services.MacroHatcheryPlacementService.MacroHatcheryOwnerPlacements.Get(
                    new Point2D { X = townhall.X, Y = townhall.Y });
                if (tableCenter != null)
                {
                    return new Vector2Dto(tableCenter.X, tableCenter.Y, townhall.Z);
                }
            }
            return null;
        }

        // The S3 MH run book (--brsopenings3mh, the (e) block above): the
        // five owner rows from the 2026-12-11 champion spec + the run-in
        // MOVE + the bank wait + the queued build. Returns false (retry
        // next eligible edge) while the live hatchery, SA, or the site is
        // unresolved — no invented data, the old phase-A law.
        private static bool TryBuildS3MhRunBook(int seedFrame, ResponseObservation observation, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var sa = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var hatch = observation.Observation.RawData.Units
                .FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
            var site = ResolveMhSite(startIndex);
            if (sa == null || hatch == null || hatch.Tag == 0 || site == null)
            {
                return false;
            }

            var aimX = hatch.Pos.X + MhS3AimEast;
            var aimY = hatch.Pos.Y + MhS3AimNorth;
            // The thru: site + MhThruDepth on the aim->site unit line (the
            // established past-driver recipe — the exit aim lies ~on the
            // deposit->site line, owner 11:13 telemetry).
            var tEx = (double)site.X - aimX;
            var tEy = (double)site.Y - aimY;
            var tLen = Math.Sqrt(tEx * tEx + tEy * tEy);
            if (tLen < 1e-6)
            {
                return false;
            }
            var thruX = (float)(site.X + MhThruDepth * tEx / tLen);
            var thruY = (float)(site.Y + MhThruDepth * tEy / tLen);

            book = new List<WorkerInstruction>();
            var s3Go = MoveRow(aimX, aimY, -1);
            s3Go.NoCondition = true;       // fire-and-forget (the fix5 law: the book passes it at the seed cascade)
            s3Go.RequireCargo = true;      // only the departure leg may fire
            book.Add(s3Go);                // [0] the carry move to hatch+8E/1.5N (owner 10:23/10:41)
            book.Add(new WorkerInstruction // [1] the SMART return cargo at seed+33 (owner f933)
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.Return,
                TargetId = sa.UnitTag,
                RequireFrame = seedFrame + MhReturnOffset,
                NoCondition = true,
                RequireCargo = true,
            });
            book.Add(new WorkerInstruction // [2] the deposit-edge release — the bare Wait passes on CargoReturned
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                PositionTolerance = 0f,
            });
            var s3Exit = MoveRow(aimX, aimY, -1);
            s3Exit.NoCondition = true;
            book.Add(s3Exit);              // [3] the exit move — back out the 8E/1.5N line; the ramp runs f+36..+54
            var s3Thru = MoveRow(thruX, thruY, -1);
            s3Thru.NoCondition = true;     // the ABSOLUTE RequireFrame holds it until seed+55 (owner f955 = ramp end)
            s3Thru.RequireFrame = seedFrame + MhThruOffset;
            book.Add(s3Thru);              // [4] the move-thru past the MH site
            book.Add(new WorkerInstruction // [5] the run-in MOVE — condition-gated (tol 0.35, the past4 corridor), RequireNoCargo: fires one frame before the site pass and interrupts the thru at cruise (the old phase-B snap as a book row)
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Move,
                Point = WorkerInstructionPoint.MacroHatcherySite,
                RelativeFrame = -1,
                PositionTolerance = MhSiteGateTol,
                RequireNoCargo = true,
            });
            book.Add(new WorkerInstruction // [6] the bank wait — 300 (the hatchery cost)
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireMinerals = MhBuildBank,
            });
            book.Add(new WorkerInstruction // [7] the build — queued behind the run-in move; the manager resolves the snap live
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.BuildHatchery,
                Point = WorkerInstructionPoint.MacroHatcherySite,
                NoCondition = true,
                Queue = true,
            });
            // [8] NEVER DEFAULT (owner law 2026-12-13 16:57 "at no point
            // ever do workers go back to default engine behavior"): the
            // build was the run book's LAST row — S3 dropped off the
            // manager's tracking the frame it queued the hatchery and
            // engine-default mined afterward (run 20261213165505: last
            // command f1054 = BUILD_HATCHERY, observations end f1054).
            // The hold Wait (RequireFrame far future — the 999999
            // S1-egg-trap idiom) keeps S3 booked at the MH site, under
            // book control, until the owner assigns the post-MH seat.
            book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireFrame = 9999999,
            });
            desc = $"SA={sa.UnitTag} aim=({aimX:F2},{aimY:F2}) retFrame={seedFrame + MhReturnOffset} thrFrame={seedFrame + MhThruOffset} thru=({thruX:F2},{thruY:F2}) site=({site.X:F2},{site.Y:F2})";
            return true;
        }

        protected void SeedBook(ulong unitTag, List<WorkerInstruction> book, int relativeFrame, string label)
        {
            var state = new RuntimeWorkerState { UnitTag = unitTag };
            // Preserve the live runtime snapshot across the reseed (run
            // 20261215093740 S2 f1049): a fresh state defaults IsCarrying=
            // false, so the first executor pass after the MH steady rebook
            // fired row 0's NoCondition gather SMART onto a worker that
            // flipped at f1045 — the engine queued [1184,1183] (the owner's
            // forbidden auto-mining signature, flagged f1053). The worker
            // did not change; only its book did. The design contract below
            // ("a carrying worker's return leg is never touched — it
            // completes naturally, the deposit lifts the cargo veto, and
            // the pounce fires") only holds if the cargo/ability/position
            // truth survives the book swap. Detour state is deliberately
            // NOT copied: the new book takes command immediately.
            if (Settings.RuntimeWorkers.TryGetValue(unitTag, out var prior))
            {
                state.IsCarrying = prior.IsCarrying;
                state.WasCarrying = prior.WasCarrying;
                state.CurrentAbilityId = prior.CurrentAbilityId;
                state.PreviousAbilityId = prior.PreviousAbilityId;
                state.Position = prior.Position;
            }
            state.LoadInstructions(Set, book, relativeFrame);
            Settings.RuntimeWorkers[unitTag] = state;
            Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING] book {label}: worker={unitTag} rows={book.Count}");
            for (var i = 0; i < book.Count; i++)
            {
                var r = book[i];
                Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING] row {label} [{i}] cmd={r.Command} rf={r.RelativeFrame} tgt={r.TargetId} pt={r.Point} lx={r.LiteralX} ly={r.LiteralY} tol={r.PositionTolerance} nc={r.NoCondition} q={r.Queue} reqFrame={r.RequireFrame} reqCargo={r.RequireCargo}");
            }
        }

        // Same contract as the flip68 builder: point the worker's target
        // list at exactly the minerals its book references, so Harvest-point
        // resolution always finds the row's TargetId (the pjitstay7 tp=null
        // lesson).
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

        // The 0.528-inside-the-hatchery return point (owner spec
        // 2026-12-01 13:02): the ray from the mineral enters the hatchery's
        // 2.75 half-extent slab; the point 0.528 past the box entry defeats
        // deceleration.
        protected static (float, float) HatcheryReturnPoint(Vector2Dto mineral, Vector2Dto hatch)
        {
            var dx = (double)hatch.X - mineral.X;
            var dy = (double)hatch.Y - mineral.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            const double half = 2.75;
            // Slab ENTRY test: the ray enters each axis' slab through the
            // NEAR boundary (lo side when traveling +, hi side when -);
            // the box entry is where the LAST slab entry happens.
            var sx = double.MinValue;
            var sy = double.MinValue;
            if (dx > 1e-9) sx = (hatch.X - half - mineral.X) / dx;
            else if (dx < -1e-9) sx = (hatch.X + half - mineral.X) / dx;
            if (dy > 1e-9) sy = (hatch.Y - half - mineral.Y) / dy;
            else if (dy < -1e-9) sy = (hatch.Y + half - mineral.Y) / dy;
            var s = Math.Max(sx, sy);
            var t = s + 0.528;
            return ((float)(mineral.X + t * dx), (float)(mineral.Y + t * dy));
        }

        // The LAW-32/egg GATE point (owner 2026-12-13 13:52 "yes"): the slab
        // ENTRY point — the physical hatchery-face crossing a MOVE can reach
        // at cruise. The flip move still targets HatcheryReturnPoint (entry
        // + 0.528 inside, the decel-defeating thru), but a GATE at the
        // +0.528 point is unreachable: a MOVE cannot enter the footprint, so
        // the worker wedges on the rim ~0.53u short and the row fires only
        // on move-completion (owner step-through runs 20261213092841 /
        // 20261213112505: T1 f102 at (16.807,13.750), T2 f119 at
        // (16.194,13.750) — y=13.75 is the face — identical pre/post egg
        // shift, so the distance gate never engaged).
        private static (float, float) HatcheryReturnGatePoint(Vector2Dto mineral, Vector2Dto hatch)
        {
            var dx = (double)hatch.X - mineral.X;
            var dy = (double)hatch.Y - mineral.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            const double half = 2.75;
            // Slab ENTRY test (same as HatcheryReturnPoint): the LAST slab
            // entry is where the ray crosses the footprint boundary.
            var sx = double.MinValue;
            var sy = double.MinValue;
            if (dx > 1e-9) sx = (hatch.X - half - mineral.X) / dx;
            else if (dx < -1e-9) sx = (hatch.X + half - mineral.X) / dx;
            if (dy > 1e-9) sy = (hatch.Y - half - mineral.Y) / dy;
            else if (dy < -1e-9) sy = (hatch.Y + half - mineral.Y) / dy;
            var s = Math.Max(sx, sy);
            return ((float)(mineral.X + s * dx), (float)(mineral.Y + s * dy));
        }

        private static float DistanceSquared(Vector2Dto a, Vector2Dto b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        // Diagnostics: the once-only log hid the reason a run never seeded —
        // log on reason CHANGE and re-log a persistent reason every 200
        // frames (the brs_s2sb2 post-mortem law).
        private void LogPending(string why)
        {
            var frame = Globals.CurrentObservation?.Frame ?? 0;
            if (!_seedPendingLogged
                || !string.Equals(_seedPendingLastWhy, why, StringComparison.Ordinal)
                || frame - _seedPendingLastFrame >= 200)
            {
                _seedPendingLogged = true;
                _seedPendingLastWhy = why;
                _seedPendingLastFrame = frame;
                Console.WriteLine($"[BLACKROCK-SW-TEAL OPENING] seed pending: {why}");
            }
        }

        // Distance-triggered return-cargo row (owner spec 2026-12-01 13:02
        // "determined by distance and not by exact frame"): Point=Return
        // resolves the mineral's dat ReturnPoint; PositionTolerance=D makes
        // the executor's position gate fire the row the frame the worker
        // comes within D of the point.
        private static WorkerInstruction DistanceReturnRow(ulong mineralTag, double dist)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.Return,
                TargetId = mineralTag,
                RelativeFrame = -1,
                PositionTolerance = (float)dist,
            };
        }

        // Distance-triggered return-cargo row gated on a LITERAL point (the
        // pool run's deposit-circle gate): the literal wins gate resolution
        // (executor law), and the Return action still targets the resolved
        // townhall.
        private static WorkerInstruction DistanceReturnRowAt(ulong mineralTag, float gateX, float gateY, double dist)
        {
            var row = DistanceReturnRow(mineralTag, dist);
            row.LiteralX = gateX;
            row.LiteralY = gateY;
            return row;
        }

        // LAW-32 last-frame SMART return row (owner 2026-12-13 08:27/08:58:
        // the 2-frame gate; 13:52: the gate sits at the SLAB-ENTRY face
        // point via HatcheryReturnGatePoint — NOT the +0.528-inside door,
        // which a MOVE cannot reach and where the row wedged on the rim).
        // TA/TB rows carry Point=EggReturn instead of the literal (owner
        // 2026-12-13 09:31): frames 0..277 the gate resolves 0.2u east (TA) /
        // west (TB) of the face point so the return routes around the
        // morphing egg; from f278 the plain face point (the SMR return).
        // The literals must be CLEARED on EggReturn rows — the executor's
        // literal-wins check runs before enum resolution (LAW 31) and a kept
        // literal would shadow the resolver forever.
        protected static WorkerInstruction LastFrameReturnRow(OrderedMineral mineral, Vector2Dto hatch)
        {
            var (gateX, gateY) = HatcheryReturnGatePoint(mineral.Position, hatch);
            var row = DistanceReturnRowAt(mineral.UnitTag, gateX, gateY, LastFrameReturnDist);
            if (mineral.FinalLabel == "TA" || mineral.FinalLabel == "TB")
            {
                row.Point = WorkerInstructionPoint.EggReturn;
                row.LiteralX = null;
                row.LiteralY = null;
            }
            return row;
        }

        // Distance-gated SMART gather (owner law 2026-12-01 14:23 "every leg
        // that has a move by the worker must be a move that defeats
        // deceleration"): the literal gate point wins point resolution, so
        // the position gate fires the row mid-flight on a through-move and
        // the SMART (Queue=false) interrupts before any deceleration.
        protected static WorkerInstruction DistanceGatherRow(ulong mineralTag, float gateX, float gateY, double tol)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Gather,
                Point = WorkerInstructionPoint.None,
                LiteralX = gateX,
                LiteralY = gateY,
                TargetId = mineralTag,
                RelativeFrame = -1,
                PositionTolerance = (float)tol,
                Queue = false,
                AbilityIdOverride = (int)Abilities.SMART,
            };
        }

        // Harvest-frame gated Wait: passes once the TargetId mineral's
        // ACTIVE harvester has accumulated `frames` harvest frames
        // (DefaultCycleFrames = 46 = the flip, so 43 = flip-3).
        protected static WorkerInstruction HarvestFramesWaitRow(ulong mineralTag, int frames)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = mineralTag,
                RequireHarvestFrames = frames,
            };
        }

        // Unconditional loop-back jump: the executor treats a Jump row with
        // RelativeFrame<0 and TargetAbilityId<0 as unconditional — it resets
        // CurInstrIdx to the target and starts the steady cycle over so
        // every flip gets the flip move.
        protected static WorkerInstruction JumpRow(int targetIndex)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                JumpToInstructionIndex = targetIndex,
            };
        }

        // Mineral-walk gather row: NoCondition — it must fire on its frame
        // regardless of the gather-send gate (a condition-gated gather onto
        // a mineral never fires as a walk).
        protected static WorkerInstruction GatherRow(ulong mineralTag, int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Gather,
                Point = WorkerInstructionPoint.Harvest,
                TargetId = mineralTag,
                RelativeFrame = relativeFrame,
                NoCondition = true,
                AbilityIdOverride = (int)Abilities.SMART,
            };
        }

        protected static WorkerInstruction MoveRow(float x, float y, int relativeFrame)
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
    }
}
