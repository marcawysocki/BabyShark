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
    /// "BlackRockAIE-SW-Teal" (owner spec 2026-11-30, "2027 Season 1 ladder map
    /// rotation.MD"): the FIRST Blackrock test build. Its job is measurement —
    /// the first series of tasks is determining which worker becomes T1/T2/T3
    /// by who can do each role fastest from frame zero, so this test puts the
    /// Teal candidates (W1/W2/W3) on their spec'd opening moves, parks everyone
    /// else, and suicides at frame 24 so the run restarts in seconds.
    ///
    /// Per the owner (same doc): each TEST is a UNIQUE build order — this class
    /// is fully self-contained. It derives straight from BabySharkBuild (NOT
    /// the Magannatha flip68 family, whose frame rows are tuned to Magannatha
    /// SE distances) and no other code references these workers.
    ///
    /// Books (SW spawn, seed 2; the mineral line runs south/west of the
    /// hatchery). CANON SEATS (owner spec 2026-11-30 18:58; order corrected
    /// 2026-12-02 13:22: "The workers are in the wrong Order W4 should be
    /// S1 and W5 should be S3"; completed 2026-12-02 15:07; RE-ROLED
    /// 2026-12-03 18:23: "W3 will now be T1, and W2 will be T2 and W1 is
    /// going to be T3"): W1 = T3, W2 = T2, W3 = T1, W4 = S1, W5 = S3,
    /// W6 = S2, W7 = B2, W8 = B1, W9 = Y3, W10 = Y1, W11 = Y2, W12 = B3.
    /// - W2 (T2): f0 mineral walk (NoCondition SMART) to BA (owner spec
    ///   2026-11-30 19:07: "Frame 0 Mineral Walk 1-T2 to BA" — the walk
    ///   rode W1 until the 2026-12-03 re-role), then MOVE to the TB-SA
    ///   midpoint on the swept frame (--brst2=N, default 11) — "get the
    ///   correct T2 to TB asap"; suicide f80. --brst2walk=BB swaps the walk
    ///   target and --brst2burst=N replaces the corridor move with a frame-N
    ///   egg-burst MOVE to TB center (owner spec 2026-12-04 17:00).
    /// - W3 (T1): f0 mineral walk to the swept mineral
    ///   (--brswalk=SA|SB|BB|BA|YB|YA, default BB), then MOVE to TA's exact
    ///   x,y on the swept frame (--brsmove=N, default 6 — owner spec
    ///   2026-11-30 15:56 frame sweep hunting the full burst kick); telemetry
    ///   read at f15; suicide f80.
    /// - W1 (T3): f0 MOVE to 2u EAST of H1 (hatchery center) — an
    ///   unreachable interior point, so T3 grinds onto the rim: "T3 hugging
    ///   the hatchery" (owner spec 2026-11-30 15:33); suicide f80.
    /// - W4 (S1) + W5-W12 ("suicide squad"): f0 MOVE to ~2u north of W12's
    ///   live start; suicide f80. --brs13pool (owner spec 2026-12-02 13:22)
    ///   pulls W4 (S1) and W5 (S3) out of the squad onto SA as a second
    ///   mining pair — W4 mines SA first with T1's whole champion book
    ///   (f0 mineral walk --brsw4walk=BA|YB|YA, default YA; f7 move to
    ///   SA's x,y; f18 SMART; the hf43 loop), W5 hugs the hatchery (f0
    ///   MOVE straight to the center), f17 park-grinds onto SA, waits for
    ///   a turn, then runs W3's partner loop on SA. --brs13morph swaps
    ///   W4's opener to a move-thru and keeps W5 on the squad;
    ///   --brsw4farwalk=LABEL (owner spec 2026-12-02 16:01) makes W4's f0
    ///   walk target a FAR mineral (label -> InitialMapData expansion
    ///   position -> live observation tag, never hardcoded) with the SA
    ///   move-thru at --brsw4samove (default f6). --brs13t4 (owner spec
    ///   2026-12-03 04:53) layers on --brs13morph: the morph egg is labeled
    ///   13-T4; W4 keeps the move-thru opener but cycle 1's flip leg
    ///   becomes a move-THRU onto the egg (bump measurement) plus a
    ///   one-shot RALLY_MORPHING_UNIT to TA at W4's first flip; W5 takes
    ///   over the far walk and bursts to BB at --brsw5burst (default f15);
    ///   W7 mineral-walks to SA, parks at --brsw7park (default f17), and
    ///   runs the W5-partner loop on SA. Squad: W6, W8-W12.
    ///   --brsb1bb (owner spec 2026-12-04 21:34) also pulls W8 (B1) out —
    ///   f0 mineral walk --brsb1walk=SA|TA (default SA), burst MOVE to BA at
    ///   --brsb1burst (default f15), then the champion loop on BA (canon:
    ///   role 1 mines the A mineral); with the
    ///   flag on, B2 (W7) opens with the W5-role hatchery hug as B1's bump
    ///   body instead of the SA mineral walk (owner spec 2026-12-05 08:51).
    ///   --brs13t4cancel (owner spec 2026-12-03 14:58 "Test a Cancel on the
    ///   Morph, Killing the central Larva and returning the 50 bank, then
    ///   Morph a second Drone to see which Larva it selects all on frame
    ///   0") layers on --brs13t4: the f0 morph is followed the same frame
    ///   by CANCEL_BUILDINPROGRESS on the egg (the refund is the bank
    ///   trace) and a second TRAIN_DRONE issued to the HATCHERY so the
    ///   GAME auto-selects the larva — the surviving egg becomes 13-T4.
    ///
    /// --brsflip (owner spec 2026-11-30 18:20 "learn the fastest flip for
    /// TA and TB"): appends flip legs — W2: f32 MOVE to the 0.528-inside-
    /// hatchery return point on the TA line, f60 MOVE-thru probe 0.528
    /// inside TA ("may or may not be possible, may mine the backside");
    /// W1 (T2): f34 MOVE to the TB rim stand, f46 MOVE to the 0.528-inside-
    /// hatchery return point on the TB line (tuned for --brst2=11).
    ///
    /// Suicide: at absolute frame 80 every worker attacks our own hatchery
    /// (the only building — book mode runs no macro), ending the game.
    ///
    /// Telemetry: the mining manager's [TELEMETRY76] lines already dump every
    /// worker's position/facing/orders each frame 0-130; this build adds a
    /// one-shot [BLACKROCK-SW-TEAL f15] summary for W1/W2/W3 (the spec's
    /// "take telemetry on frame 15").
    ///
    /// Run: dotnet BabySharkBot.dll --seed=2 --blackrockswteal
    /// (seed 2 rolls the SW start on Blackrock; verified 2026-11-30.)
    /// </summary>
    public class BlackrockSwTealBuild : BabySharkBuild
    {
        private const string Set = "blackrockswteal";

        // Owner spec: "Change to suicide to bank 200" (2026-12-01 07:52 —
        // hold to f200 so the smart-mining loops bank cargo through the
        // telemetry window) — absolute game frame. --brssuicide=N overrides
        // (2026-12-01 08:11: cycle-2 unstick verification needs a longer
        // window than the f200 contract).
        // Replaced by Settings.BlackrockSwTealSuicideFrame (default 200).
        // Owner spec: "take telemetry on frame 15".
        private const int TelemetryFrame = 15;

        // Flip-learning leg frames (owner spec 2026-11-30 18:20, --brsflip).
        // The W4 rows are tuned for the default --brst2=11 (midpoint
        // arrival ~f33); a later corridor frame delays them accordingly.
        private const int T1ReturnMoveFrame = 32;
        private const int T1MoveThruFrame = 60;
        private const int T2TbMoveFrame = 34;
        private const int T2ReturnMoveFrame = 46;

        private bool _seeded;
        private bool _seedPendingLogged;
        private bool _telemetryLogged;
        private bool _morphIssued;
        private bool _morphPendingLogged;
        private ulong _w1Tag;
        private ulong _w2Tag;
        private ulong _w3Tag;
        private ulong _w4Tag;
        private ulong _w5Tag;
        private bool _farProbeLogged;
        // --brs13t4 state: the morph egg (13-T4 — the egg keeps the
        // larva's tag), SA's center, TA's tag (the rally target), and the
        // one-shot rally latch.
        private ulong _t4Tag;
        private float _t4X;
        private float _t4Y;
        private bool _t4RallyIssued;
        private bool _t4RallyProbeIssued;
        private float _taSmrX;
        private float _taSmrY;
        private float _saX;
        private float _saY;
        private ulong _taTag;
        // Morph trace state (owner spec 2026-12-03 14:58 cancel probe):
        // the game loop the morph was issued on — the bank/larvae trace
        // window rides it. With --brs13t4cancel the SURVIVING egg (the
        // game's pick) is recorded from the observation, not the command.
        private int _t4CancelTraceStart = -1;
        // --brs13t4cancelat/--brs13t4cycle state (owner spec 2026-12-04
        // 07:21): the cancel latch, the cycle stage (0 idle, 1 central egg
        // cancelled, 2 East morph issued, 3 East egg cancelled, 4 West
        // morph issued, 5 West egg recorded = done), and the egg tag
        // cancelled at the current stage (a different observed egg tag
        // proves the game re-picked).
        private bool _t4CancelAtIssued;
        private int _t4CycleStage;
        private ulong _t4CycleCancelledTag;
        // --brspool388stay state (owner spec 2026-12-08 13:32): the observed
        // spawning-pool latch, the 13-T4 drone morph latch, the OBSERVED
        // 13-T4 egg's tag (the game's own larva pick — TRAIN_DRONE ignores
        // the addressed larva, same law as the f0 morph), the TB rally
        // latch, and the overlord morph latch.
        private bool _stayPoolObserved;
        private bool _stayT4MorphIssued;
        private ulong _stayT4EggTag;
        private bool _stayT4RallyIssued;
        private bool _stayOverlordIssued;
        // --brspool388stay second-drone state (owner spec 2026-12-09 07:37
        // "then another drone at the next 50" — it is a T4-series drone
        // that mines TB after the morph completes): the overlord egg latch (any
        // egg that is not 13-T4's — separates the two drone eggs), the
        // second drone morph latch, its OBSERVED egg tag, and its TB rally
        // latch.
        private ulong _stayOverlordEggTag;
        private bool _stayDrone2WindowOpen;
        private ulong _stayDrone2EggTag;
        private bool _stayDrone2RallyIssued;
        // --brsstaydronefirst (owner spec 2026-12-09 13:20): the pool's
        // first morph is a manual drone at bank 50 (the keep-egg world's
        // replacement for the skipped 13-T4 beat). Desired drones is NOT
        // set at this beat — the manual morph plus the manager firing
        // toward 14 in the same bank-50 window would double-fire; the
        // manual egg counting as in-progress satisfies the later 14.
        private bool _stayDroneFirstMorphIssued;
        // --brst4gas (owner spec 2026-12-09 13:49): the drone-first egg's
        // latched position (hatch detection: the egg tag leaves the raw
        // units, the hatchling is the self drone nearest that point —
        // measured brs_pool388_dronefirst2: egg 4352638977@(17.857,13.986)
        // -> drone 4363124737 at f787), the hatchling's tag, and the seed
        // latch.
        private float _stayDrone2EggX = -1f;
        private float _stayDrone2EggY = -1f;
        private ulong _stayGasDroneTag;
        private bool _stayGasSeeded;
        private bool _stayGasExtractorLogged;
        // --brst4gas phase 2 (owner spec 2026-12-10 03:05): 16-T4G's SB flip
        // latch — the worker labeled "16-T4G" (the second T4G temp onboard,
        // NOT the gas drone) is booked on its SB carrying edge: the M42
        // phase-through reroute ("around all its fellow workers so they can
        // pass thru") and then the macro hatchery build at 275 bank.
        private bool _stayMhSeeded;
        private bool _stayMhLogged;
        // --brsmh12 (owner spec 2026-12-10 13:07 "Pool13-MH12"): the macro
        // hatchery builder seed latch (the first of T1/T2 — the labeltest
        // role labels, verified brs_pool13_mh12_1: "T1" -> W3, "T2" -> W2 —
        // found mining TA past the --brsmh12bank gate gets the pool-builder
        // run shape at the macro hatchery site), the chosen builder's tag,
        // and the observed-structure latch.
        private bool _stayMh12Seeded;
        private ulong _stayMh12BuilderTag;
        private bool _stayMh12Logged;
        // Per-frame speed telemetry for the builder's run legs (the owner's
        // "is there deceleration" question): last frame's position, -1 =
        // none yet.
        private int _stayMh12LastPosFrame = -1;
        private float _stayMh12LastPosX;
        private float _stayMh12LastPosY;
        // --brsmh12past phase-B latch: the one-frame-before-the-pass driver
        // fired (the MOVE+BUILD overwrite is seeded exactly once).
        private bool _stayMh12PastSnapped;
        // The phase-B driver's OWN previous-position fields (separate from
        // the SPD telemetry fields — that block updates last-pos first,
        // which zeroed the driver's frameDelta, measured
        // brs_pool13_mh12_past_bank220/100).
        private int _stayMh12PrevPosFrame = -1;
        private float _stayMh12PrevPosX;
        private float _stayMh12PrevPosY;
        // --brss2ta latches: the S2->TA transfer book seed, and the post-MH
        // production ladder (drone@50 -> overlord@100 -> drones until pool ->
        // zerglings).
        private bool _stayS2TaSeeded;
        private bool _stayMhDroneIssued;
        private ulong _stayMhDroneEggTag;
        private bool _stayMhOverlordIssued;
        private ulong _stayMhOverlordEggTag;
        private bool _stayZerglingRearm = true;
        private bool _stayMhPoolDroneIssued;
        private ulong _stayMhPoolDroneEggTag;
        private float _stayMhPoolDroneEggX = -1f;
        private float _stayMhPoolDroneEggY = -1f;
        private ulong _stayMh144Tag;
        private bool _stayMh144Seeded;
        // NEW RULE (owner 2026-12-12 00:27 — "THIS NEEDS TO BE THE LAST
        // TIME"): NO FAKE LABELS EVER. Do NOT label a larva or an egg —
        // the tag DIES at morph/hatch and the label rots on a dead unit,
        // or stacks into re-label bandages (the 15-B4 -> 13-T4 corruption).
        // The ONLY labeling path is the unlabeled-worker scan at the top of
        // the stay block: when the build sees a WORKER from observation
        // WITHOUT a label, it gives the next role. The 15-B4 bandage fields
        // (_stayT4EggX/_stayT4EggY/_stayT4HatchlingRelabeled) are deleted
        // with the bandage itself.
        private int _stayNextUnlabeledDroneN = 13;
        // Pool-drone morph-egg observation trace (owner 16:43 "We may need
        // to see what observation shows at the morphing egg ... no control
        // over which larva morphs"): the frame TRAIN_DRONE issues + every
        // egg (tag/pos/buildProgress) for the 6 frames after.
        private int _stayMhPoolDroneMorphFrame = -1;
        // --brsmh12b1 (owner spec 2026-12-11 05:58): the scheduled build-level
        // Y3->M42 mineral walk (issued at seed+15 so B1 passes through the
        // transparent Y3 on its north tangent; -1 = none scheduled). The
        // worker/target tags are resolved at seed time.
        private readonly List<int> _stayMh12B1Y3SmartFrames = new();
        private ulong _stayMh12B1Y3SmartTag;
        private ulong _stayMh12B1Y3SmartTarget;

        public BlackrockSwTealBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        public override void OnStart(int frame)
        {
            base.OnStart(frame);
            _seeded = false;
            _seedPendingLogged = false;
            _telemetryLogged = false;
            _morphIssued = false;
            _morphPendingLogged = false;
            _w1Tag = 0;
            _w2Tag = 0;
            _w3Tag = 0;
            _w4Tag = 0;
            _w5Tag = 0;
            _t4Tag = 0;
            _t4X = 0;
            _t4Y = 0;
            _t4RallyIssued = false;
            _t4RallyProbeIssued = false;
            _taSmrX = 0;
            _taSmrY = 0;
            _saX = 0;
            _saY = 0;
            _taTag = 0;
            _t4CancelTraceStart = -1;
            _t4CancelAtIssued = false;
            _t4CycleStage = 0;
            _t4CycleCancelledTag = 0;
            _stayPoolObserved = false;
            _stayT4MorphIssued = false;
            _stayT4EggTag = 0;
            _stayT4RallyIssued = false;
            _stayOverlordIssued = false;
            _stayDroneFirstMorphIssued = false;
            _stayDrone2EggX = -1f;
            _stayDrone2EggY = -1f;
            _stayGasDroneTag = 0;
            _stayGasSeeded = false;
            _stayGasExtractorLogged = false;
            _stayMhSeeded = false;
            _stayMhLogged = false;
            _stayS2TaSeeded = false;
            _stayMhDroneIssued = false;
            _stayMhDroneEggTag = 0;
            _stayMhOverlordIssued = false;
            _stayMhOverlordEggTag = 0;
            _stayZerglingRearm = true;
            _stayMhPoolDroneIssued = false;
            _stayMhPoolDroneEggTag = 0;
            _stayMhPoolDroneEggX = -1f;
            _stayMhPoolDroneEggY = -1f;
            _stayMh144Tag = 0;
            _stayMh144Seeded = false;
            _stayNextUnlabeledDroneN = 13;
            _stayMhPoolDroneMorphFrame = -1;
            _stayMh12B1Y3SmartFrames.Clear();
            _stayMh12B1Y3SmartTag = 0;
            _stayMh12B1Y3SmartTarget = 0;
            Console.WriteLine("[BLACKROCK-SW-TEAL] build started — waiting for map data + observation to seed the 12 worker books");
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            // Once the books are seeded this build never issues another command:
            // the mining manager's book executor is the only command source.
            if (observation?.Observation?.RawData?.Units == null)
            {
                return Array.Empty<SC2APIProtocol.Action>();
            }

            // --brs13morph (owner spec 2026-12-02 15:07 "Morph the Most West
            // Larva into a drone to see if that causes a Bump to S1";
            // 2026-12-03 09:27 "You need to issue the Morph command by Unit
            // ID, not be some selector"; 2026-12-03 11:08 "The larva is not
            // correct, Morph the correct Larva. The one under S1"): the
            // target is the LIVE larva nearest to S1's (W4's) f0 cell. The
            // cell comes from THIS game's own map data and the larva's tag
            // from the raw observation — no x-sort, no hardcoded tag, so
            // whatever this game rolled the morphed larva is the one under
            // S1 by construction; TRAIN_DRONE is issued to that unit's tag.
            var morphActions = new List<SC2APIProtocol.Action>();
            if (Settings.BlackrockSwTeal13PoolMorph && !_morphIssued)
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
                    _t4CancelTraceStart = (int)observation.Observation.GameLoop;
                    // --brs13t4 (owner spec 2026-12-03 04:53 "Give the Morph
                    // a Label 13-T4"; 15:52 "Keep the Central Morph"):
                    // TRAIN_DRONE is a no-target ability — the game morphs
                    // its OWN pick (oldest larva; brs_13t4_control law), so
                    // the addressed larva is a formality. 13-T4 is the
                    // OBSERVED egg — recorded by the trace block below
                    // (it keeps its larva's tag); W4's cycle-1 bump leg and
                    // the rally target the real egg, never the addressed
                    // larva's position.
                    Console.WriteLine($"[BLACKROCK-SW-TEAL MORPH] frame={(int)observation.Observation.GameLoop} S1(W4) cell=({s1x:F3},{s1y:F3}) larvae=[{string.Join(", ", morphLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3}) d={Math.Sqrt((u.Pos.X - s1x) * (u.Pos.X - s1x) + (u.Pos.Y - s1y) * (u.Pos.Y - s1y)):F3}"))}] -> TRAIN_DRONE tag={underS1.Tag} (under S1; the GAME picks the actual larva){(Settings.BlackrockSwTeal13T4 ? " — labeled 13-T4" : "")}");
                    morphActions.Add(new SC2APIProtocol.Action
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
                    // --brs13t4cancel (owner spec 2026-12-03 14:58 "all on
                    // frame 0"): the SAME frame — CANCEL the egg just
                    // ordered (kills it, refunds the 50), then a second
                    // TRAIN_DRONE issued to the HATCHERY so the game
                    // auto-selects the larva (the selection is the
                    // measurement; the surviving egg is observed, never
                    // assumed).
                    if (Settings.BlackrockSwTeal13T4Cancel)
                    {
                        // Measured law (brs_13t4_control, 2026-12-03):
                        // TRAIN_DRONE is a no-target ability — the game
                        // IGNORES the unit tag it is addressed to and
                        // morphs its OWN pick (the central larva, seed 2:
                        // 4352376833, never the under-S1 larva). So the
                        // same-frame cancel cannot know the egg's tag —
                        // broadcast CANCEL_LAST to EVERY larva
                        // tag: the one that became the egg is cancelled
                        // (50 refunded, the larva restored), the live
                        // larvae no-op.
                        var cancelTags = morphLarvae.Select(u => u.Tag).ToList();
                        Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} -> CANCEL_LAST all larvae [{string.Join(", ", cancelTags)}] (kill whichever egg the game made, refund 50)");
                        var cancelCmd = new ActionRawUnitCommand
                        {
                            AbilityId = (int)Abilities.CANCEL_LAST,
                        };
                        cancelCmd.UnitTags.AddRange(cancelTags);
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = cancelCmd,
                            },
                        });
                        var morphHatch = observation.Observation.RawData.Units
                            .FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                        if (morphHatch != null)
                        {
                            Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} -> TRAIN_DRONE hatchery tag={morphHatch.Tag} (the GAME selects the larva)");
                            morphActions.Add(new SC2APIProtocol.Action
                            {
                                ActionRaw = new ActionRaw
                                {
                                    UnitCommand = new ActionRawUnitCommand
                                    {
                                        AbilityId = (int)Abilities.TRAIN_DRONE,
                                        UnitTags = { morphHatch.Tag },
                                    },
                                },
                            });
                        }
                        else
                        {
                            Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} hatchery not observed — second morph NOT issued");
                        }
                    }
                }
                else if (morphLarvae.Count > 0 && !_morphPendingLogged)
                {
                    // S1's cell not resolved from map data yet — say so once
                    // and keep waiting (do NOT latch, do NOT pick a
                    // substitute).
                    _morphPendingLogged = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL MORPH] frame={(int)observation.Observation.GameLoop} S1 (W4) not resolved from map data (startIndex={morphStartIndex}) — morph waiting; live larvae=[{string.Join(", ", morphLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}]");
                }
            }

            // --brs13t4cancel trace: for the frames after the f0
            // morph/cancel/re-morph, log the bank (50 -> 0 -> 50 -> 0 is
            // the refund signature), the live larvae, and the eggs. The
            // surviving egg IS the game's larva pick — record it as 13-T4
            // (it keeps its larva's tag) so the label, W4's bump leg, and
            // the rally all target the real egg.
            if (Settings.BlackrockSwTeal13PoolMorph && _t4CancelTraceStart >= 0
                && (int)observation.Observation.GameLoop <= _t4CancelTraceStart + 6)
            {
                var traceLoop = (int)observation.Observation.GameLoop;
                var traceMinerals = observation.Observation.PlayerCommon?.Minerals ?? 0;
                var traceLarvae = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                var traceEggs = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG)
                    .ToList();
                Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={traceLoop} bank={traceMinerals} larvae=[{string.Join(", ", traceLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] eggs=[{string.Join(", ", traceEggs.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}]");
                if (Settings.BlackrockSwTeal13T4 && traceEggs.Count > 0 && traceEggs[0].Tag != _t4Tag)
                {
                    _t4Tag = traceEggs[0].Tag;
                    _t4X = traceEggs[0].Pos.X;
                    _t4Y = traceEggs[0].Pos.Y;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4] frame={traceLoop} 13-T4 is the OBSERVED egg tag={_t4Tag} @({_t4X:F3},{_t4Y:F3}) (the game's pick — TRAIN_DRONE ignores the addressed larva)");
                }
            }

            // --brs13t4cancel frame +1 (measured law, brs_13t4_cancel3:
            // the SAME-frame cancel cannot engage — the larva is still a
            // larva while the morph command processes, so the broadcast
            // no-ops and the bank never refunds): re-issue the broadcast
            // CANCEL (CANCEL_LAST — the egg command card) on every EGG one frame later (the egg exists now —
            // kills it, refunds the 50), then the second TRAIN_DRONE on
            // the HATCHERY in the same batch: the refund is instant, so
            // the game picks its next larva with the cancelled egg still
            // mid-teardown — "which Larva it selects" is the measurement.
            if (Settings.BlackrockSwTeal13T4Cancel && _t4CancelTraceStart >= 0
                && (int)observation.Observation.GameLoop == _t4CancelTraceStart + 1)
            {
                var cancelEggs = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG)
                    .ToList();
                if (cancelEggs.Count > 0)
                {
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} -> CANCEL_LAST eggs [{string.Join(", ", cancelEggs.Select(u => u.Tag))}] (kill the egg, refund 50)");
                    var eggCancelCmd = new ActionRawUnitCommand
                    {
                        AbilityId = (int)Abilities.CANCEL_LAST,
                    };
                    eggCancelCmd.UnitTags.AddRange(cancelEggs.Select(u => u.Tag));
                    morphActions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = eggCancelCmd,
                        },
                    });
                    // (No second morph here: the refund lands a frame
                    // late — bank is 0 at f+1 — and hatchery-addressed
                    // TRAIN_DRONE is rejected outright, brs_13t4_cancel6.)
                }
            }

            // --brs13t4cancel frame +2 (measured laws: brs_13t4_cancel5 —
            // the f+1 CANCEL_LAST works: egg torn down, the 50 refunded a
            // frame late, and the larva does NOT come back; brs_13t4_cancel6
            // — hatchery-addressed TRAIN_DRONE is rejected outright: issued
            // with bank=50, no egg, no spend): the second TRAIN_DRONE is
            // addressed to a LIVE larva once the refund is in the bank.
            // The address tag is a formality — the game morphs its OWN
            // pick regardless (brs_13t4_control) — so this measures which
            // larva the game selects with the central one dead.
            if (Settings.BlackrockSwTeal13T4Cancel && _t4CancelTraceStart >= 0
                && (int)observation.Observation.GameLoop == _t4CancelTraceStart + 2
                && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50)
            {
                var remorphLarva = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .OrderBy(u => u.Tag)
                    .FirstOrDefault();
                if (remorphLarva != null)
                {
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} -> TRAIN_DRONE addressed-to larva tag={remorphLarva.Tag} (the GAME selects the actual larva)");
                    morphActions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { remorphLarva.Tag },
                            },
                        },
                    });
                }
                else
                {
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCEL] frame={(int)observation.Observation.GameLoop} no live larva observed — second morph NOT issued");
                }
            }

            // --brs13t4cancelat=N (owner spec 2026-12-04 07:21 "If we Cancel
            // the Egg on frame 4,5, or 6 does the burst remain"): targeted
            // CANCEL_LAST on the OBSERVED 13-T4 egg N frames after the
            // morph. Measured cancel laws (brs_13t4_cancel3/5/6): the egg
            // must exist (observed f+1), the 50 refunds a frame late, and
            // the larva does NOT come back — nothing physical remains at
            // the spot. This probe measures whether any scheduled burst
            // (T1's f3 contact is already past; W4's bump ~f113; T2's kicks
            // ~f127/f240) survives the cancel.
            if (Settings.BlackrockSwTeal13T4CancelAt >= 0 && !Settings.BlackrockSwTeal13T4Keep && _t4Tag != 0 && !_t4CancelAtIssued
                && (int)observation.Observation.GameLoop == _t4CancelTraceStart + Settings.BlackrockSwTeal13T4CancelAt)
            {
                _t4CancelAtIssued = true;
                Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCELAT] frame={(int)observation.Observation.GameLoop} -> CANCEL_LAST 13-T4 egg={_t4Tag} @({_t4X:F3},{_t4Y:F3}) (kill the egg, refund 50 — burst-remains probe)");
                var cancelAtCmd = new ActionRawUnitCommand
                {
                    AbilityId = (int)Abilities.CANCEL_LAST,
                };
                cancelAtCmd.UnitTags.Add(_t4Tag);
                morphActions.Add(new SC2APIProtocol.Action
                {
                    ActionRaw = new ActionRaw
                    {
                        UnitCommand = cancelAtCmd,
                    },
                });
                if (Settings.BlackrockSwTeal13T4Cycle)
                {
                    _t4CycleStage = 1;
                    _t4CycleCancelledTag = _t4Tag;
                }
            }

            // --brs13t4cycle (owner spec 2026-12-04 07:21 "start a new Morph
            // that selects the East Egg, Cancel that, and Morph the West Egg
            // to Boost"): stage machine riding the cancel frame N.
            // Stage 1->2: the refund is in the bank a frame after the cancel
            // and the egg is gone — TRAIN_DRONE (the addressed larva is a
            // formality; the game picks — measured EAST, brs_13t4_cancel7).
            if (_t4CycleStage == 1
                && (int)observation.Observation.GameLoop > _t4CancelTraceStart + Settings.BlackrockSwTeal13T4CancelAt
                && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50
                && !observation.Observation.RawData.Units.Any(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG))
            {
                var cycleLarva2 = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .OrderBy(u => u.Tag)
                    .FirstOrDefault();
                if (cycleLarva2 != null)
                {
                    _t4CycleStage = 2;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CYCLE] frame={(int)observation.Observation.GameLoop} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} -> TRAIN_DRONE #2 addressed-to larva tag={cycleLarva2.Tag} (the GAME selects — measured EAST, brs_13t4_cancel7)");
                    morphActions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { cycleLarva2.Tag },
                            },
                        },
                    });
                }
            }

            // Stage 2->3: the East egg is observed the frame after the morph
            // — cancel it the same frame (the egg exists; the cancel
            // engages, the refund lands a frame late).
            if (_t4CycleStage == 2)
            {
                var eastEgg = observation.Observation.RawData.Units
                    .FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _t4CycleCancelledTag);
                if (eastEgg != null)
                {
                    _t4CycleStage = 3;
                    _t4CycleCancelledTag = eastEgg.Tag;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CYCLE] frame={(int)observation.Observation.GameLoop} egg#2 (the game's pick #2) tag={eastEgg.Tag} @({eastEgg.Pos.X:F3},{eastEgg.Pos.Y:F3}) -> CANCEL_LAST (kill it, refund 50)");
                    var eastCancelCmd = new ActionRawUnitCommand
                    {
                        AbilityId = (int)Abilities.CANCEL_LAST,
                    };
                    eastCancelCmd.UnitTags.Add(eastEgg.Tag);
                    morphActions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = eastCancelCmd,
                        },
                    });
                }
            }

            // Stage 3->4: the second refund is in the bank and the East egg
            // is gone — the third TRAIN_DRONE (predicted pick: the WEST
            // larva — the oldest survivor, brs_13t4_control oldest-first).
            if (_t4CycleStage == 3
                && (int)observation.Observation.GameLoop > _t4CancelTraceStart + Settings.BlackrockSwTeal13T4CancelAt
                && (observation.Observation.PlayerCommon?.Minerals ?? 0) >= 50
                && !observation.Observation.RawData.Units.Any(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG))
            {
                var cycleLarva3 = observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .OrderBy(u => u.Tag)
                    .FirstOrDefault();
                if (cycleLarva3 != null)
                {
                    _t4CycleStage = 4;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CYCLE] frame={(int)observation.Observation.GameLoop} bank={(observation.Observation.PlayerCommon?.Minerals ?? 0)} -> TRAIN_DRONE #3 addressed-to larva tag={cycleLarva3.Tag} (the GAME selects — predicted WEST, oldest surviving larva)");
                    morphActions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                UnitTags = { cycleLarva3.Tag },
                            },
                        },
                    });
                }
            }

            // Stage 4->5: the third egg is observed — KEPT as the boost.
            // Re-record 13-T4 to it so the rally (and any live targeting)
            // follows the surviving egg.
            if (_t4CycleStage == 4)
            {
                var westEgg = observation.Observation.RawData.Units
                    .FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _t4CycleCancelledTag);
                if (westEgg != null)
                {
                    _t4CycleStage = 5;
                    _t4Tag = westEgg.Tag;
                    _t4X = westEgg.Pos.X;
                    _t4Y = westEgg.Pos.Y;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CYCLE] frame={(int)observation.Observation.GameLoop} egg#3 (the game's pick #3) tag={_t4Tag} @({_t4X:F3},{_t4Y:F3}) — KEPT as the boost; 13-T4 re-recorded");
                }
            }

            // --brs13t4cancelat trace: bank/larvae/eggs around the cancel
            // window (the refund signature + the larva-does-not-return
            // check); the window stretches over the whole cycle sequence.
            if (Settings.BlackrockSwTeal13T4CancelAt >= 0 && _t4CancelTraceStart >= 0)
            {
                var caLoop = (int)observation.Observation.GameLoop;
                var caStart = _t4CancelTraceStart + Settings.BlackrockSwTeal13T4CancelAt;
                if (caLoop >= caStart - 1 && caLoop <= caStart + (Settings.BlackrockSwTeal13T4Cycle ? 10 : 4))
                {
                    var caMinerals = observation.Observation.PlayerCommon?.Minerals ?? 0;
                    var caLarvae = observation.Observation.RawData.Units
                        .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                        .ToList();
                    var caEggs = observation.Observation.RawData.Units
                        .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG)
                        .ToList();
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-CANCELAT] frame={caLoop} bank={caMinerals} larvae=[{string.Join(", ", caLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] eggs=[{string.Join(", ", caEggs.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}]");
                }
            }

            if (!_seeded)
            {
                TrySeed((int)observation.Observation.GameLoop, observation);
                return morphActions.Count > 0 ? morphActions : Array.Empty<SC2APIProtocol.Action>();
            }

            var relativeFrame = Settings.GetRelativeFrame((int)observation.Observation.GameLoop);
            if (!_telemetryLogged && relativeFrame >= TelemetryFrame)
            {
                LogTelemetry(observation, relativeFrame);
            }

            // --brst4rallyprobe=TA|SMR (owner spec 2026-12-03 19:42: "change
            // the Rally Point of the Morph back and Forth from TA to SMR
            // point" — first the transparency law probe): one-shot
            // RALLY_MORPHING_UNIT the frame after the egg is observed.
            // TA = mineral rally (owner hypothesis: transparent to move
            // thru), SMR = point rally at TA's SmReturn point (solid).
            if (Settings.BlackrockSwTeal13T4RallyProbe != null && !_t4RallyProbeIssued && _t4Tag != 0 && relativeFrame >= 2)
            {
                _t4RallyProbeIssued = true;
                var probeToMineral = string.Equals(Settings.BlackrockSwTeal13T4RallyProbe, "TA", StringComparison.OrdinalIgnoreCase);
                Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4-PROBE] frame={relativeFrame} rally 13-T4 egg={_t4Tag} -> {(probeToMineral ? $"TA mineral={_taTag}" : $"SMR point=({_taSmrX:F3},{_taSmrY:F3})")}");
                var probeCmd = new ActionRawUnitCommand
                {
                    AbilityId = (int)Abilities.RALLY_MORPHING_UNIT,
                    UnitTags = { _t4Tag },
                };
                if (probeToMineral)
                {
                    probeCmd.TargetUnitTag = _taTag;
                }
                else
                {
                    probeCmd.TargetWorldSpacePos = new Point2D { X = _taSmrX, Y = _taSmrY };
                }
                morphActions.Add(new SC2APIProtocol.Action
                {
                    ActionRaw = new ActionRaw { UnitCommand = probeCmd },
                });
            }

            // --brs13t4 (owner spec 2026-12-03 04:53 "When W4 flips change
            // the Morph Set Rally Point to TA"): W4's first flip = carrying
            // minerals and clear of SA (>1.5u from SA's center — the deposit
            // approach is inside that). One-shot RALLY_MORPHING_UNIT on the
            // egg with TA as the target.
            SC2APIProtocol.Action rallyAction = null;
            if (Settings.BlackrockSwTeal13T4 && !Settings.BlackrockSwTeal13T4Keep && !_t4RallyIssued && _t4Tag != 0 && _taTag != 0)
            {
                var w4u = observation.Observation.RawData.Units.FirstOrDefault(u => u != null && u.Tag == _w4Tag);
                if (w4u != null && w4u.BuffIds != null && w4u.BuffIds.Any(b => b == 271 || b == 272))
                {
                    var w4SaDist = Math.Sqrt((w4u.Pos.X - _saX) * (w4u.Pos.X - _saX) + (w4u.Pos.Y - _saY) * (w4u.Pos.Y - _saY));
                    if (w4SaDist > 1.5)
                    {
                        _t4RallyIssued = true;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL 13-T4] frame={relativeFrame} W4 flip detected (carry buff, {w4SaDist:F2}u from SA) — rally 13-T4 egg={_t4Tag} -> TA={_taTag}");
                        rallyAction = new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.RALLY_MORPHING_UNIT,
                                    UnitTags = { _t4Tag },
                                    TargetUnitTag = _taTag,
                                },
                            },
                        };
                    }
                }
            }

            // --brspool388stay (owner spec 2026-12-08 13:32 "Once pool has
            // started and bank reaches 50 create a drone 13-T4, that Drone
            // will work TB. After that drone starts Morphing we want an
            // overlord."): three observed-state-gated beats — (1) the pool
            // STRUCTURE in the raw units latches _stayPoolObserved; (2) pool
            // + bank >= 50 -> TRAIN_DRONE addressed to a live larva (the
            // game morphs its own pick — the f0-morph law); the OBSERVED egg
            // becomes 13-T4, is labeled, and is rallied to TB so the hatched
            // drone auto-mines it; (3) the 13-T4 egg observed + bank >= 100
            // -> TRAIN_OVERLORD addressed to the hatchery (the game selects
            // the larva — the cancel-probe precedent). Stay mode runs no
            // other morph source, so the first egg observed IS 13-T4.
            // Fourth beat (owner spec 2026-12-09 07:37 "then another drone
            // at the next 50", redirected 09:07 to build-manager
            // production): the overlord beat sets
            // MacroData.DesiredUnitCounts[ZERG_DRONE] = 14 and opens the
            // drone-#2 window; BabySharkBuildManager morphs the drone
            // itself; this block labels and rallies the manager's egg.
            // --brs13t4keep adaptations (owner spec 10:42 "Keep the egg ...
            // do not cancel"): the f0 egg is kept — it hatches into the
            // 13-T4 drone BEFORE the pool, so (a) the egg latch grabs it at
            // f1 and rallies it to TB, (b) the post-pool 13-T4 TRAIN_DRONE
            // beat is SKIPPED (the kept egg IS the 13th drone — a second
            // morph would overshoot), and (c) the overlord gate carries an
            // explicit _stayPoolObserved term (the f1 egg latch would
            // otherwise open the bank-100 gate at f243, long before the
            // pool).
            if (Settings.BlackrockSwTealPool388 && Settings.BlackrockSwTealPool388Stay)
            {
                var stayUnits = observation.Observation.RawData.Units;
                var stayBank = observation.Observation.PlayerCommon?.Minerals ?? 0;
                var stayLoop = (int)observation.Observation.GameLoop;
                // NEW RULE (owner 2026-12-12 00:27 — "THIS NEEDS TO BE THE
                // LAST TIME"): NO FAKE LABELS EVER. Do NOT label a larva or
                // an egg — the tag DIES at morph/hatch and the label rots
                // on a dead unit, or stacks into re-label bandages (the
                // 15-B4 -> 13-T4 corruption). The ONLY labeling path: when
                // the build sees a WORKER from observation WITHOUT a
                // label, it gives the next role. The S1 probe gates on the
                // canon labels having landed (without it the scan could
                // label one of the twelve during f0 seeding); the
                // AssignedWorkers check protects a canon worker whose
                // label hasn't landed yet. Every egg/larva SetLabel that
                // used to live below is deleted — this scan is the only
                // drone-labeling path left in this build.
                if (Settings.BlackrockSwTealMh12 && (BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("S1") ?? 0) != 0)
                {
                    var ruleStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                    var ruleAssigned = Globals.CurrentMapData?.AssignedWorkers?.ElementAtOrDefault(ruleStartIndex);
                    foreach (var ruleDrone in stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_DRONE))
                    {
                        if (!string.IsNullOrEmpty(BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetLabel(ruleDrone.Tag)))
                        {
                            continue;
                        }
                        if (ruleAssigned?.Any(a => a != null && a.UnitID == ruleDrone.Tag) == true)
                        {
                            continue;
                        }
                        var ruleRole = $"{_stayNextUnlabeledDroneN}-T4";
                        _stayNextUnlabeledDroneN++;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL ROLE] frame={stayLoop} unlabeled worker tag={ruleDrone.Tag} @({ruleDrone.Pos.X:F3},{ruleDrone.Pos.Y:F3}) -> {ruleRole} (the NEW RULE: label the next unlabeled WORKER from observation; eggs/larvae are NEVER labeled)");
                        BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.SetLabel(ruleRole, ruleDrone.Tag);
                    }
                }
                if (!_stayPoolObserved)
                {
                    var poolUnit = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_SPAWNINGPOOL);
                    if (poolUnit != null)
                    {
                        _stayPoolObserved = true;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} SPAWNING_POOL observed tag={poolUnit.Tag} @({poolUnit.Pos.X:F3},{poolUnit.Pos.Y:F3}) bank={stayBank} — 13-T4 window open");
                    }
                }
                // --brsmh12pooldrone (owner spec 2026-12-11 13:02 "As soon as
                // the Pool Starts Morph a drone because we have 55 after S3
                // starts MH so we would have 5 with a drone on the way";
                // RE-GATED 13:08 — the pool-start spend broke the build):
                // gated on _stayMh12Seeded, NOT _stayPoolObserved. The
                // 13:06:47 run proved why: the 50 spend dropped bank under
                // the --brsmh12bank (220) seed gate right at S3's f893 SA
                // pickup edge — the latch missed the edge, fired ~f1007,
                // and the book's ABSOLUTE floors (return f933, thru f955)
                // had already passed, so the rows fired out of position
                // (S3 stood at the aim (24.5,18.0) still carrying at f1090;
                // the MH never built). Gating on the seed instead: the
                // champion latch timing is untouched, and the drone fires
                // the very next frame (bank ~270 >= 50) — ~f894, still ~400
                // frames before the MH. Champion arithmetic: income
                // f388->f1051 ~355, minus this 50 = 305 >= 300 at the
                // build — MH frames unchanged, bank lands at ~5 with the
                // drone on the way. Larva-addressed (the f0-morph law: the
                // game morphs its own pick regardless of the addressee).
                // Stops at _stayMh12Logged so it can't double with the
                // post-MH s2ta ladder's drone (separate
                // _stayMhPoolDroneIssued state; that ladder is S2Ta-gated
                // anyway). --brsmh12pooldroneearly swaps the gate back to
                // _stayPoolObserved (the drone fires ~f490, the owner's
                // original "as soon as the pool starts" timing) and is
                // ONLY safe paired with --brsmh12bank=170 — the spend
                // leaves ~220 at the f893 edge, still clearing 170
                // (law 23/24); with the 220 gate it is the 13:06 break.
                if (Settings.BlackrockSwTealMh12 && Settings.BlackrockSwTealMh12PoolDrone
                    && (Settings.BlackrockSwTealMh12PoolDroneEarly ? _stayPoolObserved : _stayMh12Seeded)
                    && !_stayMh12Logged && !_stayMhPoolDroneIssued && stayBank >= 50)
                {
                    var pdLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                    if (pdLarvae.Count > 0)
                    {
                        _stayMhPoolDroneIssued = true;
                        _stayMhPoolDroneMorphFrame = stayLoop; // the morph-egg observation trace window (owner 16:43)
                        var pdEggsAtMorph = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG).ToList();
                        var pdAddressed = pdLarvae.OrderByDescending(u => u.Tag).First(); // formal addressee — the game morphs its own pick
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} larvae=[{string.Join(", ", pdLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] eggs=[{string.Join(", ", pdEggsAtMorph.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3}) prog={u.BuildProgress:F2}"))}] -> TRAIN_DRONE pool-start drone addressed-to tag={pdAddressed.Tag} (the GAME selects)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.TRAIN_DRONE,
                                    UnitTags = { pdAddressed.Tag },
                                },
                            },
                        });
                    }
                }
                // Morph-egg observation trace (owner 2026-12-11 16:43 "We may
                // need to see what observation shows at the morphing egg ...
                // I don't think we have control over which larva morphs"):
                // the game picks the larva (the f0-morph law), so every egg
                // with tag/pos/buildProgress logs for the 6 frames after
                // the morph issues — which egg the game actually made is
                // visible against the larvae list above.
                if (_stayMhPoolDroneMorphFrame >= 0 && stayLoop >= _stayMhPoolDroneMorphFrame && stayLoop <= _stayMhPoolDroneMorphFrame + 6)
                {
                    var traceEggs = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG).ToList();
                    var traceLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                    Console.WriteLine($"[BLACKROCK-SW-TEAL 14-T4-MORPH] frame={stayLoop} eggs=[{string.Join(", ", traceEggs.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3}) prog={u.BuildProgress:F2}"))}] larvae=[{string.Join(", ", traceLarvae.Select(u => $"{u.Tag}"))}]");
                }
                // Pool-drone assignment (owner 2026-12-11 13:48 "The new
                // drone that we just morphed assign it to TB"; RALLY
                // DELETED 14:06 — "do Not rally It takes the next
                // available mineral no matter where you assign it"):
                // the 13-T4 keep-egg machinery owns the f0 egg, so this
                // latch claims the FIRST egg that isn't 13-T4's (the
                // f0-morph law: the game morphs its own pick, the egg is
                // not necessarily the addressed larva) and records its
                // spot. The hatched drone gets the owner's three-leg TB
                // book instead of a rally (below).
                if (_stayMhPoolDroneIssued && _stayMhPoolDroneEggTag == 0)
                {
                    var pdEgg = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _stayT4EggTag);
                    if (pdEgg != null)
                    {
                        _stayMhPoolDroneEggTag = pdEgg.Tag;
                        _stayMhPoolDroneEggX = pdEgg.Pos.X;
                        _stayMhPoolDroneEggY = pdEgg.Pos.Y;
                        var pdAllEggs = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG).ToList();
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} pool-drone egg observed tag={pdEgg.Tag} @({pdEgg.Pos.X:F3},{pdEgg.Pos.Y:F3}) prog={pdEgg.BuildProgress:F2} eggs=[{string.Join(", ", pdAllEggs.Select(u => $"{u.Tag} prog={u.BuildProgress:F2}"))}] (tag/spot recorded only — NO egg label, the NEW RULE; the hatchling gets 14-T4 from the unlabeled-worker scan)");
                    }
                }
                // 14-T4 hatchling latch + TB book (owner 2026-12-11 14:06:
                // "It needs a Mineral Walk to SA to move thru T2 and angle
                // around TA then a move to TB in order to avoid other
                // workers and fit in the pocket. First try f788 Mineral
                // Walk to SA then move to TB harvest point f806. Smart on
                // TB f830"). The hatchling is latched the frame the egg
                // leaves the raw units, a drone within 2.5u of the egg's
                // recorded spot (the T4-GAS latch verbatim). NO FAKE LABELS
                // (owner 00:27): the label service is a plain tag map and
                // does NOT follow egg->drone morphs, so this latch records
                // the hatchling's TAG only — the 14-T4 label itself comes
                // from the unlabeled-worker scan above.
                // SELF-ONBOARD + SEED (the 14:18 fix): the seed no longer
                // WAITS for an assigned entry — the 14:17 run proved one
                // NEVER exists: W-B3/W-S3 of the canonical twelve
                // pre-inflate the temp-spec count to 2, 13-T4's hatchling
                // takes the B4 slot, and the pool-drone is [TEMP DRONE
                // SKIP] beyond the specs — the executor walks ASSIGNED
                // workers only, so the drone default-mined SB under a raw
                // 1183 (telemetry: single 1183 f785-823, never a book).
                // TryOnboard14T4 mirrors OnboardTempDrone (team entry +
                // assigned record on the SA template target, role S4 — the
                // owner's 16:43 "start as an 'S' worker"); the seed still
                // refuses to overwrite an in-progress carrying trip.
                if (_stayMhPoolDroneEggTag != 0 && _stayMh144Tag == 0)
                {
                    var pdEggGone = !stayUnits.Any(u => u != null && u.Tag == _stayMhPoolDroneEggTag && u.UnitType == (uint)UnitTypes.ZERG_EGG);
                    if (pdEggGone)
                    {
                        var pdHatchling = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_DRONE
                            && Math.Abs(u.Pos.X - _stayMhPoolDroneEggX) <= 2.5f && Math.Abs(u.Pos.Y - _stayMhPoolDroneEggY) <= 2.5f);
                        if (pdHatchling != null)
                        {
                            _stayMh144Tag = pdHatchling.Tag;
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} 14-T4 hatchling tag={pdHatchling.Tag} @({pdHatchling.Pos.X:F3},{pdHatchling.Pos.Y:F3}) latched (egg gone from raw units; label from the unlabeled-worker scan)");
                        }
                    }
                }
                if (_stayMh144Tag != 0 && !_stayMh144Seeded)
                {
                    var pdDroneUnit = stayUnits.FirstOrDefault(u => u != null && u.Tag == _stayMh144Tag);
                    var pdCarrying = pdDroneUnit?.BuffIds != null && pdDroneUnit.BuffIds.Any(b => b == 271 || b == 272);
                    if (pdDroneUnit != null && !pdCarrying)
                    {
                        if (Settings.RuntimeWorkers.TryGetValue(_stayMh144Tag, out var pdRt)
                            && pdRt.Instructions.Count > 0
                            && string.Equals(pdRt.Instructions[0].InstructionSet, Set, StringComparison.Ordinal))
                        {
                            _stayMh144Seeded = true; // already ours (a re-entry)
                        }
                        else
                        {
                            var pdStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                            var pdAssigned = Globals.CurrentMapData?.AssignedWorkers?.ElementAtOrDefault(pdStartIndex);
                            var pdHasAssigned = pdAssigned?.Any(a => a != null && a.UnitID == _stayMh144Tag) == true;
                            if (!pdHasAssigned)
                            {
                                pdHasAssigned = TryOnboard14T4(pdDroneUnit, pdStartIndex, pdAssigned, stayLoop);
                            }
                            if (pdHasAssigned && TryBuild14T4Book(stayUnits, out var pdBook, out var pdDesc))
                            {
                                _stayMh144Seeded = true;
                                SeedBook(_stayMh144Tag, pdBook, stayLoop, "14T4SA");
                                Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} 14-T4 SA pair book seeded: {pdDesc}");
                            }
                        }
                    }
                }
                if (_stayPoolObserved && !Settings.BlackrockSwTeal13T4Keep && !_stayT4MorphIssued && stayBank >= 50)
                {
                    var stayLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                    if (stayLarvae.Count > 0)
                    {
                        _stayT4MorphIssued = true;
                        var addressed = stayLarvae.OrderByDescending(u => u.Tag).First(); // formal addressee — the game morphs its own pick
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} larvae=[{string.Join(", ", stayLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] -> TRAIN_DRONE 13-T4 addressed-to tag={addressed.Tag} (the GAME selects; observed egg labeled 13-T4)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.TRAIN_DRONE,
                                    UnitTags = { addressed.Tag },
                                },
                            },
                        });
                    }
                }
                // Under --brs13t4keep the f451 morph never issues — the kept
                // f0 egg's HATCHLING is 13-T4. The egg's TAG is recorded
                // here the frame it is observed (for the TB rally below and
                // the pool-drone latch's exclusion) — the egg itself is NOT
                // labeled; the drone's 13-T4 label comes from the
                // unlabeled-worker scan (NO FAKE LABELS, owner 00:27).
                if ((_stayT4MorphIssued || Settings.BlackrockSwTeal13T4Keep) && _stayT4EggTag == 0)
                {
                    var stayEggs = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG).ToList();
                    if (stayEggs.Count > 0)
                    {
                        var egg = stayEggs.OrderByDescending(u => u.Tag).First();
                        _stayT4EggTag = egg.Tag;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} 13-T4's OBSERVED egg tag={egg.Tag} @({egg.Pos.X:F3},{egg.Pos.Y:F3}) eggs=[{string.Join(", ", stayEggs.Select(u => $"{u.Tag}"))}] (tag recorded for the TB rally — NO egg label, the NEW RULE)");
                    }
                }
                if (_stayT4EggTag != 0 && !_stayT4RallyIssued)
                {
                    // TB's live tag from THIS game's map data — resolved
                    // each attempt, never hardcoded (the TrySeed contract).
                    var stayStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                    var stayTb = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(stayStartIndex)?
                        .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                    var liveTb = stayTb != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == stayTb.UnitTag) : null;
                    if (liveTb != null)
                    {
                        _stayT4RallyIssued = true;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} rally 13-T4 egg={_stayT4EggTag} -> TB mineral={liveTb.Tag} (the hatched drone auto-mines TB)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.RALLY_MORPHING_UNIT,
                                    UnitTags = { _stayT4EggTag },
                                    TargetUnitTag = liveTb.Tag,
                                },
                            },
                        });
                    }
                }
                // --brsstaydronefirst (owner spec 2026-12-09 13:20 "The first
                // Morph after the pool should be a drone at 50, followed by
                // an Overlord then another drone"): in the keep-egg world
                // the bank-50 13-T4 beat above is skipped (the kept f0 egg
                // IS the 13th drone), so this beat inserts the pool's first
                // morph — a manual drone at bank 50, addressed to a live
                // larva (the f0-morph law). The existing drone-#2 latch
                // below labels its egg T4 and rallies it to TB. Desired
                // drones is deliberately NOT set here: at this beat the
                // count is 13 with no drone egg, so a desired of 14 would
                // make the build manager fire in the SAME bank-50 window
                // and the manual morph plus the manager's would overshoot
                // (two eggs, 15 drones before the overlord). The manual egg
                // counts as in-progress when the overlord beat later sets
                // 14 — the manager stays quiet.
                if (!Settings.BlackrockSwTealMh12
                    && Settings.BlackrockSwTealStayDroneFirst && Settings.BlackrockSwTeal13T4Keep
                    && _stayPoolObserved && !_stayDroneFirstMorphIssued && stayBank >= 50)
                {
                    var dfLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                    if (dfLarvae.Count > 0)
                    {
                        _stayDroneFirstMorphIssued = true;
                        _stayDrone2WindowOpen = true; // the drone-#2 latch below claims this egg's tag for the TB rally — the hatched drone's label comes from the unlabeled-worker scan (NO egg label)
                        var dfAddressed = dfLarvae.OrderByDescending(u => u.Tag).First(); // formal addressee — the game morphs its own pick
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} larvae=[{string.Join(", ", dfLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] -> TRAIN_DRONE drone-first addressed-to tag={dfAddressed.Tag} (the GAME selects; observed egg rallied TB — NO egg label, the NEW RULE)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.TRAIN_DRONE,
                                    UnitTags = { dfAddressed.Tag },
                                },
                            },
                        });
                    }
                }
                if (!Settings.BlackrockSwTealMh12
                    && _stayPoolObserved && _stayT4EggTag != 0 && !_stayOverlordIssued && stayBank >= 100)
                {
                    // Addressed to a live LARVA, not the hatchery (measured
                    // brs_pool388_bank200b: hatchery-addressed TRAIN_OVERLORD
                    // fizzled in EVERY stay run — bank 100 kept rising with
                    // no 50 spend, no egg; the drone morphs addressed to
                    // larvae all spent. The f0-morph law applies both ways:
                    // the game morphs its own pick regardless of the
                    // addressee).
                    var ovLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                    if (ovLarvae.Count > 0)
                    {
                        _stayOverlordIssued = true;
                        // Owner spec 2026-12-09 09:07: once the overlord
                        // begins to morph, desired drones = 14 IN THE BUILD
                        // MANAGER — BabySharkBuildManager's desired-count
                        // production (below) morphs larvae toward 14 done+in-
                        // progress as the bank allows, replacing the manual
                        // drone-#2 morph beat (a manual beat plus the manager
                        // would overshoot the 14 cap with a 15th drone).
                        MacroData.DesiredUnitCounts[UnitTypes.ZERG_DRONE] = 14;
                        _stayDrone2WindowOpen = true;
                        var ovAddressed = ovLarvae.OrderByDescending(u => u.Tag).First(); // formal addressee — the game morphs its own pick
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} larvae=[{string.Join(", ", ovLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] -> TRAIN_OVERLORD addressed-to tag={ovAddressed.Tag} (the GAME selects)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.TRAIN_OVERLORD,
                                    UnitTags = { ovAddressed.Tag },
                                },
                            },
                        });
                    }
                }
                // Second drone (owner spec 2026-12-09 07:37 "then another
                // drone at the next 50", redirected 09:07 to build-manager
                // production): the overlord beat sets
                // MacroData.DesiredUnitCounts[ZERG_DRONE] = 14 and opens
                // this window; BabySharkBuildManager morphs the drone
                // itself (bank >= 50, done+in-progress < 14). This block
                // does NOT issue the morph — it rallies the manager's egg:
                // the first egg observed that is neither 13-T4's nor the
                // overlord's is the post-overlord ladder drone, rallied to
                // TB so it auto-mines TB when the morph completes. Its
                // label comes from the unlabeled-worker scan — NO egg
                // label (the NEW RULE, owner 2026-12-12 00:27).
                if (_stayOverlordIssued && _stayOverlordEggTag == 0)
                {
                    // The latch excludes BOTH prior eggs: 13-T4's AND the
                    // drone-first/drone-#2 egg (measured brs_pool388_dronefirst:
                    // with the drone morphing at bank 50 and the overlord at
                    // bank 100, the drone egg is still unhatched (~400f morph)
                    // when the overlord issues — without the drone-2 exclusion
                    // this latch grabbed the DRONE egg as "the overlord egg"
                    // the same frame TRAIN_OVERLORD was issued).
                    var ovEgg = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _stayT4EggTag && u.Tag != _stayDrone2EggTag);
                    if (ovEgg != null)
                    {
                        _stayOverlordEggTag = ovEgg.Tag;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} overlord egg observed tag={ovEgg.Tag} @({ovEgg.Pos.X:F3},{ovEgg.Pos.Y:F3}) eggs=[{string.Join(", ", stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG).Select(u => $"{u.Tag}"))}]");
                        if (Settings.BlackrockSwTealStayDroneFirst)
                        {
                            // Owner spec 2026-12-09 13:20 "...followed by an
                            // Overlord then another drone": the drone-first
                            // ladder's third morph. Count at this latch: 13
                            // drones + the drone-first egg in-progress = 14,
                            // so a desired of 15 makes the build manager
                            // morph exactly one more drone at the next
                            // bank-50 window (the pending-counter gate keeps
                            // it to one).
                            MacroData.DesiredUnitCounts[UnitTypes.ZERG_DRONE] = 15;
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} drone-first ladder: desired drones 14 -> 15 (the post-overlord drone, manager-morphed at bank 50)");
                        }
                    }
                }
                if (_stayDrone2WindowOpen && _stayDrone2EggTag == 0)
                {
                    var drone2Egg = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _stayT4EggTag && u.Tag != _stayOverlordEggTag);
                    if (drone2Egg != null)
                    {
                        _stayDrone2EggTag = drone2Egg.Tag;
                        // --brst4gas hatch detection anchor: the egg's latched
                        // position — the hatchling appears here (measured
                        // brs_pool388_dronefirst2: drone 4363124737 within
                        // 0.5u of the egg's last spot at f787).
                        _stayDrone2EggX = drone2Egg.Pos.X;
                        _stayDrone2EggY = drone2Egg.Pos.Y;
                        // NO FAKE LABELS (owner 00:27): the egg is NOT
                        // labeled — the hatched drone's label comes from the
                        // unlabeled-worker scan.
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} drone #2 (the build manager's post-overlord ladder drone) is the OBSERVED egg tag={drone2Egg.Tag} @({drone2Egg.Pos.X:F3},{drone2Egg.Pos.Y:F3})");
                    }
                }
                if (_stayDrone2EggTag != 0 && !_stayDrone2RallyIssued)
                {
                    // TB's live tag from THIS game's map data — resolved
                    // each attempt, never hardcoded (the TrySeed contract),
                    // same as the 13-T4 rally above.
                    var drone2StartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                    var drone2Tb = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(drone2StartIndex)?
                        .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                    var drone2LiveTb = drone2Tb != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == drone2Tb.UnitTag) : null;
                    if (drone2LiveTb != null)
                    {
                        _stayDrone2RallyIssued = true;
                        Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} rally drone #2 egg={_stayDrone2EggTag} -> TB mineral={drone2LiveTb.Tag} (the hatched drone auto-mines TB; its label comes from the unlabeled-worker scan — NO egg label, the NEW RULE)");
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.RALLY_MORPHING_UNIT,
                                    UnitTags = { _stayDrone2EggTag },
                                    TargetUnitTag = drone2LiveTb.Tag,
                                },
                            },
                        });
                    }
                }
                // --brst4gas (owner spec 2026-12-09 13:49, VS frame ~800: "The
                // new drone that started morphing after the pool ... completes
                // just before f800. Around f787 or 788 give it a move to mine
                // TB once, return Cargo, then go to VB and build an
                // Extractor"): the drone-first hatchling is LATched the frame
                // its egg leaves the raw units (measured brs_pool388_
                // dronefirst2: egg 4352638977 gone, drone 4363124737 at the
                // egg's spot, f787 — the owner's f787/788 IS the hatch), then
                // BOOKED once the build manager's temp onboarding has run:
                // the executor walks ASSIGNED workers only, so the seed is
                // worthless until the 4th temp spec (T4G/TB, the
                // --brst4gas addition) has created the assigned entry and
                // loaded the jitMH5x5 temp book — which this block then
                // OVERWRITES with the gas book (owner spec 13:49 as rerouted
                // 14:31 + 18:13): SMART TB (row 0), hf43 hold, the rerouted
                // return (E-side move on carrying -> M42 mineral walk armed
                // BEFORE contact -> wait until 2-T2 has passed thru -> the
                // return fires from wherever the drone stands), then a queued
                // move to the VB geyser's HarvestPoint and a plain queued
                // BUILD_EXTRACTOR on the live VB geyser (the executor's VB
                // branch — no B3 trick morph/cancel).
                if (Settings.BlackrockSwTealT4Gas && Settings.BlackrockSwTealStayDroneFirst && Settings.BlackrockSwTeal13T4Keep)
                {
                    if (_stayGasDroneTag == 0 && _stayDrone2EggTag != 0 && _stayDrone2EggX >= 0f)
                    {
                        var gasEggGone = !stayUnits.Any(u => u != null && u.Tag == _stayDrone2EggTag && u.UnitType == (uint)UnitTypes.ZERG_EGG);
                        if (gasEggGone)
                        {
                            var hatchling = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_DRONE
                                && Math.Abs(u.Pos.X - _stayDrone2EggX) <= 2.5f && Math.Abs(u.Pos.Y - _stayDrone2EggY) <= 2.5f);
                            if (hatchling != null)
                            {
                                _stayGasDroneTag = hatchling.Tag;
                                Console.WriteLine($"[BLACKROCK-SW-TEAL T4-GAS] frame={stayLoop} hatchling tag={hatchling.Tag} @({hatchling.Pos.X:F3},{hatchling.Pos.Y:F3}) latched — awaiting the T4G temp onboard");
                            }
                        }
                    }
                    if (_stayGasDroneTag != 0 && !_stayGasSeeded)
                    {
                        if (!Settings.RuntimeWorkers.TryGetValue(_stayGasDroneTag, out var gasRt)
                            || gasRt.Instructions.Count == 0)
                        {
                            // The T4G temp onboard has not run yet — the
                            // executor walks assigned workers only, so
                            // seeding now would plant a book nothing
                            // executes (brs_pool388_t4gas run 1).
                        }
                        else if (string.Equals(gasRt.Instructions[0].InstructionSet, Set, StringComparison.Ordinal))
                        {
                            _stayGasSeeded = true; // already ours (a re-entry after a restart)
                        }
                        else
                        {
                            // The jitMH5x5 temp book is in place (the assigned
                            // entry exists) — overwrite it with the gas book.
                            // Only while the trip hasn't started (the drone
                            // not yet carrying) so a re-seed can never reset
                            // an in-progress trip.
                            var gasDroneUnit = stayUnits.FirstOrDefault(u => u != null && u.Tag == _stayGasDroneTag);
                            var gasCarrying = gasDroneUnit?.BuffIds != null && gasDroneUnit.BuffIds.Any(b => b == 271 || b == 272);
                            if (gasDroneUnit != null && !gasCarrying && TryBuildT4GasBook(stayUnits, _w2Tag, out var gasBook, out var gasDesc))
                            {
                                _stayGasSeeded = true;
                                SeedBook(_stayGasDroneTag, gasBook, stayLoop, "T4GAS");
                                Console.WriteLine($"[BLACKROCK-SW-TEAL T4-GAS] frame={stayLoop} gas book seeded over the temp book: {gasDesc}");
                            }
                        }
                    }
                    // Completion evidence: the build-morph runs ~21 game
                    // seconds AFTER the walk into range, and the worker book
                    // ends at the build command (WORKER INSTRUCTION FAILURE)
                    // — without this line the log records the issue but never
                    // the outcome (brs_pool388_t4gas2: issued f907, observed
                    // nothing past the f918 move/build orders).
                    if (_stayGasSeeded && !_stayGasExtractorLogged)
                    {
                        var gasStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                        var gasVbEntry = Globals.CurrentMapData?.OrderedMainVespene?.ElementAtOrDefault(gasStartIndex)?
                            .FirstOrDefault(v => v != null && string.Equals(v.Label, "VB", StringComparison.OrdinalIgnoreCase) && v.Position != null);
                        if (gasVbEntry != null)
                        {
                            var extractor = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EXTRACTOR
                                && Math.Abs(u.Pos.X - gasVbEntry.Position.X) < 1.5f && Math.Abs(u.Pos.Y - gasVbEntry.Position.Y) < 1.5f);
                            if (extractor != null)
                            {
                                _stayGasExtractorLogged = true;
                                Console.WriteLine($"[BLACKROCK-SW-TEAL T4-GAS] frame={stayLoop} EXTRACTOR observed tag={extractor.Tag} @({extractor.Pos.X:F3},{extractor.Pos.Y:F3}) buildProgress={extractor.BuildProgress:F3}");
                            }
                        }
                    }
                }
                // --brst4gas phase 2 (owner spec 2026-12-10 03:05): "When
                // 16-T4G flips on SB around f1149 have it Mineral Walk around
                // all its fellow workers so they can pass thru. Like the
                // previous Extractor Builder when it reaches the same place
                // it can return cargo. After it has returned cargo move to
                // 2.5 SE of the MacroHatchery Snap and build a Hatchery at
                // 275 bank." The 16-T4G drone (the second T4G temp onboard —
                // the label service's current "16-T4G" holder, never the gas
                // drone) is booked ON its SB carrying edge: carrying buff +
                // still within 2.5u of SB's center (the whole early return
                // leg qualifies, so the exact flip frame needs no frame
                // number). The jitMH5x5 temp book is overwritten the way the
                // gas book overwrote it — only while the runtime book is not
                // already one of ours, so a re-entry can never reset an
                // in-progress trip.
                if (Settings.BlackrockSwTealT4Gas && Settings.BlackrockSwTealStayDroneFirst && Settings.BlackrockSwTeal13T4Keep
                    && _stayGasSeeded && !_stayMhSeeded)
                {
                    var mhTag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("16-T4G") ?? 0;
                    var mhUnit = mhTag != 0 && mhTag != _stayGasDroneTag
                        ? stayUnits.FirstOrDefault(u => u != null && u.Tag == mhTag && u.UnitType == (uint)UnitTypes.ZERG_DRONE)
                        : null;
                    if (mhUnit != null
                        && mhUnit.BuffIds != null && mhUnit.BuffIds.Any(b => b == 271 || b == 272))
                    {
                        var mhStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                        var mhSb = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(mhStartIndex)?
                            .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                        var atSbFace = false;
                        if (mhSb != null && mhSb.Position != null && (mhSb.Position.X != 0f || mhSb.Position.Y != 0f))
                        {
                            var sdx = mhUnit.Pos.X - mhSb.Position.X;
                            var sdy = mhUnit.Pos.Y - mhSb.Position.Y;
                            atSbFace = sdx * sdx + sdy * sdy <= 2.5f * 2.5f;
                        }
                        if (atSbFace
                            && Settings.RuntimeWorkers.TryGetValue(mhTag, out var mhRt)
                            && mhRt.Instructions.Count > 0
                            && !string.Equals(mhRt.Instructions[0].InstructionSet, Set, StringComparison.Ordinal)
                            && TryBuildT4GasMhBook(stayUnits, mhTag, out var mhBook, out var mhDesc))
                        {
                            _stayMhSeeded = true;
                            SeedBook(mhTag, mhBook, stayLoop, "T4GAS-MH");
                            Console.WriteLine($"[BLACKROCK-SW-TEAL T4-GAS] frame={stayLoop} 16-T4G SB carrying edge latched @({mhUnit.Pos.X:F3},{mhUnit.Pos.Y:F3}) — macro hatch book seeded: {mhDesc}");
                        }
                    }
                }
                // Completion evidence (same contract as the extractor log):
                // the terminal morph — a SECOND self hatchery observed (the
                // main one is always there). Hoisted OUT of the seeding gate
                // above: measured t4gas7 — nested inside the
                // "!_stayMhSeeded" block the check could never run after the
                // seed flipped the flag (the seed frame is the only frame
                // both conditions hold, before the hatchery can exist).
                if (Settings.BlackrockSwTealT4Gas && Settings.BlackrockSwTealStayDroneFirst && Settings.BlackrockSwTeal13T4Keep
                    && _stayMhSeeded && !_stayMhLogged)
                {
                    var mhHatcheries = stayUnits.Count(u => u != null && u.Alliance == Alliance.Self
                        && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                    if (mhHatcheries >= 2)
                    {
                        _stayMhLogged = true;
                        var mhBuilt = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY
                            && u.BuildProgress < 1f);
                        Console.WriteLine($"[BLACKROCK-SW-TEAL T4-GAS] frame={stayLoop} MACRO HATCHERY observed tag={(mhBuilt != null ? mhBuilt.Tag : 0)} buildProgress={(mhBuilt != null ? mhBuilt.BuildProgress : -1f):F3}");
                    }
                }
                // --brsmh12 (owner spec 2026-12-10 13:07 "Pool13-MH12"): once
                // the pool starts, NO overlord and NO drones (the two morph
                // beats above carry an explicit !Mh12 term). The two
                // remaining Teal workers on TA become the macro hatchery
                // builders — "T1 or T2 will do what T3 did to build the Pool
                // except this is a new building": the FIRST one found mining
                // TA once the bank passes --brsmh12bank (default 100, "First
                // try 100 bank a Teal worker shoots to the side of the
                // Hatchery same as the Pool Builder") gets its champion loop
                // overwritten with the pool-builder run shape aimed at the
                // macro hatchery site — hf-gated burst AT ITS FLIP (the
                // pickup edge, T3's pool-run law), the deposit-circle return
                // (2.75 + --brspoolretd, the very next frame), the queued
                // thru 0.528 past the site ("a Move Thru Point to Avoid
                // Deceleration"), the snap one frame before arrival, then
                // the --brsmh12buildbank gate and the terminal
                // BUILD_HATCHERY (the executor resolves the site live, the
                // t4gas precedent). The other TA worker's book is untouched
                // — it keeps speed mining while the builder travels. The
                // early/late read ("on arrival we see if it is early or late
                // and we try one more or one less mining cycle") comes from
                // the seed line's bank vs the build-issue line's bank.
                if (Settings.BlackrockSwTealMh12 && _stayPoolObserved && !_stayMh12Seeded
                    && stayBank >= Settings.BlackrockSwTealMh12Bank)
                {
                    if (Settings.BlackrockSwTealMh12B1)
                    {
                        // --brsmh12b1 STEP 1 ONLY (owner 2026-12-11 08:51
                        // "do 1, Only 1" + 09:05 "When B1 Flips on f900 give
                        // it a move to 5u North of the Hatchery"): latch B1
                        // CARRYING on its own-mineral pickup edge at/after
                        // --brsmh12b1from; the book is ONE row — the move to
                        // --brsmh12b1aimn (default 5) north off the hatchery
                        // (TryBuildMh12B1Book). No return, no exit leg, no
                        // thru, no Y3 M42 walk — the owner steps through
                        // this in VS before the next leg is added.
                        // THE B1 LABEL IS THE SCREEN LABEL: 7-B1 = W7. The
                        // labeltest final-label registration fix
                        // (TeamLabelRegistrationHelper, owner 09:05 "the
                        // label service better say the same thing as what my
                        // screen says") makes GetTag("B1") return W7's tag.
                        // Measured brs_mh12_b1_run4 with the old canon
                        // (W8="B1"): the latch grabbed W8 — the worker the
                        // screen calls 8-S3 — at 3-SA, while the real 7-B1
                        // (the W7 book mines BA, tgt=4300734465) kept mining
                        // BA. W7 flips BA ~f900 area (owner: "B1 Flips
                        // f900"); the carrying latch + from>=890 catches
                        // whichever pickup edge is live.
                        if (stayLoop >= Settings.BlackrockSwTealMh12B1From)
                        {
                            var b1Tag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("B1") ?? 0;
                            var b1Unit = b1Tag != 0
                                ? stayUnits.FirstOrDefault(u => u != null && u.Tag == b1Tag && u.UnitType == (uint)UnitTypes.ZERG_DRONE)
                                : null;
                            if (b1Unit != null
                                && b1Unit.BuffIds != null && b1Unit.BuffIds.Any(b => b == 271 || b == 272)
                                && Settings.RuntimeWorkers.TryGetValue(b1Tag, out var b1Rt)
                                && b1Rt.Instructions != null && b1Rt.Instructions.Count > 0)
                            {
                                // B1's ACTUAL mineral, from B1's own runtime
                                // book (measured brs_mh12_b1 run 1: B1 mines
                                // 3-SA at (14.00,10.50) and flips f895 — the
                                // owner's "B1 Flips f900" — NOT BA at
                                // (10.00,14.50); the latch must not assume a
                                // label). Take the current row's TargetId
                                // when it is a live mineral within the stand
                                // distance, else scan the book's rows for a
                                // live mineral TargetId B1 is standing at.
                                var b1Hatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                                Unit b1LiveMineral = null;
                                if (b1Hatch != null)
                                {
                                    ulong B1MineralAt(int rowIdx)
                                    {
                                        if (rowIdx < 0 || rowIdx >= b1Rt.Instructions.Count)
                                        {
                                            return 0;
                                        }
                                        var tid = b1Rt.Instructions[rowIdx].TargetId;
                                        if (tid == 0)
                                        {
                                            return 0;
                                        }
                                        var mu = stayUnits.FirstOrDefault(u => u != null && u.Tag == tid && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType));
                                        if (mu == null)
                                        {
                                            return 0;
                                        }
                                        var mdx = mu.Pos.X - b1Unit.Pos.X;
                                        var mdy = mu.Pos.Y - b1Unit.Pos.Y;
                                        return mdx * mdx + mdy * mdy <= 2.5f * 2.5f ? tid : 0;
                                    }
                                    var b1MineralTag = B1MineralAt(b1Rt.CurInstrIdx);
                                    if (b1MineralTag == 0)
                                    {
                                        foreach (var row in b1Rt.Instructions)
                                        {
                                            if (row.TargetId == 0 || row.TargetId == b1MineralTag)
                                            {
                                                continue;
                                            }
                                            var mu = stayUnits.FirstOrDefault(u => u != null && u.Tag == row.TargetId && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType));
                                            if (mu == null)
                                            {
                                                continue;
                                            }
                                            var mdx = mu.Pos.X - b1Unit.Pos.X;
                                            var mdy = mu.Pos.Y - b1Unit.Pos.Y;
                                            if (mdx * mdx + mdy * mdy <= 2.5f * 2.5f)
                                            {
                                                b1MineralTag = row.TargetId;
                                                break;
                                            }
                                        }
                                    }
                                    b1LiveMineral = b1MineralTag != 0 ? stayUnits.FirstOrDefault(u => u != null && u.Tag == b1MineralTag) : null;
                                }
                                if (b1LiveMineral != null && b1Hatch != null)
                                {
                                    {
                                        if (TryBuildMh12B1Book(stayUnits, b1Tag, b1LiveMineral, b1Hatch, stayLoop, out var b1Book, out var b1Desc))
                                        {
                                            _stayMh12Seeded = true;
                                            _stayMh12BuilderTag = b1Tag;
                                            SeedBook(b1Tag, b1Book, stayLoop, "MH12-B1");
                                            Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-B1] frame={stayLoop} bank={stayBank} B1 (tag={b1Tag}) latched carrying at mineral={b1LiveMineral.Tag} @({b1Unit.Pos.X:F3},{b1Unit.Pos.Y:F3}) — step book seeded: {b1Desc}");
                                            // Y3 double SMART on YA (owner
                                            // 2026-12-11 09:26): "On f912
                                            // give Y3 a Smart to YA and
                                            // again f922 give Y3 a Smart on
                                            // YA so that it stays on YA."
                                            // ABSOLUTE frames. The SMART
                                            // parks Y3 as an 1183 waiter on
                                            // YA (transparent for passes);
                                            // the f922 re-issue re-anchors
                                            // it after the engine's ~15f
                                            // waiter re-path (the 12-07
                                            // wander law). YA is resolved
                                            // from Y3's OWN runtime book —
                                            // the same worker-knowledge law
                                            // as B1's mineral (the label
                                            // service's mineral map can hold
                                            // another start's "YA").
                                            var b1Y3Tag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("Y3") ?? 0;
                                            ulong b1YaTag = 0;
                                            if (b1Y3Tag != 0 && Settings.RuntimeWorkers.TryGetValue(b1Y3Tag, out var y3Rt) && y3Rt.Instructions != null)
                                            {
                                                foreach (var y3Row in y3Rt.Instructions)
                                                {
                                                    if (y3Row.TargetId == 0)
                                                    {
                                                        continue;
                                                    }
                                                    var y3Mu = stayUnits.FirstOrDefault(u => u != null && u.Tag == y3Row.TargetId && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType));
                                                    if (y3Mu != null)
                                                    {
                                                        b1YaTag = y3Row.TargetId;
                                                        break;
                                                    }
                                                }
                                            }
                                            if (b1Y3Tag != 0 && b1YaTag != 0)
                                            {
                                                _stayMh12B1Y3SmartFrames.Add(912);
                                                _stayMh12B1Y3SmartFrames.Add(922);
                                                _stayMh12B1Y3SmartTag = b1Y3Tag;
                                                _stayMh12B1Y3SmartTarget = b1YaTag;
                                                Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-B1] frame={stayLoop} Y3 (tag={b1Y3Tag}) YA SMARTs scheduled f912+f922 target={b1YaTag}");
                                            }
                                            else
                                            {
                                                Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-B1] frame={stayLoop} Y3 YA SMARTs NOT scheduled — y3Tag={b1Y3Tag} yaTag={b1YaTag} (B1 STEP1 book seeded regardless)");
                                            }
                                        }
                                        else
                                        {
                                            Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-B1] frame={stayLoop} B1 eligible but book build failed (geometry/site) — retrying next eligible edge");
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else if (Settings.BlackrockSwTealMh12S3)
                    {
                        // --brsmh12s3 (owner spec 2026-12-11 10:23): the
                        // 8-S3 builder-champion test — the step-1 mirror of
                        // the rolled-back B1 test. Latch S3 CARRYING on
                        // its own-mineral pickup edge at/after
                        // --brsmh12s3from (owner "S3 flips on f900"); the
                        // book is ONE row — the move to hatch+
                        // (--brsmh12s3east, default 8) East
                        // (TryBuildMh12S3Book). S3 is the SCREEN label
                        // 8-S3 = W8 — the labeltest registration and the
                        // display map agree (owner 09:05 law). B1 and Y3
                        // keep their pre-B1-test labeltest assignments:
                        // this branch has no B1 latch and no build-level
                        // Y3 SMARTs (those live only in the B1 branch).
                        if (stayLoop >= Settings.BlackrockSwTealMh12S3From)
                        {
                            var s3Tag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("S3") ?? 0;
                            var s3Unit = s3Tag != 0
                                ? stayUnits.FirstOrDefault(u => u != null && u.Tag == s3Tag && u.UnitType == (uint)UnitTypes.ZERG_DRONE)
                                : null;
                            if (s3Unit != null
                                && s3Unit.BuffIds != null && s3Unit.BuffIds.Any(b => b == 271 || b == 272)
                                && Settings.RuntimeWorkers.TryGetValue(s3Tag, out var s3Rt)
                                && s3Rt.Instructions != null && s3Rt.Instructions.Count > 0)
                            {
                                var s3Hatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                                // S3's ACTUAL mineral, from S3's own runtime
                                // book (the worker-knowledge law) — for the
                                // latch log only; the step-1 move doesn't
                                // target it.
                                ulong s3MineralTag = 0;
                                if (s3Hatch != null)
                                {
                                    foreach (var s3Row in s3Rt.Instructions)
                                    {
                                        if (s3Row.TargetId == 0 || s3Row.TargetId == s3MineralTag)
                                        {
                                            continue;
                                        }
                                        var s3Mu = stayUnits.FirstOrDefault(u => u != null && u.Tag == s3Row.TargetId && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType));
                                        if (s3Mu == null)
                                        {
                                            continue;
                                        }
                                        var mdx = s3Mu.Pos.X - s3Unit.Pos.X;
                                        var mdy = s3Mu.Pos.Y - s3Unit.Pos.Y;
                                        if (mdx * mdx + mdy * mdy <= 2.5f * 2.5f)
                                        {
                                            s3MineralTag = s3Row.TargetId;
                                            break;
                                        }
                                    }
                                }
                                if (TryBuildMh12S3Book(stayUnits, s3Tag, s3MineralTag, s3Hatch, out var s3Book, out var s3Desc))
                                {
                                    _stayMh12Seeded = true;
                                    _stayMh12BuilderTag = s3Tag;   // the --brsmh12past phase-B driver keys on this — the S3 champion builds the MH like the B1 champion did
                                    SeedBook(s3Tag, s3Book, stayLoop, "MH12-S3");
                                    Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-S3] frame={stayLoop} bank={stayBank} S3 (tag={s3Tag}) latched carrying at mineral={s3MineralTag} @({s3Unit.Pos.X:F3},{s3Unit.Pos.Y:F3}) — step book seeded: {s3Desc}");
                                }
                                else
                                {
                                    Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-S3] frame={stayLoop} S3 eligible but book build failed — retrying next eligible edge");
                                }
                            }
                        }
                    }
                    else
                    {
                    var mh12StartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                    var mh12Ta = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(mh12StartIndex)?
                        .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                    var mh12Hatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                    foreach (var mh12Label in new[] { "T1", "T2" })
                    {
                        var mh12Tag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag(mh12Label) ?? 0;
                        if (mh12Tag == 0)
                        {
                            continue;
                        }
                        var mh12Unit = stayUnits.FirstOrDefault(u => u != null && u.Tag == mh12Tag && u.UnitType == (uint)UnitTypes.ZERG_DRONE);
                        if (mh12Unit == null)
                        {
                            continue;
                        }
                        // Eligibility: actually MINING TA — a drone, not
                        // carrying, within the champion rim stand of TA's
                        // live position. The retry contract handles the
                        // rest: a worker mid-switch or mid-return fails the
                        // proximity gate this frame and is re-examined the
                        // next (the TrySeed contract).
                        if (mh12Unit.BuffIds != null && mh12Unit.BuffIds.Any(b => b == 271 || b == 272))
                        {
                            continue;
                        }
                        var mh12LiveTa = mh12Ta != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == mh12Ta.UnitTag) : null;
                        if (mh12LiveTa == null)
                        {
                            continue;
                        }
                        var mh12Dx = mh12Unit.Pos.X - mh12LiveTa.Pos.X;
                        var mh12Dy = mh12Unit.Pos.Y - mh12LiveTa.Pos.Y;
                        if (mh12Dx * mh12Dx + mh12Dy * mh12Dy > 1.7f * 1.7f)
                        {
                            continue;
                        }
                        if (!Settings.RuntimeWorkers.TryGetValue(mh12Tag, out var mh12Rt)
                            || mh12Rt.Instructions == null || mh12Rt.Instructions.Count == 0)
                        {
                            continue;
                        }
                        if (!TryBuildMh12Book(stayUnits, mh12Tag, mh12Ta, mh12Hatch, out var mh12Book, out var mh12Desc))
                        {
                            continue;
                        }
                        _stayMh12Seeded = true;
                        _stayMh12BuilderTag = mh12Tag;
                        SeedBook(mh12Tag, mh12Book, stayLoop, "MH12");
                        Console.WriteLine($"[BLACKROCK-SW-TEAL MH12] frame={stayLoop} bank={stayBank} {mh12Label} (tag={mh12Tag}) latched mining TA @({mh12Unit.Pos.X:F3},{mh12Unit.Pos.Y:F3}) — macro hatchery builder book seeded: {mh12Desc}");
                        break;
                    }
                    }
                }
                // --brsmh12b1: the scheduled build-level Y3->YA SMARTs (owner
                // 2026-12-11 09:26 "On f912 give Y3 a Smart to YA and again
                // f922 give Y3 a Smart on YA so that it stays on YA"). Each
                // pending frame fires exactly once when stayLoop reaches it
                // (absolute frames; if the B1 seed lands past one, it fires
                // on the next pass — the log shows the scheduled frame).
                while (_stayMh12B1Y3SmartFrames.Count > 0 && stayLoop >= _stayMh12B1Y3SmartFrames[0])
                {
                    var y3SmartFrame = _stayMh12B1Y3SmartFrames[0];
                    _stayMh12B1Y3SmartFrames.RemoveAt(0);
                    if (_stayMh12B1Y3SmartTag != 0 && _stayMh12B1Y3SmartTarget != 0)
                    {
                        morphActions.Add(new SC2APIProtocol.Action
                        {
                            ActionRaw = new ActionRaw
                            {
                                UnitCommand = new ActionRawUnitCommand
                                {
                                    AbilityId = (int)Abilities.SMART,
                                    UnitTags = { _stayMh12B1Y3SmartTag },
                                    TargetUnitTag = _stayMh12B1Y3SmartTarget,
                                },
                            },
                        });
                        Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-B1] frame={stayLoop} Y3 (tag={_stayMh12B1Y3SmartTag}) YA SMART ISSUED (scheduled f{y3SmartFrame})");
                    }
                }
                // MH12 completion evidence (the t4gas completion block's
                // shape): the second self hatchery observed — the main one
                // is always there.
                if (Settings.BlackrockSwTealMh12 && _stayMh12Seeded && !_stayMh12Logged)
                {
                    var mh12Hatcheries = stayUnits.Count(u => u != null && u.Alliance == Alliance.Self
                        && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
                    if (mh12Hatcheries >= 2)
                    {
                        _stayMh12Logged = true;
                        var mh12Built = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY
                            && u.BuildProgress < 1f);
                        Console.WriteLine($"[BLACKROCK-SW-TEAL MH12] frame={stayLoop} MACRO HATCHERY observed tag={(mh12Built != null ? mh12Built.Tag : 0)} buildProgress={(mh12Built != null ? mh12Built.BuildProgress : -1f):F3} builder={_stayMh12BuilderTag}");
                    }
                }
                // --brss2ta (owner spec 2026-12-10 17:45): S2 replaces the Teal
                // builder on TA. Seeded alongside the MH12 builder book (same
                // bank gate, builder already latched) — S2's champion SB loop
                // is overwritten with the transfer book. Eligibility: S2 is a
                // live drone, CARRYING, within 2.5u of SB — i.e. the SB pickup
                // edge itself ("S2 flips on SB", the owner's trigger verbatim).
                // The carrying latch is the whole design (measured 2026-12-10,
                // brs_pool13_mh12_s2ta_bank220 + the fix1 trace): the previous
                // mid-return latch caught S2 EMPTY — the trace shows its SB
                // load was deposited BEFORE f830, its row-0 SB re-trip never
                // engaged, the M42 walk fired empty, and the RequireCargo
                // return row held (the brs_pool388c law) — an 878-frame
                // runaway to M42 (f903->f1819). A raw gather order keeps the
                // cargo (fix1: the buff stayed on f908->f2619 through the
                // whole M42 leg), so a pickup-edge seed guarantees the walk
                // starts carrying and the east-gate return fires. The retry
                // contract: a mistimed seed fails the window and re-examines
                // next frame (S2 re-enters the window every ~119f cycle at
                // its SB flip).
                if (Settings.BlackrockSwTealMh12 && Settings.BlackrockSwTealS2Ta
                    && _stayMh12Seeded && !_stayS2TaSeeded)
                {
                    var s2TaTag = BabySharkAI.Instance?.MiningManager?.WorkerLabelService?.GetTag("S2") ?? 0;
                    var s2TaUnit = s2TaTag != 0
                        ? stayUnits.FirstOrDefault(u => u != null && u.Tag == s2TaTag && u.UnitType == (uint)UnitTypes.ZERG_DRONE)
                        : null;
                    if (s2TaUnit != null
                        && s2TaUnit.BuffIds != null && s2TaUnit.BuffIds.Any(b => b == 271 || b == 272))
                    {
                        var s2TaStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                        var s2TaSb = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(s2TaStartIndex)?
                            .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                        var s2TaLiveSb = s2TaSb != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == s2TaSb.UnitTag) : null;
                        if (s2TaLiveSb != null)
                        {
                            var s2Dx = s2TaUnit.Pos.X - s2TaLiveSb.Pos.X;
                            var s2Dy = s2TaUnit.Pos.Y - s2TaLiveSb.Pos.Y;
                            var s2DistSq = s2Dx * s2Dx + s2Dy * s2Dy;
                            if (s2DistSq <= 2.5f * 2.5f
                                && TryBuildS2TaBook(stayUnits, s2TaTag, s2TaSb, out var s2TaBook, out var s2TaDesc))
                            {
                                _stayS2TaSeeded = true;
                                SeedBook(s2TaTag, s2TaBook, stayLoop, "S2TA");
                                Console.WriteLine($"[BLACKROCK-SW-TEAL S2TA] frame={stayLoop} bank={stayBank} S2 (tag={s2TaTag}) latched ON THE SB PICKUP EDGE carrying @({s2TaUnit.Pos.X:F3},{s2TaUnit.Pos.Y:F3}) — TA transfer book seeded: {s2TaDesc}");
                            }
                        }
                    }
                }
                // --brss2ta production ladder (owner spec 17:45 "Once the
                // Hatchery starts, add a drone at 50 followed by an Overlord.
                // after the Overlord started we want drones until the pool
                // starts and Zerglings after."). The drone/overlord morphs are
                // larva-addressed (the f0-morph law: the game morphs its own
                // pick regardless of the addressee). Egg latches observe the
                // first self egg that isn't an already-latched one (in MH12
                // mode no other morphs are in flight — the 13-T4 egg hatched
                // long ago). The zergling beat re-arms only after the bank
                // dips below 50, so a supply-capped fizzle (no spend) can't
                // spam a TRAIN every frame. In the champion the pool is long
                // built, so "drones until the pool starts" is vacuous and the
                // ladder reduces to drone -> overlord -> zerglings; the
                // until-pool drone branch exists for later-pool variants.
                if (Settings.BlackrockSwTealMh12 && Settings.BlackrockSwTealS2Ta && _stayMh12Logged)
                {
                    if (!_stayMhDroneIssued && stayBank >= 50)
                    {
                        var mhLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                        if (mhLarvae.Count > 0)
                        {
                            _stayMhDroneIssued = true;
                            var mhAddressed = mhLarvae.OrderByDescending(u => u.Tag).First();
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} larvae=[{string.Join(", ", mhLarvae.Select(u => $"{u.Tag}@({u.Pos.X:F3},{u.Pos.Y:F3})"))}] -> TRAIN_DRONE post-MH drone addressed-to tag={mhAddressed.Tag} (the GAME selects)");
                            morphActions.Add(new SC2APIProtocol.Action
                            {
                                ActionRaw = new ActionRaw
                                {
                                    UnitCommand = new ActionRawUnitCommand
                                    {
                                        AbilityId = (int)Abilities.TRAIN_DRONE,
                                        UnitTags = { mhAddressed.Tag },
                                    },
                                },
                            });
                        }
                    }
                    if (_stayMhDroneIssued && _stayMhDroneEggTag == 0)
                    {
                        var mhDroneEgg = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG);
                        if (mhDroneEgg != null)
                        {
                            _stayMhDroneEggTag = mhDroneEgg.Tag;
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} post-MH drone egg observed tag={mhDroneEgg.Tag} @({mhDroneEgg.Pos.X:F3},{mhDroneEgg.Pos.Y:F3})");
                        }
                    }
                    if (_stayMhDroneEggTag != 0 && !_stayMhOverlordIssued && stayBank >= 100)
                    {
                        var ovLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                        if (ovLarvae.Count > 0)
                        {
                            _stayMhOverlordIssued = true;
                            var ovAddressed = ovLarvae.OrderByDescending(u => u.Tag).First();
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} -> TRAIN_OVERLORD post-MH addressed-to tag={ovAddressed.Tag} (the GAME selects)");
                            morphActions.Add(new SC2APIProtocol.Action
                            {
                                ActionRaw = new ActionRaw
                                {
                                    UnitCommand = new ActionRawUnitCommand
                                    {
                                        AbilityId = (int)Abilities.TRAIN_OVERLORD,
                                        UnitTags = { ovAddressed.Tag },
                                    },
                                },
                            });
                        }
                    }
                    if (_stayMhOverlordIssued && _stayMhOverlordEggTag == 0)
                    {
                        var ovEgg = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_EGG && u.Tag != _stayMhDroneEggTag);
                        if (ovEgg != null)
                        {
                            _stayMhOverlordEggTag = ovEgg.Tag;
                            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} post-MH overlord egg observed tag={ovEgg.Tag} @({ovEgg.Pos.X:F3},{ovEgg.Pos.Y:F3})");
                        }
                    }
                    if (_stayMhOverlordEggTag != 0)
                    {
                        if (!_stayPoolObserved)
                        {
                            // drones until the pool starts (vacuous in the
                            // champion — the pool is long built)
                            if (stayBank >= 50)
                            {
                                var dLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                                if (dLarvae.Count > 0)
                                {
                                    var dAddressed = dLarvae.OrderByDescending(u => u.Tag).First();
                                    Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} -> TRAIN_DRONE until-pool drone addressed-to tag={dAddressed.Tag}");
                                    morphActions.Add(new SC2APIProtocol.Action
                                    {
                                        ActionRaw = new ActionRaw
                                        {
                                            UnitCommand = new ActionRawUnitCommand
                                            {
                                                AbilityId = (int)Abilities.TRAIN_DRONE,
                                                UnitTags = { dAddressed.Tag },
                                            },
                                        },
                                    });
                                }
                            }
                        }
                        else if (_stayZerglingRearm)
                        {
                            if (stayBank < 50)
                            {
                                _stayZerglingRearm = true; // stays armed through the dip
                            }
                            else
                            {
                                var zLarvae = stayUnits.Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA).ToList();
                                if (zLarvae.Count > 0)
                                {
                                    _stayZerglingRearm = false; // re-arm when the bank dips below 50 (a spent morph drops it; a fizzle leaves it, no spam)
                                    var zAddressed = zLarvae.OrderByDescending(u => u.Tag).First();
                                    Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={stayLoop} bank={stayBank} -> TRAIN_ZERGLING addressed-to tag={zAddressed.Tag}");
                                    morphActions.Add(new SC2APIProtocol.Action
                                    {
                                        ActionRaw = new ActionRaw
                                        {
                                            UnitCommand = new ActionRawUnitCommand
                                            {
                                                AbilityId = (int)Abilities.TRAIN_ZERGLING,
                                                UnitTags = { zAddressed.Tag },
                                            },
                                        },
                                    });
                                }
                            }
                        }
                        else if (stayBank < 50)
                        {
                            _stayZerglingRearm = true;
                        }
                    }
                }
                // --brsmh12past phase B (owner spec 2026-12-10 15:25 "One
                // frame before issue a move to the coordinate, then a build
                // next frame"): the run book terminated at the deep thru,
                // so the builder passes the site at full cruise (measured
                // brs_pool13_mh12_thru3x: 0.176 held through (32.5,22.5)).
                // Each frame, the frame the builder's live distance to the
                // site drops to ONE FRAME OF TRAVEL (dist <= spd) while
                // approaching, overwrite the book with MOVE to the site
                // (q=false — interrupts the thru order mid-flight; the
                // target sits ~0.17u ahead, so no braking happens) and the
                // bank-gated queued BUILD behind it — the move fires the
                // frame before the pass, the build chains the frame the
                // worker lands. Eligibility guards: not carrying (the
                // burst leg is cargo-bearing — the site is far from its
                // line, but the guard costs nothing), moving at cruise, and
                // the site is strictly ahead (dot product) so the gate can
                // never fire while the worker drifts back to the hatchery.
                // ORDER MATTERS: this block runs BEFORE the SPD telemetry
                // block below — that block overwrites the shared last-pos
                // fields each frame, which would make frameDelta 0 here
                // forever (measured brs_pool13_mh12_past_bank220/100: the
                // driver never fired). The driver keeps its OWN prev-pos
                // fields.
                if (Settings.BlackrockSwTealMh12 && Settings.BlackrockSwTealMh12Past
                    && _stayMh12Seeded && !_stayMh12PastSnapped && !_stayMh12Logged
                    && _stayMh12BuilderTag != 0)
                {
                    var pastUnit = stayUnits.FirstOrDefault(u => u != null && u.Tag == _stayMh12BuilderTag);
                    if (pastUnit != null
                        && (pastUnit.BuffIds == null || !pastUnit.BuffIds.Any(b => b == 271 || b == 272)))
                    {
                        var pastStartIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
                        var pastSite = ResolveMh12Site(pastStartIndex);
                        if (pastSite != null && _stayMh12PrevPosFrame >= 0 && stayLoop > _stayMh12PrevPosFrame)
                        {
                            var pastFrameDelta = stayLoop - _stayMh12PrevPosFrame;
                            var pastVx = (double)(pastUnit.Pos.X - _stayMh12PrevPosX) / pastFrameDelta;
                            var pastVy = (double)(pastUnit.Pos.Y - _stayMh12PrevPosY) / pastFrameDelta;
                            var pastSpd = Math.Sqrt(pastVx * pastVx + pastVy * pastVy);
                            var pastDx = (double)(pastSite.X - pastUnit.Pos.X);
                            var pastDy = (double)(pastSite.Y - pastUnit.Pos.Y);
                            // Along/perp decomposition of the site vector on
                            // the velocity line (measured brs_pool13_mh12_
                            // past2: the worker's deposit->thru line passes
                            // 0.25u OFF the site center, so the raw
                            // point-distance gate (0.255 minimum) never
                            // dropped under spd*1.25+0.02 = 0.24 — the
                            // driver missed by 0.015). The gate is the
                            // ALONG-TRACK distance to the closest approach
                            // (one frame of travel) with a perpendicular
                            // corridor guard so it only fires on the final
                            // run-in, never during the burst/return legs.
                            var pastPerp = Math.Abs(pastDx * pastVy - pastDy * pastVx) / pastSpd;
                            var pastAlong = (pastVx * pastDx + pastVy * pastDy) / pastSpd;
                            // (measured brs_pool13_mh12_past4_t2_bank220: at
                            // thru depth 2.0 the run line sits 0.314u off the
                            // site — the leg start is the worker's actual
                            // deposit landing, not the G point the thru is
                            // aimed from, so deeper thrus rotate the line —
                            // 0.3 never fires and the book stalls, worker
                            // idle from f1025. Corridor widened to 0.35: only
                            // the run leg passes within 0.35u of the site —
                            // the burst target is 13u west, the return leg
                            // heads back to the hatchery — so the along/speed
                            // gates still restrict the fire to the run-in).
                            if (pastSpd > 0.1 && pastAlong > 0 && pastPerp <= 0.35 && pastAlong <= pastSpd * 1.25 + 0.02)
                            {
                                _stayMh12PastSnapped = true;
                                var pastBook = new List<WorkerInstruction>();
                                var pastMove = MoveRow(pastSite.X, pastSite.Y, -1);
                                pastMove.PositionTolerance = 0.25f;
                                // NoCondition: measured brs_pool13_mh12_past3_bank220
                                // f1006 — a condition-gated Move row is position-gated,
                                // and the worker's closest approach to the site was
                                // 0.255u vs tol 0.25 (missed by 0.005), so the row
                                // never passed and the worker ran out its old thru
                                // order to a stop (DRONE NO ORDERS f1022, book row 0
                                // current, never issued). Choreography move rows pass
                                // every gate (executor NoCondition rule).
                                pastMove.NoCondition = true;
                                pastBook.Add(pastMove);              // [0] the one-frame-before move (interrupts the thru at cruise)
                                pastBook.Add(new WorkerInstruction // [1] the build bank gate
                                {
                                    InstructionSet = Set,
                                    Command = WorkerInstructionCommand.Wait,
                                    RequireMinerals = Settings.BlackrockSwTealMh12BuildBank,
                                });
                                pastBook.Add(new WorkerInstruction // [2] the build — queued behind the move (the cascade law)
                                {
                                    InstructionSet = Set,
                                    Command = WorkerInstructionCommand.BuildHatchery,
                                    Point = WorkerInstructionPoint.MacroHatcherySite,
                                    NoCondition = true,
                                    Queue = true,
                                });
                                SeedBook(_stayMh12BuilderTag, pastBook, stayLoop, "MH12-PAST");
                                Console.WriteLine($"[BLACKROCK-SW-TEAL MH12-PAST] frame={stayLoop} builder={_stayMh12BuilderTag} pos=({pastUnit.Pos.X:F3},{pastUnit.Pos.Y:F3}) along={pastAlong:F3} perp={pastPerp:F3} spd={pastSpd:F3} — one-frame-before MOVE to ({pastSite.X:F2},{pastSite.Y:F2}) seeded, BUILD chained");
                            }
                        }
                        if (!_stayMh12PastSnapped)
                        {
                            _stayMh12PrevPosFrame = stayLoop;
                            _stayMh12PrevPosX = pastUnit.Pos.X;
                            _stayMh12PrevPosY = pastUnit.Pos.Y;
                        }
                    }
                }
                // MH12 per-frame speed telemetry (owner question 2026-12-10
                // 15:03 "is there deceleration"): the TELEMETRY76 stream
                // stops at f800, before the run legs — log the builder's
                // per-frame displacement from the seed to the build so the
                // burst/thru/snap legs can be checked for speed taper
                // (cruise ≈ 0.176 u/f for a drone at Faster).
                if (Settings.BlackrockSwTealMh12 && _stayMh12Seeded && !_stayMh12Logged
                    && _stayMh12BuilderTag != 0)
                {
                    var spdUnit = stayUnits.FirstOrDefault(u => u != null && u.Tag == _stayMh12BuilderTag);
                    if (spdUnit != null)
                    {
                        if (_stayMh12LastPosFrame >= 0 && stayLoop > _stayMh12LastPosFrame)
                        {
                            var spdDx = (double)spdUnit.Pos.X - _stayMh12LastPosX;
                            var spdDy = (double)spdUnit.Pos.Y - _stayMh12LastPosY;
                            var spdDist = Math.Sqrt(spdDx * spdDx + spdDy * spdDy) / (stayLoop - _stayMh12LastPosFrame);
                            Console.WriteLine($"[MH12 SPD] frame={stayLoop} pos=({spdUnit.Pos.X:F3},{spdUnit.Pos.Y:F3}) spd={spdDist:F3}");
                        }
                        _stayMh12LastPosFrame = stayLoop;
                        _stayMh12LastPosX = spdUnit.Pos.X;
                        _stayMh12LastPosY = spdUnit.Pos.Y;
                    }
                }
            }
            if (rallyAction != null)
            {
                morphActions.Add(rallyAction);
            }
            return morphActions.Count > 0 ? morphActions : Array.Empty<SC2APIProtocol.Action>();
        }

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

            var ta = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var bb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "BB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var ba = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "BA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // T2 corridor endpoints (owner spec 2026-11-30 15:56): "a point
            // between TB and SA" — resolved live, never hardcoded.
            var tb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var sa = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // --brss2sb (owner spec 2026-12-04 14:15): S2's straight-to
            // mineral.
            var sb = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // --brst2walk=LABEL (owner spec 2026-12-04 17:00 "Change the
            // Mineral Walk of T2 to BB"): T2's f0 mineral-walk target by
            // main-line label. Default BA preserves the champion opener.
            var t2WalkMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, Settings.BlackrockSwTealT2WalkMineral, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // Walk-mineral sweep (owner spec 2026-11-30 15:33): T1's mineral
            // walk targets SA/SB/BB/BA/YB/YA (--brswalk=XX) — "T1 finding
            // different angles" against T3's hatchery hug.
            var walkMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, Settings.BlackrockSwTealWalkMineral, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // --brs13pool (owner spec 2026-12-02 13:22): W4's f0 mineral-walk
            // target — "BA,YB, or YA for the best angle" (--brsw4walk=XX,
            // default YA).
            var w4WalkMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, Settings.BlackrockSwTealW4WalkMineral, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            if (ta == null || bb == null || ba == null || tb == null || sa == null || walkMineral == null || t2WalkMineral == null
                || (Settings.BlackrockSwTeal13Pool && w4WalkMineral == null)
                || (Settings.BlackrockSwTealS2Sb && sb == null))
            {
                LogPending($"minerals not resolved yet (TA={(ta == null ? "missing" : "ok")} BB={(bb == null ? "missing" : "ok")} BA={(ba == null ? "missing" : "ok")} TB={(tb == null ? "missing" : "ok")} SA={(sa == null ? "missing" : "ok")} walk[{Settings.BlackrockSwTealWalkMineral}]={(walkMineral == null ? "missing" : "ok")} w4walk[{Settings.BlackrockSwTealW4WalkMineral}]={(w4WalkMineral == null ? "missing" : "ok")})");
                return;
            }

            // --brs13t4: the seed needs the 13-T4 egg's tag + position
            // (W4's cycle-1 bump leg targets the egg itself). The morph
            // block runs earlier in OnFrame, so the tag lands the same
            // frame larvae appear; until then pend — no fallback target,
            // the egg IS the target.
            if (Settings.BlackrockSwTeal13T4 && _t4Tag == 0)
            {
                LogPending("13-T4 egg not recorded yet (morph not issued)");
                return;
            }

            // --brsw4farwalk=LABEL (owner spec 2026-12-02 16:01 "Start S1 on a
            // mineral Walk to M42-E12 ... we should be able to grab an ID off
            // that mineral to Mineral Walk S1 for 5 frames then change to a
            // move thru SA on frame 6"; 16:39 "an ID of NE TA which you could
            // also use" — any InitialMapData expansion label resolves the same
            // way): the far mineral is NOT in the main line. Its label ->
            // position comes from mapData.ExpansionMineralLabels (key "X,Y,Z"
            // F2-formatted), its tag is the LIVE Neutral unit at that position
            // in the raw observation — far-mineral tags are per-game ephemeral
            // (measured at (85.0,124.5): 8991801345 in blackrock_seedprobe1 vs
            // 8984920065 in brs_13morph2), so nothing is hardcoded. The raw
            // observation carries every map mineral from f0; InitialMapData's
            // Visible-only discovery is why the dat never recorded far tags.
            var w4FarWalk = !string.IsNullOrWhiteSpace(Settings.BlackrockSwTealW4FarWalkLabel)
                && ((Settings.BlackrockSwTeal13Pool && Settings.BlackrockSwTeal13PoolMorph)
                    || Settings.BlackrockSwTeal13T4);
            OrderedMineral w4FarMineral = null;
            if (w4FarWalk)
            {
                var farLabel = Settings.BlackrockSwTealW4FarWalkLabel.Trim();
                var farEntry = (mapData.ExpansionMineralLabels ?? new Dictionary<string, string>())
                    .FirstOrDefault(kvp => string.Equals(kvp.Value, farLabel, StringComparison.OrdinalIgnoreCase));
                var farParts = farEntry.Key?.Split(',');
                float farX = 0, farY = 0, farZ = 0;
                var farPosOk = farParts != null && farParts.Length == 3
                    && float.TryParse(farParts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out farX)
                    && float.TryParse(farParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out farY)
                    && float.TryParse(farParts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out farZ);
                var farUnit = !farPosOk ? null : observation.Observation.RawData.Units
                    .Where(u => u != null && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType) && u.Tag != 0
                        && Math.Abs(u.Pos.X - farX) <= 0.5f && Math.Abs(u.Pos.Y - farY) <= 0.5f)
                    .OrderBy(u => (u.Pos.X - farX) * (u.Pos.X - farX) + (u.Pos.Y - farY) * (u.Pos.Y - farY))
                    .FirstOrDefault();
                if (farUnit == null)
                {
                    if (Settings.BlackrockSwTealFarProbe && !_farProbeLogged)
                    {
                        _farProbeLogged = true;
                        var allMin = observation.Observation.RawData.Units
                            .Where(u => u != null && u.Alliance == Alliance.Neutral && IsMineralFieldType(u.UnitType) && u.Tag != 0)
                            .ToList();
                        var nearest = allMin.OrderBy(u => (u.Pos.X - farX) * (u.Pos.X - farX) + (u.Pos.Y - farY) * (u.Pos.Y - farY)).FirstOrDefault();
                        Console.WriteLine($"[FAR-PROBE] neutral minerals in raw units={allMin.Count} rawTotal={observation.Observation.RawData.Units.Count} label=({farX:F2},{farY:F2}) nearest={(nearest == null ? "none" : $"tag={nearest.Tag} @({nearest.Pos.X:F2},{nearest.Pos.Y:F2}) d={Math.Sqrt((nearest.Pos.X - farX) * (nearest.Pos.X - farX) + (nearest.Pos.Y - farY) * (nearest.Pos.Y - farY)):F2}")} sample=[{string.Join(", ", allMin.Take(4).Select(u => $"({u.Pos.X:F0},{u.Pos.Y:F0})"))}]");
                    }
                    LogPending($"far walk mineral [{farLabel}] not resolved yet (label->pos={(farPosOk ? $"({farX:F2},{farY:F2})" : "missing")} liveTag=missing)");
                    return;
                }
                // Harvest/SmHarvest stand points ride the hatchery line —
                // filled in once the hatchery resolves below.
                w4FarMineral = new OrderedMineral
                {
                    FinalLabel = farLabel,
                    Label = farLabel,
                    UnitTag = farUnit.Tag,
                    Position = new Vector2Dto(farX, farY, farZ),
                };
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

            // The far mineral's stand geometry: same rim canon as the main
            // line (0.75 rim stand toward the hatchery; SmHarvest 1u inward;
            // the return points sit on the hatchery's 2.75 rim — never used
            // by any W4 row). Walk-gather rows resolve Harvest/SmHarvest
            // from the worker's OWN MiningTargets by TargetId (the
            // pjitstay7 tp=null lesson), so these must be real points.
            if (w4FarMineral != null)
            {
                var fwx = (double)(hatchery.Position.X - w4FarMineral.Position.X);
                var fwy = (double)(hatchery.Position.Y - w4FarMineral.Position.Y);
                var fwLen = Math.Sqrt(fwx * fwx + fwy * fwy);
                if (fwLen < 1e-6)
                {
                    LogPending($"far walk mineral [{w4FarMineral.FinalLabel}] coincides with the hatchery");
                    return;
                }
                fwx /= fwLen;
                fwy /= fwLen;
                w4FarMineral.HarvestPoint = new Vector2Dto((float)(w4FarMineral.Position.X + 0.75 * fwx), (float)(w4FarMineral.Position.Y + 0.75 * fwy), w4FarMineral.Position.Z);
                w4FarMineral.SmHarvestPoint = new Vector2Dto((float)(w4FarMineral.Position.X + 1.75 * fwx), (float)(w4FarMineral.Position.Y + 1.75 * fwy), w4FarMineral.Position.Z);
                w4FarMineral.ReturnPoint = new Vector2Dto((float)(hatchery.Position.X + 2.75 * -fwx), (float)(hatchery.Position.Y + 2.75 * -fwy), hatchery.Position.Z);
                w4FarMineral.SmReturnPoint = new Vector2Dto((float)(hatchery.Position.X + 1.0 * -fwx), (float)(hatchery.Position.Y + 1.0 * -fwy), hatchery.Position.Z);
            }

            // Live frame-0 position for the squad park target (keys off W12's
            // live start).
            if (!snapshot.SelfUnits.TryGetValue(w12.UnitTag, out var w12Unit) || w12Unit.Position == null)
            {
                LogPending("W12 live position not observed yet");
                return;
            }

            var relativeFrame = Settings.GetRelativeFrame(frame);

            // Walk-gather rows resolve their Harvest point from the worker's OWN
            // MiningTargets by TargetId (the pjitstay7 tp=null lesson): give W2
            // {walk, TA} and W1 {BA} so both walk rows and the f15 audit resolve.
            // Re-role 2026-12-03 18:23: the T1 book rides W3, the T2 book
            // rides W2, the T3 books ride W1 — targets follow the books.
            RewriteTargets(assigned, w3.UnitTag, hatchTag, new[] { walkMineral, ta });
            // --brstbeggwalk=LABEL (owner spec 2026-12-03 20:30): the
            // egg-burst walk's target — resolved by label from the same
            // mineral list as the opener walk (must also join W2's target
            // list: walk-gather rows resolve Harvest from the worker's OWN
            // MiningTargets — the pjitstay7 tp=null lesson).
            var eggWalkMineral = tb;
            if (Settings.BlackrockSwTealTbEggBurstWalk != null)
            {
                eggWalkMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, Settings.BlackrockSwTealTbEggBurstWalk, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                if (eggWalkMineral == null)
                {
                    LogPending($"egg-burst walk mineral [{Settings.BlackrockSwTealTbEggBurstWalk}] not resolved yet");
                    return;
                }
            }
            // TB joins the target list when the smart probe references it
            // (Harvest-point resolution must find the row's TargetId).
            // Same target set as before, plus the far NE-walk mineral when
            // --brstbeggne is on (walk-gather rows resolve Harvest from the
            // worker's OWN MiningTargets - the pjitstay7 tp=null lesson).
            var w2Targets = new List<OrderedMineral> { t2WalkMineral };
            if (Settings.BlackrockSwTealTbSmartFrame >= 0)
            {
                w2Targets.Add(tb);
            }
            if (eggWalkMineral.UnitTag != tb.UnitTag)
            {
                w2Targets.Add(eggWalkMineral);
            }
            if (Settings.BlackrockSwTealTbEggBurstNe
                && w4FarMineral != null
                && w4FarMineral.UnitTag != eggWalkMineral.UnitTag
                && w4FarMineral.UnitTag != tb.UnitTag)
            {
                w2Targets.Add(w4FarMineral);
            }
            if (Settings.BlackrockSwTealT2Rotate && w2Targets.All(m => m.UnitTag != sa.UnitTag))
            {
                w2Targets.Add(sa); // rotation tail SMARTs resolve SA from W2's OWN MiningTargets (pjitstay7 tp=null lesson)
            }
            if (Settings.BlackrockSwTealPool388Stay && w2Targets.All(m => m.UnitTag != ta.UnitTag))
            {
                // --brspool388stay: the TB/TA switch tail's TA return row
                // resolves TA's ReturnPoint from W2's OWN MiningTargets
                // (same pjitstay7 lesson — measured brs_pool388_stay4: the
                // TA return held forever, T2 parked at the rim orderless).
                w2Targets.Add(ta);
            }
            RewriteTargets(assigned, w2.UnitTag, hatchTag, w2Targets.ToArray());

            var flipDesc = "off";
            string flipTaRpDesc = null, flipTaThruDesc = null, flipTbStandDesc = null, flipTbRpDesc = null;

            // W1 = T2 (owner spec 2026-11-30 18:58 — "the correct T2"; the
            // corridor role rides W1, not W4): f0 mineral walk to BA
            // (owner spec 19:07: "Frame 0 Mineral Walk 1-T2 to BA" — the
            // walk carries W1 west along the south side instead of the
            // unreachable hug stack); then on the swept frame (--brst2=N,
            // default 11) MOVE to the TB-SA midpoint — "get the correct T2
            // to TB asap"; suicide f80.
            // --brst2t=T (owner spec 2026-11-30 19:21): slide the corridor
            // target from the TB-SA midpoint (T=0) toward TA's center (T=1)
            // to find how close to the mineral/hatchery center line the
            // corridor can pass and still clear TA.
            var t2X = (tb.Position.X + sa.Position.X) / 2f;
            var t2Y = (tb.Position.Y + sa.Position.Y) / 2f;
            var t2T = (float)Settings.BlackrockSwTealT2CorridorT;
            if (t2T != 0f)
            {
                t2X += (ta.Position.X - t2X) * t2T;
                t2Y += (ta.Position.Y - t2Y) * t2T;
            }
            var t2CorridorX = t2X;
            var t2CorridorY = t2Y;
            // --brsloop (owner report 2026-12-01 15:00: "T1 has flip and is
            // not being given a move command, T2 flips a few frames later and
            // also is not being given a move command"): the one-shot book is
            // consumed after cycle 1, so cycles 2+ ran on the engine's
            // auto-loop with no flip move. Loop mode replaces the one-shot
            // flip/return/chain tail with a Jump-looped steady cycle
            // (hf-gated queued flip move -> distance return -> queued chain
            // move-thru -> gated gather -> jump back to the hf Wait) so EVERY
            // flip gets the flip move. Requires the smart + distance-return +
            // chain legs to be configured; a miner in loop mode drops the
            // suicide/attack tail (W3 + the park squad still end the game).
            var t2Loop = Settings.BlackrockSwTealLoop
                && Settings.BlackrockSwTealFlip
                && Settings.BlackrockSwTealTbSmartFrame >= 0
                && Settings.BlackrockSwTealReturnDist >= 0
                && Settings.BlackrockSwTealTbChain;
            var t1Loop = Settings.BlackrockSwTealLoop
                && Settings.BlackrockSwTealFlip
                && Settings.BlackrockSwTealTaSmartFrame >= 0
                && Settings.BlackrockSwTealTaSmartFlipFrame >= 0
                && Settings.BlackrockSwTealReturnDist >= 0
                && Settings.BlackrockSwTealTaChain;
            // T3 partner mode (owner spec 2026-12-01 16:58 "Then it acts the
            // same way as T1"): rides T1's loop legs on TA, so it requires
            // exactly T1's loop configuration.
            var t3Partner = Settings.BlackrockSwTealT3 && t1Loop;
            // --brspool (owner spec 2026-12-01 18:49, line corrected 2026-12-02
            // 02:47): Spawning Pool telemetry exercise. G = the hatchery
            // footprint EXIT point on the hatchery->pool line — "the point
            // that touches that circle that is the shortest distance to the
            // Spawning pool". T1's target line aims THRU G and runs past the
            // hatchery ("T1's line should be as close to the Hatchery foot
            // print as possible. If T1 starts to drag around the face of the
            // Hatchery then the line is too close"). T1 MINES at the yellow
            // point — the TA rim contact on the TA->G line ("T1 should be
            // mining on the line that it wants to burst away on"), so the
            // cycle-1 chain move-thru aims along the line instead of the
            // -30deg loop champion. T3 pins at the orange point — an interior
            // grind target on the same line ("move to the Orange circle to
            // pin against the mineral in the line that T1 would like to Burst
            // away on"). Cycle 2: the burst move-thru QUEUED behind the
            // gather to B = the line 2.5u past G (unreachable by design so
            // the move never decelerates; the distance return interrupts it
            // mid-flight, executor distance-row interrupt law), the distance
            // return gated on the LITERAL G at --brspoolretd so the deposit
            // lands "the very next frame" (owner: "The smart on the Hatchery
            // takes 8 to 10 frames to return cargo, and this should happen
            // the very next frame"), the queued thru move 0.528 past the
            // pool, and the snap move to the pool one frame before arrival.
            // The book ends at the pool — T1 holds there (telemetry only; no
            // BUILD row). Requires the flip + TA smart + distance-return +
            // TA chain legs (the cycle-1 steady legs).
            // --brspool3 (owner spec 2026-12-02 04:36) shares this geometry
            // with the roles swapped: T3 builds the pool, T1 pins.
            // --brspool340 (owner spec 2026-12-02 10:57) shares it too:
            // T1 builds at its third flip, T3 pins with cargo.
            var poolTest = (Settings.BlackrockSwTealPool || Settings.BlackrockSwTealPoolT3 || Settings.BlackrockSwTealPool340 || Settings.BlackrockSwTealPool388)
                && Settings.BlackrockSwTealFlip
                && Settings.BlackrockSwTealTaSmartFrame >= 0
                && Settings.BlackrockSwTealReturnDist >= 0
                && Settings.BlackrockSwTealTaChain;
            float poolPx = 0, poolPy = 0, poolGx = 0, poolGy = 0, poolBx = 0, poolBy = 0, poolThruX = 0, poolThruY = 0, poolOx = 0, poolOy = 0, poolLdX = 0, poolLdY = 0, poolChainThruX = 0, poolChainThruY = 0;
            if (poolTest)
            {
                var poolPlacement = mapData.SpawningPoolPlacements?.ElementAtOrDefault(startIndex);
                if (poolPlacement == null || (poolPlacement.X == 0 && poolPlacement.Y == 0))
                {
                    LogPending("spawning pool placement not resolved for this spawn");
                    return;
                }
                poolPx = poolPlacement.X;
                poolPy = poolPlacement.Y;
                // G = the point on the hatchery's DEPOSIT CIRCLE closest to
                // the pool — "the point that touches that circle that is the
                // shortest distance to the Spawning pool" (owner 2026-12-02
                // 02:47). The deposit circle radius is 2.75 (measured dock
                // radius, brs_pool4/5/6: every deposit lands at 2.76-2.77
                // from the hatchery center on the worker's own radial). A
                // worker ON the TA->G line reaches G still at cruise, so a
                // return fired --brspoolretd before G deposits THE VERY NEXT
                // FRAME — the box-rim exit line (brs_pool6) passed 0.78u
                // outside the circle and the engine always crawled the
                // leftover radial leg (7-10f).
                var hpX = (double)(poolPx - hatchery.Position.X);
                var hpY = (double)(poolPy - hatchery.Position.Y);
                var hpLen = Math.Sqrt(hpX * hpX + hpY * hpY);
                if (hpLen < 1e-6)
                {
                    LogPending("spawning pool placement coincides with the hatchery");
                    return;
                }
                poolGx = (float)(hatchery.Position.X + 2.75 * hpX / hpLen);
                poolGy = (float)(hatchery.Position.Y + 2.75 * hpY / hpLen);
                // The TA->G burst line.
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
                poolLdX = (float)ldX;
                poolLdY = (float)ldY;
                // B = the line 4.0u past G (the move-thru runs past the
                // hatchery; the deposit-circle return interrupts it before
                // arrival — far enough that the decel into B never starts
                // before the gate crossing, brs_pool7).
                poolBx = (float)(poolGx + 4.0 * ldX);
                poolBy = (float)(poolGy + 4.0 * ldY);
                // O = the orange pin point: an interior grind target on the
                // line (inside the 0.792 rim), so T3's parked body presses
                // onto the rim ON the burst line.
                poolOx = (float)(ta.Position.X + 0.35 * ldX);
                poolOy = (float)(ta.Position.Y + 0.35 * ldY);
                // The cycle-1 chain move-thru target: 0.528 PAST the rim on
                // the burst line (the "0.528 past" canon applied to the
                // mineral). Approached from the hatchery side, the move path
                // swings NE of TA; the gather fires on that swing so the
                // engine's rim contact lands at the YELLOW point (T1 mines on
                // the line it bursts away on).
                poolChainThruX = (float)(ta.Position.X + (Settings.BlackrockSwTealTaThruChainDepth + 0.528) * ldX);
                poolChainThruY = (float)(ta.Position.Y + (Settings.BlackrockSwTealTaThruChainDepth + 0.528) * ldY);
                // Thru point: 0.528 past the pool on the deposit->pool line
                // ("a move 0.528 past the Spawning pool and one frame before
                // a move to the spawning pool").
                var tuX = (double)(poolPx - poolGx);
                var tuY = (double)(poolPy - poolGy);
                var tuLen = Math.Sqrt(tuX * tuX + tuY * tuY);
                tuX /= tuLen;
                tuY /= tuLen;
                poolThruX = (float)(poolPx + 0.528 * tuX);
                poolThruY = (float)(poolPy + 0.528 * tuY);
            }
            var w1Book = new List<WorkerInstruction>();
            if (Settings.BlackrockSwTealRace)
            {
                // --brsrace (owner spec 2026-12-04 07:21 "Current T2 starts
                // with a move thru to TB"): no BA walk, no corridor — f0
                // move-thru 0.528 inside TB's rim on the hatchery line; the
                // distance-gated gather below interrupts mid-flight.
                var (tbThruRaceX, tbThruRaceY) = MineralMoveThruPoint(tb.Position, hatchery.Position);
                w1Book.Add(MoveRow(tbThruRaceX, tbThruRaceY, 0)); // 0: f0 move-thru to TB
            }
            else
            {
                w1Book.Add(GatherRow(t2WalkMineral.UnitTag, 0));      // 0: f0 mineral walk (--brst2walk target)
                if (Settings.BlackrockSwTealT2BurstFrame >= 0)
                {
                    // --brst2burst=N (owner spec 2026-12-04 17:00 "The Egg
                    // Burst to TB on frame 9"): the transparent BB walk
                    // carries T2 through the 13-T4 egg; at frame N the
                    // collision-enabled MOVE to TB CENTER solidifies it
                    // overlapping the egg — the radial eject is the burst
                    // (same law as W5's --brsrace burst, brs_race1). The
                    // distance-gated SMART below interrupts mid-flight.
                    w1Book.Add(MoveRow(tb.Position.X, tb.Position.Y, Settings.BlackrockSwTealT2BurstFrame)); // 1: egg-burst MOVE to TB center
                }
                else
                {
                    w1Book.Add(MoveRow(t2X, t2Y, Settings.BlackrockSwTealT2MoveFrame)); // 1: TB-SA midpoint corridor on the swept frame
                }
            }
            if (Settings.BlackrockSwTealFlip)
            {
                // TB flip legs (tuned for --brst2=11: midpoint arrival
                // ~f33): f34 MOVE to the TB rim stand, f46 MOVE to the
                // 0.528-inside-hatchery return point on the TB line.
                // Stand radius/angle swept by --brstbstand/--brstbang
                // (owner spec 19:46 "where it wants to Harvest, How close,
                // How far away"); same rotation convention as --brsaim.
                var tbTheta = Settings.BlackrockSwTealTbStandDeg * Math.PI / 180.0;
                var tbUx = (double)(hatchery.Position.X - tb.Position.X);
                var tbUy = (double)(hatchery.Position.Y - tb.Position.Y);
                var tbUlen = Math.Sqrt(tbUx * tbUx + tbUy * tbUy);
                tbUx /= tbUlen;
                tbUy /= tbUlen;
                var tbStandX = (float)(tb.Position.X + Settings.BlackrockSwTealTbStandRadius * (tbUx * Math.Cos(tbTheta) - tbUy * Math.Sin(tbTheta)));
                var tbStandY = (float)(tb.Position.Y + Settings.BlackrockSwTealTbStandRadius * (tbUx * Math.Sin(tbTheta) + tbUy * Math.Cos(tbTheta)));
                var (tbRpX, tbRpY) = HatcheryReturnPoint(tb.Position, hatchery.Position);
                // --brstbstand=0 removes the stand row: the SMART gather
                // then fires straight off the corridor (speed-mining probe —
                // activation distance set by the smart frame, not a stand).
                if (Settings.BlackrockSwTealTbStandRadius > 0)
                {
                    w1Book.Add(MoveRow(tbStandX, tbStandY, T2TbMoveFrame)); // 2: f34 TB stand
                }
                if (Settings.BlackrockSwTealTbSmartFrame >= 0)
                {
                    // Speed-mining mode (owner spec 19:46 "Smart Frame
                    // activation"): SMART gather replaces the MOVE return —
                    // the natural cargo return is what we are learning.
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        // Owner law 2026-12-01 14:23: distance-gated SMART on
                        // the MINERAL CENTER at D = corridor-point distance
                        // + margin — fires mid-flight before the move's
                        // deceleration into the midpoint begins, replacing
                        // the frame-gated SMART.
                        var corridorGateD = Math.Sqrt(
                            ((double)tb.Position.X - t2CorridorX) * ((double)tb.Position.X - t2CorridorX)
                            + ((double)tb.Position.Y - t2CorridorY) * ((double)tb.Position.Y - t2CorridorY))
                            + Settings.BlackrockSwTealGatherGateTol;
                        w1Book.Add(DistanceGatherRow(tb.UnitTag, tb.Position.X, tb.Position.Y, corridorGateD));
                        flipTbRpDesc = $"distGather@TBcenter D{corridorGateD:F2}";
                    }
                    else
                    {
                        w1Book.Add(GatherRow(tb.UnitTag, Settings.BlackrockSwTealTbSmartFrame));
                        flipTbRpDesc = $"SMART@f{Settings.BlackrockSwTealTbSmartFrame}";
                    }
                    if (t2Loop)
                    {
                        // --brsloop steady cycle: the hf Wait passes
                        // --brsfacehf harvest frames into each gather
                        // (46f cycle, so 43 = flip-3), the flip move QUEUES
                        // behind the gather and takes over after the ~7f
                        // pickup stall, the distance return fires within D
                        // of the dat ReturnPoint, the chain move-thru QUEUES
                        // behind the return-cargo, the gated gather fires
                        // mid-flight, and the Jump re-enters at the Wait —
                        // every flip gets the flip move, no absolute frames.
                        var t2LoopStart = w1Book.Count;
                        w1Book.Add(HarvestFramesWaitRow(tb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                        // --brstbeggeast=E (owner spec 2026-12-03 20:30
                        // "return East or West of the Morph"): in egg-burst
                        // mode the flip move's return aim and the
                        // distance-return gate both slide E east, so the
                        // deposit lands east of the egg and the post-deposit
                        // walk crosses the egg's center (E ~0.48 centers the
                        // TB walk line from geometry).
                        var t2RetAimX = (float)(tbRpX + (Settings.BlackrockSwTealTbEggBurst > 0 ? Settings.BlackrockSwTealTbEggBurstEast : 0.0));
                        var t2LoopFlip = MoveRow(t2RetAimX, tbRpY, -1);
                        t2LoopFlip.Queue = true;
                        t2LoopFlip.NoCondition = true;
                        w1Book.Add(t2LoopFlip);
                        if (Settings.BlackrockSwTealTbEggBurst > 0 && Settings.BlackrockSwTealTbEggBurstNe && w4FarMineral != null)
                        {
                            // --brstbeggne (owner spec 2026-12-04 02:09
                            // "take a path SW of contact, Mineral Walk NE
                            // towards the ramp, return cargo, then Mineral
                            // SW to SB or BB, then a move to TB"): the
                            // egg-gated far-mineral walk makes the carrying
                            // worker TRANSPARENT on the last frames before
                            // contact (mineral-walk transparency law:
                            // brs_tbegg_c2_e0.7wTA f132 passed 0.215u from
                            // the egg untouched), gliding NE past the egg
                            // with no clip tax; the SMART return fires at
                            // the NE point so the deposit lands NE of the
                            // egg - from a (17.0,13.64) deposit the SB walk
                            // line passes 0.022u from the egg center.
                            var t2NeWalk = GatherRow(w4FarMineral.UnitTag, -1);
                            // GatherRow sets NoCondition=true (mineral-walk
                            // semantics: "fire on its frame") — which the
                            // executor turns into positionSatisfied=true and
                            // the row fired f78 at the flip, 3.97u from the
                            // egg (brs_tbegg_ne_*). This walk must WAIT for
                            // the egg-proximity gate, so NoCondition comes
                            // back off and the GatePoint override alone
                            // decides when it fires.
                            t2NeWalk.NoCondition = false;
                            t2NeWalk.GatePointX = (float)_t4X;
                            t2NeWalk.GatePointY = (float)_t4Y;
                            t2NeWalk.PositionTolerance = (float)(Settings.BlackrockSwTealTbEggBurstNeGate > 0 ? Settings.BlackrockSwTealTbEggBurstNeGate : 0.6);
                            w1Book.Add(t2NeWalk);
                            var nePointX = (float)(Settings.BlackrockSwTealTbEggBurstNePointX != 0.0 ? Settings.BlackrockSwTealTbEggBurstNePointX : 17.15);
                            var nePointY = (float)(Settings.BlackrockSwTealTbEggBurstNePointY != 0.0 ? Settings.BlackrockSwTealTbEggBurstNePointY : 13.85);
                            w1Book.Add(DistanceReturnRowAt(tb.UnitTag, nePointX, nePointY, Settings.BlackrockSwTealTbEggBurstNePointDist > 0 ? Settings.BlackrockSwTealTbEggBurstNePointDist : 0.5));
                        }
                        else
                        {
                            w1Book.Add(Settings.BlackrockSwTealTbEggBurst > 0 && Settings.BlackrockSwTealTbEggBurstEast > 0
                                ? DistanceReturnRowAt(tb.UnitTag, t2RetAimX, tbRpY, Settings.BlackrockSwTealReturnDist)
                                : DistanceReturnRow(tb.UnitTag, Settings.BlackrockSwTealReturnDist));
                        }
                        var t2LoopChainX = (float)(tb.Position.X + Settings.BlackrockSwTealTbThruChainDepth * tbUx);
                        var t2LoopChainY = (float)(tb.Position.Y + Settings.BlackrockSwTealTbThruChainDepth * tbUy);
                        if (Settings.BlackrockSwTealTbEggBurst > 0 && _t4Tag != 0)
                        {
                            // --brstbegg=D (owner spec 2026-12-03 20:30:
                            // "Mineral walk to SB,BB or BA or a mineral on
                            // the other side of the Map to place us on the
                            // Morph, Return Cargo, then Mineral walk for 3
                            // frames to TB, then a burst move"): post-deposit
                            // QUEUED mineral walk to TB (transparent,
                            // accelerates across the egg), then a
                            // distance-gated MOVE that solidifies the worker
                            // ON the 13-T4 egg — the collision push is the
                            // burst — then a wide-gated move-thru
                            // re-accelerates before any decel. The burst
                            // target sits 0.7u past the egg on the egg->TB
                            // line so the gate arms at the deposit and fires
                            // ~3 frames into the walk. Safe from the inbound
                            // leg: the walk row is only queued after the
                            // DistanceReturn fires at the rim, so the gate
                            // never sees the cargo-carrying approach.
                            var ebDx = (double)tb.Position.X - _t4X;
                            var ebDy = (double)tb.Position.Y - _t4Y;
                            var ebLen = Math.Sqrt(ebDx * ebDx + ebDy * ebDy);
                            var ebBurstX = (float)(_t4X + 0.7 * (ebDx / ebLen));
                            var ebBurstY = (float)(_t4Y + 0.7 * (ebDy / ebLen));
                            var t2EggWalk = GatherRow(eggWalkMineral.UnitTag, -1);
                            t2EggWalk.Queue = true;
                            w1Book.Add(t2EggWalk);
                            var t2EggBurst = MoveRow(ebBurstX, ebBurstY, -1);
                            t2EggBurst.PositionTolerance = (float)Settings.BlackrockSwTealTbEggBurst;
                            t2EggBurst.RequireNoCargo = true;
                            // Fire on distance to a gate point G u from
                            // the egg center toward TB (--brstbegggate=G,
                            // default 0 = the egg center). The eject is
                            // RADIAL (brs_tbegg_c2: NW contact flung W,
                            // NE contact flung E), so a center gate flings
                            // the worker back the way it came; the
                            // south-offset circle (G ~0.35-0.5) first
                            // satisfies after the transparent walker
                            // crosses to the egg's SOUTH half, so the
                            // eject points toward TB.
                            var ebGate = Settings.BlackrockSwTealTbEggBurstGate;
                            t2EggBurst.GatePointX = (float)(_t4X + ebGate * (ebDx / ebLen));
                            t2EggBurst.GatePointY = (float)(_t4Y + ebGate * (ebDy / ebLen));
                            w1Book.Add(t2EggBurst);
                            var t2EggThru = MoveRow(t2LoopChainX, t2LoopChainY, -1);
                            t2EggThru.PositionTolerance = 3.0f;
                            w1Book.Add(t2EggThru);
                        }
                        else
                        {
                            var t2LoopChainMove = MoveRow(t2LoopChainX, t2LoopChainY, -1);
                            t2LoopChainMove.Queue = true;
                            t2LoopChainMove.NoCondition = true;
                            w1Book.Add(t2LoopChainMove);
                        }
                        if (Settings.BlackrockSwTealNoDecel)
                        {
                            // RequireHarvestFrames (owner spec 2026-12-01
                            // 18:09 "mineral Walk to TA around f111"): the
                            // loop gather ALSO fires when the mineral's active
                            // harvester (the partner) hits the hf count — the
                            // approach becomes a mineral walk just before the
                            // partner's flip instead of a colliding plain
                            // move. Inert on a solo mineral (no active
                            // harvester during the approach -> reads 0).
                            var t2LoopGather = DistanceGatherRow(tb.UnitTag, tb.Position.X, tb.Position.Y, Settings.BlackrockSwTealTbThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                            t2LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                            w1Book.Add(t2LoopGather);
                        }
                        else
                        {
                            var t2LoopGather = GatherRow(tb.UnitTag, -1);
                            t2LoopGather.Queue = true;
                            w1Book.Add(t2LoopGather);
                        }
                        if (Settings.BlackrockSwTealT2Rotate)
                        {
                            // --brst2rotate (owner spec 2026-12-07 20:17/20:28):
                            // after the SECOND TB cycle's deposit (~f195) T2
                            // rotates in one mineral to SA — "T2 will return
                            // cargo from TB and Harvest SA". The cycle-2 head
                            // reuses the loop's hf/distance-gated rows (no
                            // absolute frames); its deposit falls through into
                            // the SA tail instead of chaining back to TB.
                            w1Book.Add(HarvestFramesWaitRow(tb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // cycle-2 hf43 — T2 is TB's active harvester
                            var t2RotFlip = MoveRow(t2RetAimX, tbRpY, -1);
                            t2RotFlip.Queue = true;
                            t2RotFlip.NoCondition = true;
                            w1Book.Add(t2RotFlip);                     // cycle-2 flip move
                            w1Book.Add(DistanceReturnRow(tb.UnitTag, Settings.BlackrockSwTealReturnDist)); // the ~f195 deposit
                            // SA arrival (owner 2026-12-07 13:43 normal-mining
                            // canon + brs_rotate1 measurement): park, and only
                            // inside the last 15 frames SMART onto the mineral.
                            // The SMART is the champion loop's DistanceGatherRow
                            // with an ARRIVAL-TIGHTENED distance gate: 0.85 =
                            // 0.75 rim + 0.1, closable only AT the rim. brs_rotate1
                            // showed why the release-gated WAIT + plain SMART
                            // fails — the wait passes on the MINERAL's state
                            // (S1 already hf>=32 at the f218 deposit), so the
                            // SMART fired from the hatchery 5u out, the park
                            // move flushed its gather leg, and T2 stood
                            // orderless at SA f258-290. DistanceGatherRow
                            // composes all three gates: distance (arrival) AND
                            // the engine send-release gate (free OR hf>=32 —
                            // IsGatherRowSendReady; this row sets no
                            // NoCondition) AND the hf43 partner trigger.
                            var saRotUx = (double)(hatchery.Position.X - sa.Position.X);
                            var saRotUy = (double)(hatchery.Position.Y - sa.Position.Y);
                            var saRotLen = Math.Sqrt(saRotUx * saRotUx + saRotUy * saRotUy);
                            var t2SaPark = MoveRow(
                                (float)(sa.Position.X + 0.35 * saRotUx / saRotLen),
                                (float)(sa.Position.Y + 0.35 * saRotUy / saRotLen),
                                -1);
                            t2SaPark.Queue = true;
                            t2SaPark.NoCondition = true;
                            w1Book.Add(t2SaPark);                      // decel-defeating transit leg, queued behind the return-cargo (owner law 2026-12-01 14:23)
                            var t2SaArrive = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.1); // arrival-gated SMART — the 0.85 circle closes only at SA's rim
                            // Owner 2026-12-08: NO RequireHarvestFrames here — the hf
                    // partner trigger is position-less and fired T2-class
                    // transfers' SMART from 3-4u out (gather-walk leg). Arrival
                    // 0.85 + IsGatherRowSendReady (free OR hf>=32) gates it.
                            w1Book.Add(t2SaArrive);
                            // SA partner loop (brsloop champion shape with the
                            // A-mineral chain depth): every T2 flip gets the
                            // flip move; S1's engine auto-loop holds the
                            // alternation on the other half.
                            var (saRotRpX, saRotRpY) = HatcheryReturnPoint(sa.Position, hatchery.Position);
                            var saRotChainX = (float)(sa.Position.X + Settings.BlackrockSwTealTaThruChainDepth * saRotUx / saRotLen);
                            var saRotChainY = (float)(sa.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * saRotUy / saRotLen);
                            var t2SaLoopStart = w1Book.Count;
                            w1Book.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t2SaFlip = MoveRow(saRotRpX, saRotRpY, -1);
                            t2SaFlip.Queue = true;
                            t2SaFlip.NoCondition = true;
                            w1Book.Add(t2SaFlip);
                            w1Book.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t2SaChain = MoveRow(saRotChainX, saRotChainY, -1);
                            t2SaChain.Queue = true;
                            t2SaChain.NoCondition = true;
                            w1Book.Add(t2SaChain);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t2SaGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t2SaGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w1Book.Add(t2SaGather);
                            }
                            else
                            {
                                var t2SaGatherQ = GatherRow(sa.UnitTag, -1);
                                t2SaGatherQ.Queue = true;
                                w1Book.Add(t2SaGatherQ);
                            }
                            w1Book.Add(JumpRow(t2SaLoopStart));
                        }
                        else if (Settings.BlackrockSwTealPool388Stay)
                        {
                            // --brspool388stay (owner spec 2026-12-08 13:32
                            // "T2 on the harvest after 200 bank will replace
                            // the Pool builder on TA. T2 will do an TB/TA
                            // Switch on Pool Started"): the loop's Jump
                            // becomes a bank-200 gate + the TB/TA switch —
                            // the SA-rotate tail's row shape with TA's
                            // geometry. The bank gate passes the frame the
                            // deposits reach 200; the hf43 wait then holds
                            // to the CURRENT TB harvest's flip (the harvest
                            // after bank 200), the deposit leg fires, and
                            // the park/arrival legs carry T2 onto TA — the
                            // mineral T3 vacated for the pool run.
                            w1Book.Add(new WorkerInstruction
                            {
                                InstructionSet = Set,
                                Command = WorkerInstructionCommand.Wait,
                                RequireMinerals = 200,
                            });                                        // bank gate — the 200th mineral banks
                            w1Book.Add(HarvestFramesWaitRow(tb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // the harvest after bank 200 -> its flip
                            var t2StayFlip = MoveRow(t2RetAimX, tbRpY, -1);
                            t2StayFlip.Queue = true;
                            t2StayFlip.NoCondition = true;
                            w1Book.Add(t2StayFlip);                    // queued flip move
                            w1Book.Add(DistanceReturnRow(tb.UnitTag, Settings.BlackrockSwTealReturnDist)); // the TB deposit
                            var taStayUx = (double)(hatchery.Position.X - ta.Position.X);
                            var taStayUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var taStayLen = Math.Sqrt(taStayUx * taStayUx + taStayUy * taStayUy);
                            var t2TaPark = MoveRow(
                                (float)(ta.Position.X + 0.35 * taStayUx / taStayLen),
                                (float)(ta.Position.Y + 0.35 * taStayUy / taStayLen),
                                -1);
                            t2TaPark.Queue = true;
                            t2TaPark.NoCondition = true;
                            w1Book.Add(t2TaPark);                      // decel-defeating transit leg to TA, queued behind the return-cargo
                            var t2TaArrive = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.1); // arrival-gated SMART — closes only at TA's rim
                            // Owner 2026-12-08: NO RequireHarvestFrames —
                            // same law as the SA transfer (position-less hf
                            // trigger fires the SMART from transit).
                            w1Book.Add(t2TaArrive);
                            // First-cycle anchor (measured brs_pool388_stay4):
                            // the TA-loop hfWait below reads TA's ACTIVE
                            // harvester — while T2 transits in, that is T1
                            // (hf 43 long past), so the hfWait would cascade
                            // the flip/return rows DURING the inbound walk;
                            // the transit line from the hatchery passes
                            // within ~0.0u of TA's ReturnPoint, and the
                            // return row would fire on the EMPTY walker
                            // mid-transit. This positional Wait holds the
                            // book until T2 is actually at TA's stand (the
                            // park point, 0.6u) — only reachable in the last
                            // frames of the gather approach. Loop iterations
                            // jump straight to the hfWait, skipping this.
                            w1Book.Add(new WorkerInstruction
                            {
                                InstructionSet = Set,
                                Command = WorkerInstructionCommand.Wait,
                                LiteralX = (float)(ta.Position.X + 0.35 * taStayUx / taStayLen),
                                LiteralY = (float)(ta.Position.Y + 0.35 * taStayUy / taStayLen),
                                PositionTolerance = 0.6f,
                                // RequireHarvestFrames=0 with TargetId=0: the
                                // hf gate is inert (TargetId 0 fails the
                                // gate's own TargetId check) — its only job
                                // is making this a GATED wait, so the
                                // cargo-handoff edge (T2's TB deposit latch)
                                // cannot leak the row open before the
                                // position term closes.
                                RequireHarvestFrames = 0,
                            });
                            var (taStayRpX, taStayRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                            var taStayTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var taStayChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (taStayUx / taStayLen * Math.Cos(taStayTheta) - taStayUy / taStayLen * Math.Sin(taStayTheta)));
                            var taStayChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (taStayUx / taStayLen * Math.Sin(taStayTheta) + taStayUy / taStayLen * Math.Cos(taStayTheta)));
                            var t2TaLoopStart = w1Book.Count;
                            w1Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t2TaFlip = MoveRow(taStayRpX, taStayRpY, -1);
                            t2TaFlip.Queue = true;
                            t2TaFlip.NoCondition = true;
                            w1Book.Add(t2TaFlip);
                            w1Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t2TaChain = MoveRow(taStayChainX, taStayChainY, -1);
                            t2TaChain.Queue = true;
                            t2TaChain.NoCondition = true;
                            w1Book.Add(t2TaChain);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t2TaGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t2TaGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w1Book.Add(t2TaGather);
                            }
                            else
                            {
                                var t2TaGatherQ = GatherRow(ta.UnitTag, -1);
                                t2TaGatherQ.Queue = true;
                                w1Book.Add(t2TaGatherQ);
                            }
                            w1Book.Add(JumpRow(t2TaLoopStart));
                        }
                        else
                        {
                            w1Book.Add(JumpRow(t2LoopStart));
                        }
                        flipTbRpDesc += $" loop@hf{Settings.BlackrockSwTealFaceHarvestFrames}";
                    }
                    // --brstbsmartflip=N (owner spec 2026-12-01 13:02 "T2
                    // needs to be given a move command to return cargo"):
                    // at the flip, MOVE to the 0.528-inside-hatchery TB
                    // return point so the worker does not decelerate.
                    if (!t2Loop && Settings.BlackrockSwTealTbFaceDeg >= 0)
                    {
                        // --brstbface=DEG (owner spec 2026-12-01 13:48):
                        // "When 43 Harvest frames have happened we queue a
                        // TB miner to face East, then its move on flip" —
                        // the hf Wait passes at the harvest-frame count and
                        // QUEUES the face move behind the gather; the flip
                        // move is QUEUED behind the face (no frame gate —
                        // supersedes --brstbsmartflip timing).
                        w1Book.Add(HarvestFramesWaitRow(tb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                        var (faceX, faceY) = FacePoint(tb.HarvestPoint, Settings.BlackrockSwTealTbFaceDeg, Settings.BlackrockSwTealFaceDist);
                        var faceRow = MoveRow(faceX, faceY, -1);
                        faceRow.Queue = true;
                        faceRow.NoCondition = true;
                        w1Book.Add(faceRow);
                        var flipRow = MoveRow(tbRpX, tbRpY, -1);
                        flipRow.Queue = true;
                        flipRow.NoCondition = true;
                        w1Book.Add(flipRow);
                        flipTbRpDesc += $" face={Settings.BlackrockSwTealTbFaceDeg}deg@hf{Settings.BlackrockSwTealFaceHarvestFrames} flipMove=queued";
                    }
                    else if (!t2Loop && Settings.BlackrockSwTealTbSmartFlipFrame >= 0)
                    {
                        w1Book.Add(MoveRow(tbRpX, tbRpY, Settings.BlackrockSwTealTbSmartFlipFrame));
                        flipTbRpDesc += $" flipMove@f{Settings.BlackrockSwTealTbSmartFlipFrame}";
                    }
                    // --brsretdist=D: distance-triggered smart return (same
                    // law as T1 — fires within D of the return point).
                    if (!t2Loop && Settings.BlackrockSwTealReturnDist >= 0)
                    {
                        w1Book.Add(DistanceReturnRow(tb.UnitTag, Settings.BlackrockSwTealReturnDist));
                        flipTbRpDesc += $" smartReturn@D{Settings.BlackrockSwTealReturnDist}";
                        // --brstbchain (owner spec 2026-12-01 13:02 "they
                        // need their move through back to the minerals"):
                        // QUEUED behind the return-cargo — on deposit the
                        // move-thru leg fires, and the queued gather engages
                        // at the rim (fast 46f gather, no 0.92u slow trigger).
                        if (Settings.BlackrockSwTealTbChain)
                        {
                            // "when the Smart return is issued a queued
                            // face East and a move when cargo is returned"
                            // — the face sits between the return-cargo and
                            // the move-thru in the queue.
                            if (Settings.BlackrockSwTealTbFaceDeg >= 0)
                            {
                                var (hFaceX, hFaceY) = FacePoint(tb.ReturnPoint, Settings.BlackrockSwTealTbFaceDeg, Settings.BlackrockSwTealFaceDist);
                                var hFaceRow = MoveRow(hFaceX, hFaceY, -1);
                                hFaceRow.Queue = true;
                                hFaceRow.NoCondition = true;
                                w1Book.Add(hFaceRow);
                            }
                            var chainX = (float)(tb.Position.X + Settings.BlackrockSwTealTbThruChainDepth * tbUx);
                            var chainY = (float)(tb.Position.Y + Settings.BlackrockSwTealTbThruChainDepth * tbUy);
                            var chainMove = MoveRow(chainX, chainY, -1);
                            chainMove.Queue = true;
                            // NoCondition: fires the same frame the Return
                            // fires (it would otherwise wait on its own
                            // destination position gate — a deadlock) and
                            // QUEUES behind the return-cargo order.
                            chainMove.NoCondition = true;
                            w1Book.Add(chainMove);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                // Owner law 2026-12-01 14:23: the move-thru
                                // keeps its proven rim target but NEVER
                                // arrives — the distance-gated SMART on the
                                // mineral center fires at D = chain depth +
                                // margin, mid-flight before deceleration.
                                w1Book.Add(DistanceGatherRow(tb.UnitTag, tb.Position.X, tb.Position.Y, Settings.BlackrockSwTealTbThruChainDepth + Settings.BlackrockSwTealGatherGateTol));
                                flipTbRpDesc += $" chainGate=D{Settings.BlackrockSwTealTbThruChainDepth + Settings.BlackrockSwTealGatherGateTol:F2}";
                            }
                            else
                            {
                                var chainGather = GatherRow(tb.UnitTag, -1);
                                chainGather.Queue = true;
                                w1Book.Add(chainGather);
                                flipTbRpDesc += $" chain=({chainX:F3},{chainY:F3})";
                            }
                        }
                    }
                }
                else
                {
                    w1Book.Add(MoveRow(tbRpX, tbRpY, T2ReturnMoveFrame));   // 3: f46 return leg
                    flipTbRpDesc = $"({tbRpX:F3},{tbRpY:F3})";
                }
                if (Settings.BlackrockSwTealTbThruDepth >= 0)
                {
                    // TB move-thru probe (owner spec 19:46 "what Move Thru
                    // point works best"): depth D from center, rotated
                    // --brstbthruang=DEG off the hatchery line.
                    var mtTheta = Settings.BlackrockSwTealTbThruDeg * Math.PI / 180.0;
                    var tbMtX = (float)(tb.Position.X + Settings.BlackrockSwTealTbThruDepth * (tbUx * Math.Cos(mtTheta) - tbUy * Math.Sin(mtTheta)));
                    var tbMtY = (float)(tb.Position.Y + Settings.BlackrockSwTealTbThruDepth * (tbUx * Math.Sin(mtTheta) + tbUy * Math.Cos(mtTheta)));
                    w1Book.Add(MoveRow(tbMtX, tbMtY, Settings.BlackrockSwTealTbThruFrame));
                    flipTbRpDesc += $" thru=({tbMtX:F3},{tbMtY:F3})@f{Settings.BlackrockSwTealTbThruFrame}";
                }
                flipTbStandDesc = Settings.BlackrockSwTealTbStandRadius > 0 ? $"({tbStandX:F3},{tbStandY:F3})" : "none";
            }
            // --brstbsmart2=N (owner report 2026-12-01 08:11 "T2 collects
            // once"): re-issue the SMART gather on TB at frame N — the
            // engine's auto-loop stalls cycle 2 parked 0.92u off the rim;
            // a fresh SMART re-paths it into the gather.
            if (!t2Loop && Settings.BlackrockSwTealTbSmart2Frame >= 0)
            {
                w1Book.Add(GatherRow(tb.UnitTag, Settings.BlackrockSwTealTbSmart2Frame));
            }
            // Loop mode: the book never ends, so the suicide/attack tail is
            // unreachable — W3 + the park squad still end the game.
            if (!t2Loop)
            {
                w1Book.Add(FrameWait(Settings.BlackrockSwTealSuicideFrame)); // hold to the suicide frame
                w1Book.Add(AttackRow(hatchTag));                          // terminal suicide
            }
            SeedBook(w2.UnitTag, w1Book, relativeFrame, "W2");

            // Round-footprint approach learning (owner spec 2026-11-30 18:04):
            // --brsaim rotates T1's TA-move aim around TA's center by the
            // swept angle off the hatchery-center->TA-center line, at the
            // measured 0.75u rim-stand radius (brsx35 runs). Default: aim at
            // TA's exact center (the rim grind then lands on the line).
            var t1TargetX = ta.Position.X;
            var t1TargetY = ta.Position.Y;
            var t1AimDesc = "center";
            if (Settings.BlackrockSwTealT1AimDeg.HasValue)
            {
                var theta = Settings.BlackrockSwTealT1AimDeg.Value * Math.PI / 180.0;
                var ux = (double)(hatchery.Position.X - ta.Position.X);
                var uy = (double)(hatchery.Position.Y - ta.Position.Y);
                var ulen = Math.Sqrt(ux * ux + uy * uy);
                ux /= ulen;
                uy /= ulen;
                t1TargetX = (float)(ta.Position.X + 0.75 * (ux * Math.Cos(theta) - uy * Math.Sin(theta)));
                t1TargetY = (float)(ta.Position.Y + 0.75 * (ux * Math.Sin(theta) + uy * Math.Cos(theta)));
                t1AimDesc = $"{Settings.BlackrockSwTealT1AimDeg.Value}deg=({t1TargetX:F3},{t1TargetY:F3})";
            }

            // W2: f0 mineral walk to the swept mineral (default BB), MOVE to
            // TA's exact x,y on the swept frame (--brsmove=N, default f6),
            // suicide f80.
            var w2Book = new List<WorkerInstruction>
            {
                GatherRow(walkMineral.UnitTag, 0),        // 0: f0 mineral walk (--brswalk target)
                MoveRow(t1TargetX, t1TargetY, Settings.BlackrockSwTealT1TaMoveFrame), // 1: move to TA x,y (or the --brsaim point) on the swept frame
            };
            if (Settings.BlackrockSwTealFlip)
            {
                if (Settings.BlackrockSwTealTaSmartFrame >= 0)
                {
                    // T1 speed-mining (owner report 2026-12-01 08:11 "T1
                    // never harvests"): SMART gather on TA replaces the flip
                    // legs; fires once the f7 burst move completes (~f17).
                    w2Book.Add(GatherRow(ta.UnitTag, Settings.BlackrockSwTealTaSmartFrame));
                    flipTaRpDesc = $"SMART@f{Settings.BlackrockSwTealTaSmartFrame}";
                    // --brstasmartflip=N (owner spec 2026-12-01 12:45 "T1
                    // Flips on frame 67 and is not being given a Move
                    // command"): at the measured flip frame, MOVE to the
                    // 0.528-inside-hatchery return point instead of letting
                    // the engine's natural return walk it.
                    if (Settings.BlackrockSwTealTaSmartFlipFrame >= 0)
                    {
                        var (taSmartRpX, taSmartRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                        if (poolTest && !Settings.BlackrockSwTealPoolT3 && !Settings.BlackrockSwTealPool340 && !Settings.BlackrockSwTealPool388)
                        {
                            // --brspool (owner spec 2026-12-01 18:49): cycle 1
                            // is the proven steady-loop leg shape MINUS the
                            // Jump (hf43 Wait -> queued flip move to the
                            // 0.528-inside return point -> distance return ->
                            // queued chain move-thru ALONG THE TA->G BURST
                            // LINE (owner 2026-12-02 02:47: "T1 should be
                            // mining on the line that it wants to burst away
                            // on" — the cycle-2 flip then happens at the
                            // yellow rim contact) -> gated gather); cycle 2 is
                            // the POOL RUN — hf43 Wait, the burst move-thru
                            // QUEUED behind the gather to B (it manifests on
                            // the flip, clipping T3's parked hug body), the
                            // distance return gated on the LITERAL
                            // hatchery-exit point G at --brspoolretd (literal
                            // wins gate resolution; the Return action still
                            // targets the townhall; deposit "the very next
                            // frame"), the queued thru move 0.528 past the
                            // pool, and the snap move to the pool one frame
                            // before arrival. The book ends at the pool — T1
                            // holds there (telemetry only; no BUILD row).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var poolFlipMove = MoveRow(taSmartRpX, taSmartRpY, -1);
                            poolFlipMove.Queue = true;
                            poolFlipMove.NoCondition = true;
                            w2Book.Add(poolFlipMove);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            // Owner spec 2026-12-02 02:47: "T1 should be
                            // mining on the line that it wants to burst away
                            // on". The chain move-thru aims 0.528 PAST the rim
                            // on the TA->G burst line, so the approach swings
                            // NE of TA; the gather fires on that swing (gate =
                            // thru depth + 0.1) and the engine's rim contact
                            // lands at the yellow point. The hf trigger is
                            // DISABLED here (-1): it fired during the N-face
                            // approach (f112 in brs_pool5) and the engine
                            // harvested at the N face, 0.4u off the line.
                            var poolChainMove = MoveRow(poolChainThruX, poolChainThruY, -1);
                            poolChainMove.Queue = true;
                            poolChainMove.NoCondition = true;
                            w2Book.Add(poolChainMove);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var poolGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.528 + 0.1);
                                poolGather.RequireHarvestFrames = -1;
                                w2Book.Add(poolGather);
                            }
                            else
                            {
                                var poolGather = GatherRow(ta.UnitTag, -1);
                                poolGather.Queue = true;
                                w2Book.Add(poolGather);
                            }
                            // Cycle 2 — the pool run. The return gate is the
                            // DEPOSIT CIRCLE itself (literal = hatchery
                            // center, D = 2.75 + --brspoolretd): the measured
                            // dock is the circle point on the worker's own
                            // radial, so firing 0.25u outside the circle
                            // deposits THE VERY NEXT FRAME. A literal gate AT
                            // G misses — the engine bows the move path around
                            // the hatchery's SE corner (brs_pool7: passed
                            // 0.45u off G, never caught the 0.25 gate).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var burstMove = MoveRow(poolBx, poolBy, -1);
                            burstMove.Queue = true;
                            burstMove.NoCondition = true;
                            w2Book.Add(burstMove);
                            w2Book.Add(DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist));
                            var thruMove = MoveRow(poolThruX, poolThruY, -1);
                            thruMove.Queue = true;
                            thruMove.NoCondition = true;
                            w2Book.Add(thruMove);
                            var snapMove = MoveRow(poolPx, poolPy, -1);
                            snapMove.PositionTolerance = 0.25f;
                            w2Book.Add(snapMove);
                            flipTaRpDesc += $" pool=({poolPx:F3},{poolPy:F3}) exit=({poolGx:F3},{poolGy:F3}) burst=({poolBx:F3},{poolBy:F3}) thru=({poolThruX:F3},{poolThruY:F3})";
                        }
                        else if (poolTest && !Settings.BlackrockSwTealPool340 && !Settings.BlackrockSwTealPool388)
                        {
                            // --brspool3 (owner spec 2026-12-02 04:36 "lets
                            // test mining another set with T3 as the Pool
                            // Builder. T1 will pin and burst so the pair
                            // collects one more time"): the --brspool roles
                            // swapped — T1 runs ONE steady-loop cycle (the
                            // -30deg chain champion legs — T3 gets the
                            // burst-line contact this time), then cycle 2 is
                            // the PIN (mirrors the --brspool T3 pin book):
                            // hf43 Wait, queued flip move, distance return,
                            // and QUEUED behind the return-cargo the HUG
                            // MOVE to the orange point — T1 grind-parks on
                            // the rim ON the burst line as a COLLISIONABLE
                            // body for T3's cycle-2 burst. The release is an
                            // hf43 Wait (NOT the free-only gate — the gate
                            // would pass in the TA-free window between T1's
                            // flip and T3's set-2 engage; the hf wait can
                            // only ever read T3's set-2 count, so it holds
                            // until T3's flip-3 regardless of arming order),
                            // the delayed re-gather fires as the burst body
                            // clears, then the solo loop.
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1PinFlip1 = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1PinFlip1.Queue = true;
                            t1PinFlip1.NoCondition = true;
                            w2Book.Add(t1PinFlip1);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var pinTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var pinUx = (double)(hatchery.Position.X - ta.Position.X);
                            var pinUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var pinUlen = Math.Sqrt(pinUx * pinUx + pinUy * pinUy);
                            pinUx /= pinUlen;
                            pinUy /= pinUlen;
                            var t1PinChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (pinUx * Math.Cos(pinTheta) - pinUy * Math.Sin(pinTheta)));
                            var t1PinChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (pinUx * Math.Sin(pinTheta) + pinUy * Math.Cos(pinTheta)));
                            var t1PinChainMove = MoveRow(t1PinChainX, t1PinChainY, -1);
                            t1PinChainMove.Queue = true;
                            t1PinChainMove.NoCondition = true;
                            w2Book.Add(t1PinChainMove);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1PinGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t1PinGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1PinGather);
                            }
                            else
                            {
                                var t1PinGather = GatherRow(ta.UnitTag, -1);
                                t1PinGather.Queue = true;
                                w2Book.Add(t1PinGather);
                            }
                            // Cycle 2 — the pin.
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1PinFlip2 = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1PinFlip2.Queue = true;
                            t1PinFlip2.NoCondition = true;
                            w2Book.Add(t1PinFlip2);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t1HugMove = MoveRow(poolOx, poolOy, -1);
                            t1HugMove.Queue = true;
                            t1HugMove.NoCondition = true;
                            w2Book.Add(t1HugMove);                       // the PIN — grind-park on TA's rim ON THE BURST LINE (orange point) for T3's cycle-2 burst
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // hold the pin until T3's set-2 hf43 (its flip-3)
                            var t1ReGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // delayed re-gather AFTER the kick window
                            t1ReGather.RelativeFrame = Settings.BlackrockSwTealPoolT3PinGatherDelay;
                            t1ReGather.RequireHarvestFrames = -1;          // hf trigger OFF — the wait passes at T3's hf43, BEFORE the flip, and T3 is still the active harvester then
                            w2Book.Add(t1ReGather);
                            var t1PinLoopStart = w2Book.Count;
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1PinLoopFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1PinLoopFlip.Queue = true;
                            t1PinLoopFlip.NoCondition = true;
                            w2Book.Add(t1PinLoopFlip);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t1PinLoopChainMove = MoveRow(t1PinChainX, t1PinChainY, -1);
                            t1PinLoopChainMove.Queue = true;
                            t1PinLoopChainMove.NoCondition = true;
                            w2Book.Add(t1PinLoopChainMove);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1PinLoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t1PinLoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1PinLoopGather);
                            }
                            else
                            {
                                var t1PinLoopGather = GatherRow(ta.UnitTag, -1);
                                t1PinLoopGather.Queue = true;
                                w2Book.Add(t1PinLoopGather);
                            }
                            w2Book.Add(JumpRow(t1PinLoopStart));
                            flipTaRpDesc += $" pool3pin=({poolOx:F3},{poolOy:F3})";
                        }
                        else if (poolTest && !Settings.BlackrockSwTealPool388)
                        {
                            // --brspool340 (owner spec 2026-12-02 10:57 "And
                            // also a Pool 340 With one more set for the next
                            // pool setting"): the pool ladder's next rung —
                            // T1 builds at its THIRD flip. Cycle 1 = the
                            // loop-champion legs (-30 chain, hf-trigger
                            // gather; T3 harvests concurrently), cycle 2 =
                            // the swing chain so set 3 lands ON the burst
                            // line (hf trigger -1), cycle 3 = the pool8
                            // pool-run legs verbatim (burst move to B off
                            // T3's cargo pin, deposit-circle return, thru,
                            // snap; the book ends at the pool).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1b3Flip1 = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1b3Flip1.Queue = true;
                            t1b3Flip1.NoCondition = true;
                            w2Book.Add(t1b3Flip1);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var b3Theta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var b3Ux = (double)(hatchery.Position.X - ta.Position.X);
                            var b3Uy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var b3Ulen = Math.Sqrt(b3Ux * b3Ux + b3Uy * b3Uy);
                            b3Ux /= b3Ulen;
                            b3Uy /= b3Ulen;
                            var t1b3ChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (b3Ux * Math.Cos(b3Theta) - b3Uy * Math.Sin(b3Theta)));
                            var t1b3ChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (b3Ux * Math.Sin(b3Theta) + b3Uy * Math.Cos(b3Theta)));
                            var t1b3Chain1 = MoveRow(t1b3ChainX, t1b3ChainY, -1);
                            t1b3Chain1.Queue = true;
                            t1b3Chain1.NoCondition = true;
                            w2Book.Add(t1b3Chain1);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1b3Gather1 = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t1b3Gather1.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1b3Gather1);
                            }
                            else
                            {
                                var t1b3Gather1q = GatherRow(ta.UnitTag, -1);
                                t1b3Gather1q.Queue = true;
                                w2Book.Add(t1b3Gather1q);
                            }
                            // Cycle 2 — the swing chain puts set 3 ON the
                            // burst line (hf trigger -1: T3 has flipped and
                            // is walking the pin; an early fire lands the
                            // engine's N face).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1b3Flip2 = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1b3Flip2.Queue = true;
                            t1b3Flip2.NoCondition = true;
                            w2Book.Add(t1b3Flip2);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t1b3Swing = MoveRow(poolChainThruX, poolChainThruY, -1);
                            t1b3Swing.Queue = true;
                            t1b3Swing.NoCondition = true;
                            w2Book.Add(t1b3Swing);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1b3SwingGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.528 + 0.1);
                                t1b3SwingGather.RequireHarvestFrames = -1;
                                w2Book.Add(t1b3SwingGather);
                            }
                            else
                            {
                                var t1b3SwingGatherQ = GatherRow(ta.UnitTag, -1);
                                t1b3SwingGatherQ.Queue = true;
                                w2Book.Add(t1b3SwingGatherQ);
                            }
                            // Cycle 3 — the pool run (pool8 legs verbatim).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1b3Burst = MoveRow(poolBx, poolBy, -1);
                            t1b3Burst.Queue = true;
                            t1b3Burst.NoCondition = true;
                            w2Book.Add(t1b3Burst);
                            w2Book.Add(DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist));
                            var t1b3Thru = MoveRow(poolThruX, poolThruY, -1);
                            t1b3Thru.Queue = true;
                            t1b3Thru.NoCondition = true;
                            w2Book.Add(t1b3Thru);
                            var t1b3Snap = MoveRow(poolPx, poolPy, -1);
                            t1b3Snap.PositionTolerance = 0.25f;
                            w2Book.Add(t1b3Snap);
                            flipTaRpDesc += $" pool340=({poolPx:F3},{poolPy:F3})";
                        }
                        else if (poolTest && Settings.BlackrockSwTealPool388T1Build)
                        {
                            // --brspool388t1build (owner spec 2026-12-09
                            // 10:42 "Let T1 and T3 mine one more time and
                            // let the other be the builder"): T1 IS the
                            // builder. Shape: the champion cycle runs
                            // through set 4 (THREE loop cycles after the
                            // opener — one more mineral than the pin book),
                            // then at T1's flip-4 the pool8 T1-builder pool
                            // run verbatim — hf43 wait, the queued burst
                            // move to B on the TA->pool line (manifests on
                            // the flip), the deposit-circle return (RequireCargo,
                            // the 2026-12-08 empty-corridor law), the queued
                            // thru 0.528 past the pool, the snap, the
                            // bank-200 Wait (owner spec 07:37) and the
                            // queued BuildSpawningPool (the cascade-fizzle
                            // law, brs_pool388_bank200b). NO PIN: T3 is
                            // mid-set-4 when T1 departs — nobody parks the
                            // burst (the unpinned pool run, pool388 pin
                            // measurement). T3's book takes the 4-set loop
                            // (w3bBook below).
                            var t1tTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var t1tUx = (double)(hatchery.Position.X - ta.Position.X);
                            var t1tUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var t1tUlen = Math.Sqrt(t1tUx * t1tUx + t1tUy * t1tUy);
                            t1tUx /= t1tUlen;
                            t1tUy /= t1tUlen;
                            var t1tChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t1tUx * Math.Cos(t1tTheta) - t1tUy * Math.Sin(t1tTheta)));
                            var t1tChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t1tUx * Math.Sin(t1tTheta) + t1tUy * Math.Cos(t1tTheta)));
                            for (var t1tCycle = 0; t1tCycle < 3; t1tCycle++)
                            {
                                // Sets 2, 3 and 4 — the champion legs
                                // verbatim (the pin book's cycle shape).
                                w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                                var t1tFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                                t1tFlip.Queue = true;
                                t1tFlip.NoCondition = true;
                                w2Book.Add(t1tFlip);
                                w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                                var t1tChain = MoveRow(t1tChainX, t1tChainY, -1);
                                t1tChain.Queue = true;
                                t1tChain.NoCondition = true;
                                w2Book.Add(t1tChain);
                                if (Settings.BlackrockSwTealNoDecel)
                                {
                                    var t1tGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                    t1tGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                    w2Book.Add(t1tGather);
                                }
                                else
                                {
                                    var t1tGatherQ = GatherRow(ta.UnitTag, -1);
                                    t1tGatherQ.Queue = true;
                                    w2Book.Add(t1tGatherQ);
                                }
                            }
                            // Flip 4 — the pool run.
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // set 4 -> flip 4
                            var t1tBurst = MoveRow(poolBx, poolBy, -1);
                            t1tBurst.Queue = true;
                            t1tBurst.NoCondition = true;
                            w2Book.Add(t1tBurst);                  // queued burst — manifests at the flip on the TA->pool line
                            var t1tPoolReturn = DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist); // deposit-circle gate — the very next frame
                            t1tPoolReturn.RequireCargo = true;     // empty-corridor law (brs_pool388c)
                            w2Book.Add(t1tPoolReturn);
                            var t1tThru = MoveRow(poolThruX, poolThruY, -1);
                            t1tThru.Queue = true;
                            t1tThru.NoCondition = true;
                            w2Book.Add(t1tThru);                   // thru 0.528 past the pool
                            var t1tSnap = MoveRow(poolPx, poolPy, -1);
                            t1tSnap.PositionTolerance = 0.25f;
                            w2Book.Add(t1tSnap);                   // snap one frame before arrival
                            w2Book.Add(new WorkerInstruction
                            {
                                InstructionSet = Set,
                                Command = WorkerInstructionCommand.Wait,
                                RequireMinerals = 200,
                            });                                // bank gate (owner spec 2026-12-09 07:37)
                            w2Book.Add(new WorkerInstruction
                            {
                                InstructionSet = Set,
                                Command = WorkerInstructionCommand.BuildSpawningPool,
                                NoCondition = true,                // the executor's build-morph pass category
                                Queue = true,                      // cascade-fizzle law (brs_pool388_bank200b)
                            });                                // T1 builds the pool
                            flipTaRpDesc += $" t1build=({poolPx:F3},{poolPy:F3})";
                        }
                        else if (poolTest && Settings.BlackrockSwTealPool388T3Late)
                        {
                            // --brspool388t3late (owner spec 2026-12-09 13:10):
                            // T3 builds one set later (its flip 4), so T1 NEVER
                            // walks the empty pin — there is no flip-3 burst to
                            // park for, and parking would bench T1 through the
                            // very set T3 needs mined. Shape: the infinite
                            // champion loop on TA (the t1Loop body verbatim —
                            // hf-gated queued flip move, distance return, queued
                            // chain move-thru, gated gather, Jump).
                            var t1lTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var t1lUx = (double)(hatchery.Position.X - ta.Position.X);
                            var t1lUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var t1lUlen = Math.Sqrt(t1lUx * t1lUx + t1lUy * t1lUy);
                            t1lUx /= t1lUlen;
                            t1lUy /= t1lUlen;
                            var t1lChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t1lUx * Math.Cos(t1lTheta) - t1lUy * Math.Sin(t1lTheta)));
                            var t1lChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t1lUx * Math.Sin(t1lTheta) + t1lUy * Math.Cos(t1lTheta)));
                            var t1lLoopStart = w2Book.Count;
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1lLoopFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1lLoopFlip.Queue = true;
                            t1lLoopFlip.NoCondition = true;
                            w2Book.Add(t1lLoopFlip);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t1lLoopChain = MoveRow(t1lChainX, t1lChainY, -1);
                            t1lLoopChain.Queue = true;
                            t1lLoopChain.NoCondition = true;
                            w2Book.Add(t1lLoopChain);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1lLoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t1lLoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1lLoopGather);
                            }
                            else
                            {
                                var t1lLoopGatherQ = GatherRow(ta.UnitTag, -1);
                                t1lLoopGatherQ.Queue = true;
                                w2Book.Add(t1lLoopGatherQ);
                            }
                            w2Book.Add(JumpRow(t1lLoopStart));
                            flipTaRpDesc += $" t3late-loop";
                        }
                        else if (poolTest && !Settings.BlackrockSwTealPool388T1Build && !Settings.BlackrockSwTealPool388T3Late)
                        {
                            // --brspool388 T1 EMPTY-pin book (owner spec
                            // 2026-12-08 07:19 "Change the Pool Builder to
                            // T3 and miner one more Mineral"): T3 builds at
                            // its third flip, so T1 is the pinner. Shape =
                            // brspool3's T1 pin book PLUS one more mineral:
                            // two champion cycles after the opener (sets 2
                            // and 3), then at T1's flip-3 the deposit of set
                            // 3 and the EMPTY pin walk to the orange point
                            // (canon 2026-12-07 19:08 — deposit first, pin
                            // with no cargo), the hold reads only T3's set-3
                            // count, and the +28 re-gather pounces after the
                            // kick window (340's kick+10 law).
                            var t1eTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var t1eUx = (double)(hatchery.Position.X - ta.Position.X);
                            var t1eUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var t1eUlen = Math.Sqrt(t1eUx * t1eUx + t1eUy * t1eUy);
                            t1eUx /= t1eUlen;
                            t1eUy /= t1eUlen;
                            var t1eChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t1eUx * Math.Cos(t1eTheta) - t1eUy * Math.Sin(t1eTheta)));
                            var t1eChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t1eUx * Math.Sin(t1eTheta) + t1eUy * Math.Cos(t1eTheta)));
                            // --brspool388pinearly: ONE champion cycle (set 2
                            // only) — the empty pin walks right after the
                            // set-2 deposit (~f250, measured stay12 baseline:
                            // the two-cycle pin parks ~f365, ~45f AFTER T3's
                            // f319 flip, and the burst leg clips nothing).
                            var t1eCycles = Settings.BlackrockSwTealPool388PinEarly ? 1 : 2;
                            for (var t1eCycle = 0; t1eCycle < t1eCycles; t1eCycle++)
                            {
                                // Sets 2 and 3 — the champion legs verbatim
                                // (brspool3's steady cycle, one more mineral
                                // than the 292 pin book ran).
                                w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                                var t1eFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                                t1eFlip.Queue = true;
                                t1eFlip.NoCondition = true;
                                w2Book.Add(t1eFlip);
                                w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                                var t1eChain = MoveRow(t1eChainX, t1eChainY, -1);
                                t1eChain.Queue = true;
                                t1eChain.NoCondition = true;
                                w2Book.Add(t1eChain);
                                if (Settings.BlackrockSwTealNoDecel)
                                {
                                    var t1eGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                    t1eGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                    w2Book.Add(t1eGather);
                                }
                                else
                                {
                                    var t1eGatherQ = GatherRow(ta.UnitTag, -1);
                                    t1eGatherQ.Queue = true;
                                    w2Book.Add(t1eGatherQ);
                                }
                            }
                            // Flip 3 — deposit set 3, walk the EMPTY pin.
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1ePinFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1ePinFlip.Queue = true;
                            t1ePinFlip.NoCondition = true;
                            w2Book.Add(t1ePinFlip);
                            // RequireCargo (measured 2026-12-08, brs_pool388c):
                            // the corridor gate (tol 1.0) passes EARLY while T1
                            // walks the hatchery corridor EMPTY on the set-2->
                            // set-3 chain — f208 the return no-op'd, consumed,
                            // and the whole pin collapsed. Hold until carrying.
                            var t1ePinReturn = DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist);
                            t1ePinReturn.RequireCargo = true;
                            w2Book.Add(t1ePinReturn);
                            // Pin stand depth (--brspool388pindepth, measured
                            // 2026-12-08 brs_pool388d): default 0.35 = poolO
                            // (interior — the move early-completes ~0.42u short
                            // and T1 parks 15f AFTER T3's flip). Deeper values
                            // are the reachable rim-stand sweep targets.
                            var t1ePinX = (float)(ta.Position.X + Settings.BlackrockSwTealPool388PinDepth * poolLdX);
                            var t1ePinY = (float)(ta.Position.Y + Settings.BlackrockSwTealPool388PinDepth * poolLdY);
                            var t1ePinMove = MoveRow(t1ePinX, t1ePinY, -1);
                            t1ePinMove.Queue = true;
                            t1ePinMove.NoCondition = true;
                            w2Book.Add(t1ePinMove);                  // the EMPTY pin — grind-park on TA's rim ON THE BURST LINE for T3's set-3 burst
                            // Frame floor (brs_pool388 measurement): T1 leads
                            // T3 by ~50f, so a raw hf43 hold reads T3's set-2
                            // count (f225) or T1's own count (f280) — the
                            // floor blocks every pass before T3's set-3 is the
                            // only count left (target f308).
                            w2Book.Add(FrameWait(Settings.BlackrockSwTealPool388HoldFloor));
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // T3's set-3 hf43
                            var t1eReGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0);
                            t1eReGather.RelativeFrame = Settings.BlackrockSwTealPool388PinGatherDelay; // kick+10 (brs_pool388: hold f308, kick ~f358, 60 fits)
                            t1eReGather.RequireHarvestFrames = -1;
                            w2Book.Add(t1eReGather);
                            var t1eLoopStart = w2Book.Count;
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1eLoopFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1eLoopFlip.Queue = true;
                            t1eLoopFlip.NoCondition = true;
                            w2Book.Add(t1eLoopFlip);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var t1eLoopChain = MoveRow(t1eChainX, t1eChainY, -1);
                            t1eLoopChain.Queue = true;
                            t1eLoopChain.NoCondition = true;
                            w2Book.Add(t1eLoopChain);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                var t1eLoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                                t1eLoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1eLoopGather);
                            }
                            else
                            {
                                var t1eLoopGatherQ = GatherRow(ta.UnitTag, -1);
                                t1eLoopGatherQ.Queue = true;
                                w2Book.Add(t1eLoopGatherQ);
                            }
                            w2Book.Add(JumpRow(t1eLoopStart));
                            flipTaRpDesc += $" pool388pin=({t1ePinX:F3},{t1ePinY:F3})@{Settings.BlackrockSwTealPool388PinDepth}u";
                        }
                        else if (t1Loop)
                        {
                            // --brsloop steady cycle (owner report
                            // 2026-12-01 15:00 "T1 has flip and is not being
                            // given a move command"): same shape as T2's loop
                            // — hf-gated queued flip move to the 0.528-inside
                            // return point, distance return, queued chain
                            // move-thru at the TA thru champion angle
                            // (default -30), gated gather, Jump back to the
                            // hf Wait. No absolute frames.
                            var t1LoopStart = w2Book.Count;
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var t1LoopFlip = MoveRow(taSmartRpX, taSmartRpY, -1);
                            t1LoopFlip.Queue = true;
                            t1LoopFlip.NoCondition = true;
                            w2Book.Add(t1LoopFlip);
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            var lTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                            var lUx = (double)(hatchery.Position.X - ta.Position.X);
                            var lUy = (double)(hatchery.Position.Y - ta.Position.Y);
                            var lUlen = Math.Sqrt(lUx * lUx + lUy * lUy);
                            lUx /= lUlen;
                            lUy /= lUlen;
                            var t1LoopChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (lUx * Math.Cos(lTheta) - lUy * Math.Sin(lTheta)));
                            var t1LoopChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (lUx * Math.Sin(lTheta) + lUy * Math.Cos(lTheta)));
                            var t1LoopChainMove = MoveRow(t1LoopChainX, t1LoopChainY, -1);
                            t1LoopChainMove.Queue = true;
                            t1LoopChainMove.NoCondition = true;
                            w2Book.Add(t1LoopChainMove);
                            if (Settings.BlackrockSwTealNoDecel)
                            {
                                // Same partner mineral-walk trigger as T2's
                                // loop gather (owner spec 2026-12-01 18:09).
                                // --brst1walkgate (owner 16:37 "T1 needs to
                                // mineral Walk thru T3 to avoid collision"):
                                // a wider gate so the SMART fires while T1 is
                                // still outside the pin body's contact zone
                                // (~1.4u from TA center) — T1 walks
                                // (collision-free 1183) through T3's solid
                                // pin instead of grinding into it on the
                                // solid queued chain move. Only reachable
                                // when TA is FREE (T3 pinning); while T3
                                // mines, the hf43 trigger below holds the
                                // row until T1 is within the old gate.
                                var t1GateTol = Settings.BlackrockSwTealT1WalkGate >= 0
                                    ? Settings.BlackrockSwTealT1WalkGate
                                    : Settings.BlackrockSwTealGatherGateTol;
                                var t1LoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + t1GateTol);
                                t1LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                                w2Book.Add(t1LoopGather);
                            }
                            else
                            {
                                var t1LoopGather = GatherRow(ta.UnitTag, -1);
                                t1LoopGather.Queue = true;
                                w2Book.Add(t1LoopGather);
                            }
                            w2Book.Add(JumpRow(t1LoopStart));
                            flipTaRpDesc += $" loop@hf{Settings.BlackrockSwTealFaceHarvestFrames}";
                        }
                        if (!t1Loop && !poolTest && Settings.BlackrockSwTealTaFaceDeg >= 0)
                        {
                            // --brstaface=DEG (owner spec 2026-12-01 13:48):
                            // "A TA miner would face West at the mineral" —
                            // hf Wait passes at --brsfacehf harvest frames,
                            // QUEUES the face move behind the gather, then
                            // the flip move QUEUED behind the face (no frame
                            // gate — supersedes --brstasmartflip timing).
                            w2Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                            var (faceX, faceY) = FacePoint(ta.HarvestPoint, Settings.BlackrockSwTealTaFaceDeg, Settings.BlackrockSwTealFaceDist);
                            var faceRow = MoveRow(faceX, faceY, -1);
                            faceRow.Queue = true;
                            faceRow.NoCondition = true;
                            w2Book.Add(faceRow);
                            var flipRow = MoveRow(taSmartRpX, taSmartRpY, -1);
                            flipRow.Queue = true;
                            flipRow.NoCondition = true;
                            w2Book.Add(flipRow);
                            flipTaRpDesc += $" face={Settings.BlackrockSwTealTaFaceDeg}deg@hf{Settings.BlackrockSwTealFaceHarvestFrames} flipMove=queued";
                        }
                        else if (!t1Loop && !poolTest)
                        {
                            w2Book.Add(MoveRow(taSmartRpX, taSmartRpY, Settings.BlackrockSwTealTaSmartFlipFrame));
                            flipTaRpDesc += $" flipMove=({taSmartRpX:F3},{taSmartRpY:F3})@f{Settings.BlackrockSwTealTaSmartFlipFrame}";
                        }
                        if (!t1Loop && !poolTest && Settings.BlackrockSwTealReturnDist >= 0)
                        {
                            // Distance-triggered smart return (owner spec
                            // 2026-12-01 13:02): fires when the worker comes
                            // within D of the resolved return point — no
                            // frame dependency, so it travels with the
                            // worker/mining style.
                            w2Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                            flipTaRpDesc += $" smartReturn@D{Settings.BlackrockSwTealReturnDist}";
                            // --brstachain (owner spec 2026-12-01 13:24 "now
                            // we work on the gather leg ... a move thru to
                            // the mineral and a Smart Harvest"): QUEUED
                            // behind the return-cargo — on deposit the
                            // move-thru leg fires, and the queued gather
                            // engages at the rim. Same law as the TB chain:
                            // NoCondition + Queue so it fires the same frame
                            // the Return fires and queues behind it. Angle
                            // rides the TA thru champion (default -30 — the
                            // on-line aim wedges in the -20..+10 dead band).
                            if (Settings.BlackrockSwTealTaChain)
                            {
                                // "a queued face ... and a move when cargo
                                // is returned" — face West for the TA miner,
                                // queued between the return-cargo and the
                                // move-thru.
                                if (Settings.BlackrockSwTealTaFaceDeg >= 0)
                                {
                                    var (hFaceX, hFaceY) = FacePoint(ta.ReturnPoint, Settings.BlackrockSwTealTaFaceDeg, Settings.BlackrockSwTealFaceDist);
                                    var hFaceRow = MoveRow(hFaceX, hFaceY, -1);
                                    hFaceRow.Queue = true;
                                    hFaceRow.NoCondition = true;
                                    w2Book.Add(hFaceRow);
                                }
                                var chTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                                var chUx = (double)(hatchery.Position.X - ta.Position.X);
                                var chUy = (double)(hatchery.Position.Y - ta.Position.Y);
                                var chUlen = Math.Sqrt(chUx * chUx + chUy * chUy);
                                chUx /= chUlen;
                                chUy /= chUlen;
                                var chX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (chUx * Math.Cos(chTheta) - chUy * Math.Sin(chTheta)));
                                var chY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (chUx * Math.Sin(chTheta) + chUy * Math.Cos(chTheta)));
                                var chainMove = MoveRow(chX, chY, -1);
                                chainMove.Queue = true;
                                chainMove.NoCondition = true;
                                w2Book.Add(chainMove);
                                if (Settings.BlackrockSwTealNoDecel)
                                {
                                    // Owner law 2026-12-01 14:23: same as the
                                    // TB chain — the move-thru never arrives;
                                    // the center-gated SMART fires at D =
                                    // chain depth + margin, mid-flight.
                                    w2Book.Add(DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol));
                                    flipTaRpDesc += $" chainGate=D{Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol:F2}";
                                }
                                else
                                {
                                    var chainGather = GatherRow(ta.UnitTag, -1);
                                    chainGather.Queue = true;
                                    w2Book.Add(chainGather);
                                    flipTaRpDesc += $" chain=({chX:F3},{chY:F3})";
                                }
                            }
                        }
                        else if (!t1Loop && !poolTest && Settings.BlackrockSwTealTaSmartReturnFrame >= 0)
                        {
                            // --brstasmartreturn=N ("smart return before
                            // deceleration"): return-cargo on the townhall.
                            // NOTE the executor skip law: the Move completes on
                            // arrival tolerance (~f97 from f67), so N earlier
                            // than that never fires.
                            w2Book.Add(ReturnRow(ta.UnitTag, Settings.BlackrockSwTealTaSmartReturnFrame));
                            flipTaRpDesc += $" smartReturn@f{Settings.BlackrockSwTealTaSmartReturnFrame}";
                        }
                    }
                    // --brstasmart2=N: cycle-2 re-issue (same engine stall as
                    // TB — auto-loop parks short of the rim and idles).
                    if (!t1Loop && !poolTest && Settings.BlackrockSwTealTaSmart2Frame >= 0)
                    {
                        w2Book.Add(GatherRow(ta.UnitTag, Settings.BlackrockSwTealTaSmart2Frame));
                    }
                }
                else
                {
                // TA flip legs (owner spec 2026-11-30 18:20): return leg to
                // the 0.528-inside-hatchery point, then the move-thru probe.
                // The probe target is rotated BlackrockSwTealTaThruDeg off
                // the hatchery line — default -30 = measured champion (the
                // on-line aim WEDGES on the hatchery rim; sweep 2026-11-30).
                var (taRpX, taRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                w2Book.Add(MoveRow(taRpX, taRpY, T1ReturnMoveFrame)); // 2: f32 return leg
                var taTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var taUx = (double)(hatchery.Position.X - ta.Position.X);
                var taUy = (double)(hatchery.Position.Y - ta.Position.Y);
                var taUlen = Math.Sqrt(taUx * taUx + taUy * taUy);
                taUx /= taUlen;
                taUy /= taUlen;
                // 0.528-inside depth when probing off; --brsathru=D overrides.
                var taDepth = Settings.BlackrockSwTealTaThruDepth >= 0 ? Settings.BlackrockSwTealTaThruDepth : 0.75 - 0.528;
                var taMtX = (float)(ta.Position.X + taDepth * (taUx * Math.Cos(taTheta) - taUy * Math.Sin(taTheta)));
                var taMtY = (float)(ta.Position.Y + taDepth * (taUx * Math.Sin(taTheta) + taUy * Math.Cos(taTheta)));
                w2Book.Add(MoveRow(taMtX, taMtY, Settings.BlackrockSwTealTaThruFrame));
                flipTaThruDesc = $"({taMtX:F3},{taMtY:F3})@{Settings.BlackrockSwTealTaThruDeg}deg";
                flipTaRpDesc = $"({taRpX:F3},{taRpY:F3})";
                }
            }
            // Loop mode: the book never ends, so the suicide/attack tail is
            // unreachable — W3 + the park squad still end the game. Pool mode:
            // the book ends at the pool (T1 holds there for telemetry).
            if (!t1Loop && !poolTest)
            {
                w2Book.Add(FrameWait(Settings.BlackrockSwTealSuicideFrame)); // hold to the suicide frame
                w2Book.Add(AttackRow(hatchTag));                          // terminal suicide
            }
            SeedBook(w3.UnitTag, w2Book, relativeFrame, "W3");

            // W3 (owner spec 2026-11-30 15:33): f0 MOVE to 2u EAST of H1 (the
            // hatchery label's center) — an interior footprint point, so the
            // engine grinds T3 onto the rim: "T3 hugging the hatchery".
            // --brst3 (owner spec 2026-12-01 16:58 "Bring in T3"): keep the
            // hug (both bursts ride it), then at f17 — "it can be moved
            // without effecting either Burst" — MOVE onto TA ("position on
            // T1") and PARK on the rim with the grind move (NO gather order:
            // an 1183 waiter standing >~15 frames gets re-pathed to a random
            // mineral — the executor's gather-send gate comment). At hf43
            // ("wait for just before T1 Flips") the distance-gated SMART
            // fires (T3 is parked inside the gate; send-ready at hf>=32),
            // T3 waits the ~3 frames to T1's flip as a waiter, engages, and
            // from there runs T1's steady loop on TA — hf43 Wait -> queued
            // flip move -> distance return -> queued chain move-thru ->
            // gated gather -> Jump. "if it arrive before the flip it must
            // wait": the non-NoCondition gather row holds until the mineral
            // is free or the active harvester passes 32 harvest frames, so
            // the waiter window never exceeds ~14f (inside the re-path
            // limit). The approach SMART doubles as the mineral walk that
            // moves T3 through the cargo-returning partner.
            // --brspool T3 pin book (owner spec 2026-12-01 18:49 + 19:01
            // correction "T3 can not be mineral Walking on frame 172, it needs
            // to Hug the mineral for T1 to Burst off"): T3 keeps the f0
            // hatchery hug, moves onto TA at f17, engages just AFTER T1's
            // first flip (post-flip arrival — the wander law), runs ONE steady
            // cycle (own-hf43 Wait -> queued flip move -> distance return),
            // then — QUEUED behind the return-cargo — a HUG MOVE back to the
            // orange point (an interior point on the TA->G burst line,
            // unreachable, so T3 grinds parked on the rim ON the line as a
            // COLLISIONABLE body — the pin; owner 2026-12-02 02:47 "move to
            // the Orange circle to pin against the mineral in the line that
            // T1 would like to Burst away on"). A mineral-WALKING
            // worker is harvest-state (1183/1184) and collision-free — the
            // burst move would pass through it. The free-only release gate
            // holds the pin until T1's cycle-2 flip empties TA, then the
            // delayed gather (row-relative frame = the release frame +
            // BlackrockSwTealT3GatherDelay; tol=0 so the position gate can
            // never fire it early from the rim) re-engages once the burst body
            // has cleared, and T3 runs T1's solo loop on TA from there.
            if (poolTest && Settings.BlackrockSwTealT3 && !Settings.BlackrockSwTealPoolT3 && !Settings.BlackrockSwTealPool340 && !Settings.BlackrockSwTealPool388)
            {
                // W3's book references TA — its MiningTargets must list TA
                // for the Harvest/Return point resolution (same contract as
                // W1/W2 and the partner book).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                var (t3PinRpX, t3PinRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                var t3PinTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var t3PinUx = (double)(hatchery.Position.X - ta.Position.X);
                var t3PinUy = (double)(hatchery.Position.Y - ta.Position.Y);
                var t3PinUlen = Math.Sqrt(t3PinUx * t3PinUx + t3PinUy * t3PinUy);
                t3PinUx /= t3PinUlen;
                t3PinUy /= t3PinUlen;
                var t3PinChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t3PinUx * Math.Cos(t3PinTheta) - t3PinUy * Math.Sin(t3PinTheta)));
                var t3PinChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t3PinUx * Math.Sin(t3PinTheta) + t3PinUy * Math.Cos(t3PinTheta)));
                var w3PinBook = new List<WorkerInstruction>
                {
                    MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: f0 hug (bursts ride it)
                    MoveRow(ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealT3MoveFrame), // 1: f17 position on T1 (--brst3move)
                    HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: T1's hf43 = its flip-3
                };
                // 3: entry gather — fires at T1's FLIP+2 (row 2 passes at
                // hf43 = flip-3, so rf=5), tol=0 so the position gate can
                // never fire it early from the rim. Two measured laws drive
                // this: the wander law (an 1183 waiter present AT the
                // partner's flip fails its acquire and gets re-pathed —
                // post-flip arrivals engage in ~2f instead), and the brs_pool1
                // cascade: a position-gated entry gather fired at T1's hf43
                // (f63) while T1 was still the active harvester, so the next
                // hf-Wait (T3's flip wait) read T1's count and passed the same
                // frame — rows 5/6/7 fired 50f early, the executor's
                // lost-tread self-heal burned the distance Return on a
                // no-cargo worker (the grind move had dropped at f41), and the
                // pin never formed. Firing at flip+2 makes T3 the active
                // harvester before its flip wait evaluates.
                var t3PinEntry = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // 3: engage just after T1's flip
                t3PinEntry.RelativeFrame = 5;
                w3PinBook.Add(t3PinEntry);
                w3PinBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: T3's own hf43 (its flip-3)
                var t3PinFlipMove = MoveRow(t3PinRpX, t3PinRpY, -1);
                t3PinFlipMove.Queue = true;
                t3PinFlipMove.NoCondition = true;
                w3PinBook.Add(t3PinFlipMove);                            // 5: queued flip move
                w3PinBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                var t3HugMove = MoveRow(poolOx, poolOy, -1);
                t3HugMove.Queue = true;
                t3HugMove.NoCondition = true;
                w3PinBook.Add(t3HugMove);                                // 7: the PIN — grind-park on TA's rim ON THE BURST LINE (the orange point, owner 2026-12-02 02:47) as a COLLISIONABLE body for T1's cycle-2 burst
                w3PinBook.Add(new WorkerInstruction                      // 8: hold the pin until T1's flip empties TA
                {
                    InstructionSet = Set,
                    Command = WorkerInstructionCommand.Wait,
                    TargetId = ta.UnitTag,
                    HarvestReleaseGate = true,
                    HarvestReleaseFreeOnly = true,
                });
                var t3ReGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // 9: delayed re-gather once the burst body clears
                t3ReGather.RelativeFrame = Settings.BlackrockSwTealT3GatherDelay;
                w3PinBook.Add(t3ReGather);
                var t3PinLoopStart = w3PinBook.Count;
                w3PinBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 10: solo loop start
                var t3PinLoopFlip = MoveRow(t3PinRpX, t3PinRpY, -1);
                t3PinLoopFlip.Queue = true;
                t3PinLoopFlip.NoCondition = true;
                w3PinBook.Add(t3PinLoopFlip);                            // 11: queued flip move
                w3PinBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 12
                var t3PinChainMove = MoveRow(t3PinChainX, t3PinChainY, -1);
                t3PinChainMove.Queue = true;
                t3PinChainMove.NoCondition = true;
                w3PinBook.Add(t3PinChainMove);                           // 13: queued chain move-thru
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var t3PinGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    t3PinGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w3PinBook.Add(t3PinGather);                          // 14
                }
                else
                {
                    var t3PinGather = GatherRow(ta.UnitTag, -1);
                    t3PinGather.Queue = true;
                    w3PinBook.Add(t3PinGather);
                }
                w3PinBook.Add(JumpRow(t3PinLoopStart));                  // 15
                SeedBook(w1.UnitTag, w3PinBook, relativeFrame, "W1");
            }
            else if (Settings.BlackrockSwTealPoolT3 && Settings.BlackrockSwTealT3 && !Settings.BlackrockSwTealPool340)
            {
                // --brspool3 T3 builder book (owner spec 2026-12-02 04:36
                // "lets test mining another set with T3 as the Pool Builder
                // ... and we get the next available Pool timing"): same
                // entry as the pin book (f0 hug, f17 onto TA, engage at T1's
                // flip+2), ONE steady cycle, then the SWING chain — the
                // cycle-2 chain move-thru aims 0.528 PAST the rim on the
                // TA->G burst line so the engine's rim contact lands at the
                // YELLOW point ("mining on the line that it wants to burst
                // away on"; the hf trigger is DISABLED — T1 has flipped and
                // left TA by then, and an early fire lands the engine's
                // N face instead). The swing move carries --brst3pooldelay
                // so the cycle-2 flip lands AFTER T1's pin parks (T1
                // deposits its second set, then walks the pin while T3 waits
                // at the dock). Cycle 2 is the pool run — the --brspool W2
                // legs verbatim: hf43 Wait, the burst move-thru QUEUED
                // behind the gather to B (manifests on the flip, clipping
                // T1's parked pin body), the deposit-circle return (center
                // distance 2.75 + --brspoolretd — deposit "the very next
                // frame"), the queued thru 0.528 past the pool, and the
                // snap. The book ends at the pool (telemetry only).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                var (t3PoolRpX, t3PoolRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                var w3PoolBook = new List<WorkerInstruction>
                {
                    MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: f0 hug (bursts ride it)
                    MoveRow(ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealT3MoveFrame), // 1: f17 position on T1 (--brst3move)
                    HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: T1's hf43 = its flip-3
                };
                // 3: entry gather — fires at T1's FLIP+2 (the pool1 cascade
                // law; see the pin book's comment above).
                var t3PoolEntry = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0);
                t3PoolEntry.RelativeFrame = 5;
                w3PoolBook.Add(t3PoolEntry);
                w3PoolBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: T3's own hf43 (set 1)
                var t3PoolFlipMove = MoveRow(t3PoolRpX, t3PoolRpY, -1);
                t3PoolFlipMove.Queue = true;
                t3PoolFlipMove.NoCondition = true;
                w3PoolBook.Add(t3PoolFlipMove);                          // 5: queued flip move
                w3PoolBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                var t3SwingMove = MoveRow(poolChainThruX, poolChainThruY, Settings.BlackrockSwTealPoolT3ChainDelay); // 7: delayed swing chain (frame floor after the return fires — the flip must land after T1's pin parks)
                w3PoolBook.Add(t3SwingMove);
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var t3SwingGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.528 + 0.1); // 8: fires on the swing; hf trigger disabled
                    t3SwingGather.RequireHarvestFrames = -1;
                    w3PoolBook.Add(t3SwingGather);
                }
                else
                {
                    var t3SwingGather = GatherRow(ta.UnitTag, -1);
                    t3SwingGather.Queue = true;
                    w3PoolBook.Add(t3SwingGather);
                }
                w3PoolBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 9: T3's own hf43 (set 2)
                var t3BurstMove = MoveRow(poolBx, poolBy, -1);
                t3BurstMove.Queue = true;
                t3BurstMove.NoCondition = true;
                w3PoolBook.Add(t3BurstMove);                             // 10: the burst move-thru — manifests at the flip, clips T1's parked pin body
                w3PoolBook.Add(DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist)); // 11: deposit-circle gate — deposit the very next frame
                var t3ThruMove = MoveRow(poolThruX, poolThruY, -1);
                t3ThruMove.Queue = true;
                t3ThruMove.NoCondition = true;
                w3PoolBook.Add(t3ThruMove);                              // 12: thru 0.528 past the pool
                var t3SnapMove = MoveRow(poolPx, poolPy, -1);
                t3SnapMove.PositionTolerance = 0.25f;
                w3PoolBook.Add(t3SnapMove);                              // 13: snap one frame before arrival
                SeedBook(w1.UnitTag, w3PoolBook, relativeFrame, "W1");
            }
            else if (Settings.BlackrockSwTealPool340 && Settings.BlackrockSwTealT3)
            {
                // --brspool340 T3 EMPTY-pin book (owner canon 2026-12-07
                // 19:08: "a worker does not wait at a mineral with cargo to
                // bump a worker that just started harvesting — that is not
                // a pin and burst"; supersedes the 2026-12-02 10:57
                // with-cargo pin). T3 mines two sets on the partnered legs,
                // then at its set-2 flip: the queued FLIP MOVE carries it
                // hatchery-ward, the distance return DEPOSITS the cargo
                // (~flip+35), and only then the pin move (queued behind the
                // return, empty) walks T3 to the orange point and parks it
                // SOLID >= ~9f before T1's set-3 manifest. The release is
                // T1's set-3 hf43 wait (arms while T3 walks, can only read
                // T1's count) + the proven +28 re-gather (kick+10 window
                // law: the pin body must not go harvest-state at the
                // manifest). The set-2 cargo banks ~f262 instead of f330 —
                // earlier, and the pool ladder (T1's set-3 kick) is
                // unchanged.
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                var (t3p3RpX, t3p3RpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                var p3Theta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var p3Ux = (double)(hatchery.Position.X - ta.Position.X);
                var p3Uy = (double)(hatchery.Position.Y - ta.Position.Y);
                var p3Ulen = Math.Sqrt(p3Ux * p3Ux + p3Uy * p3Uy);
                p3Ux /= p3Ulen;
                p3Uy /= p3Ulen;
                var t3p3ChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (p3Ux * Math.Cos(p3Theta) - p3Uy * Math.Sin(p3Theta)));
                var t3p3ChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (p3Ux * Math.Sin(p3Theta) + p3Uy * Math.Cos(p3Theta)));
                // --brst3walk (owner spec 2026-12-03 15:52 "Have T3
                // Mineral Walk to TA then Test F1 to 6 Move to TA Move
                // thru"): row 0 becomes a f0 MINERAL WALK to TA
                // (harvest-state, transparent — the hug's MOVE burst T3
                // off the morphing larva and broke the Teal bump,
                // 2026-12-02 16:01); row 1's move-thru onto TA rides
                // --brst3move (swept f1-f6).
                var w3p3Book = new List<WorkerInstruction>
                {
                    Settings.BlackrockSwTealT3Walk ? GatherRow(ta.UnitTag, 0) : MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: f0 hug (or f0 TA mineral walk with --brst3walk)
                    MoveRow(ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealT3MoveFrame), // 1: position on T1 (--brst3move)
                    HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: T1's hf43 = its flip-3
                };
                var t3p3Entry = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // 3: engage just after T1's flip (the pool1 cascade law)
                t3p3Entry.RelativeFrame = 5;
                w3p3Book.Add(t3p3Entry);
                w3p3Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: T3's own hf43 (set 1)
                var t3p3Flip1 = MoveRow(t3p3RpX, t3p3RpY, -1);
                t3p3Flip1.Queue = true;
                t3p3Flip1.NoCondition = true;
                w3p3Book.Add(t3p3Flip1);                             // 5: queued flip move
                w3p3Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                var t3p3ChainMove = MoveRow(t3p3ChainX, t3p3ChainY, -1);
                t3p3ChainMove.Queue = true;
                t3p3ChainMove.NoCondition = true;
                w3p3Book.Add(t3p3ChainMove);                         // 7: queued chain move-thru (set 2)
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var t3p3Gather1 = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    t3p3Gather1.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w3p3Book.Add(t3p3Gather1);                       // 8
                }
                else
                {
                    var t3p3Gather1q = GatherRow(ta.UnitTag, -1);
                    t3p3Gather1q.Queue = true;
                    w3p3Book.Add(t3p3Gather1q);
                }
                w3p3Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 9: T3's own hf43 (set 2)
                var t3p3Flip2 = MoveRow(t3p3RpX, t3p3RpY, -1);
                t3p3Flip2.Queue = true;
                t3p3Flip2.NoCondition = true;
                w3p3Book.Add(t3p3Flip2);                             // 10: queued flip move — departs the set-2 flip hatchery-ward CARRYING (the deposit needs a move leg)
                w3p3Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 11: distance SMART return — DEPOSITS the set-2 cargo (~flip+35)
                var t3p3PinMove = MoveRow(poolOx, poolOy, -1);
                t3p3PinMove.Queue = true;
                t3p3PinMove.NoCondition = true;
                w3p3Book.Add(t3p3PinMove);                           // 12: the EMPTY pin — queued behind the return, manifests at the deposit edge; walks to the orange point with NO CARGO, parks solid
                w3p3Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 13: T1's set-3 hf43 — holds the empty pin solid through the flip+8 manifest
                var t3p3ReGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // 14: pounce re-gather AFTER the kick window
                t3p3ReGather.RelativeFrame = 28;                     // hf43 passes ~9f pre-flip; 28 ~= flip+19 ~= kick+10
                t3p3ReGather.RequireHarvestFrames = -1;              // hf trigger OFF
                w3p3Book.Add(t3p3ReGather);
                var t3p3LoopStart = w3p3Book.Count;
                w3p3Book.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 15: solo loop
                var t3p3LoopFlip = MoveRow(t3p3RpX, t3p3RpY, -1);
                t3p3LoopFlip.Queue = true;
                t3p3LoopFlip.NoCondition = true;
                w3p3Book.Add(t3p3LoopFlip);
                w3p3Book.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                var t3p3LoopChainMove = MoveRow(t3p3ChainX, t3p3ChainY, -1);
                t3p3LoopChainMove.Queue = true;
                t3p3LoopChainMove.NoCondition = true;
                w3p3Book.Add(t3p3LoopChainMove);
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var t3p3LoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    t3p3LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w3p3Book.Add(t3p3LoopGather);
                }
                else
                {
                    var t3p3LoopGatherQ = GatherRow(ta.UnitTag, -1);
                    t3p3LoopGatherQ.Queue = true;
                    w3p3Book.Add(t3p3LoopGatherQ);
                }
                w3p3Book.Add(JumpRow(t3p3LoopStart));
                SeedBook(w1.UnitTag, w3p3Book, relativeFrame, "W1");
            }
            else if (Settings.BlackrockSwTealPool388 && Settings.BlackrockSwTealT3)
            {
                // --brspool388 T3 BUILDER book (owner spec 2026-12-08 07:19
                // "Change the Pool Builder to T3 and miner one more
                // Mineral"): the 340 T1-builder shape with the roles swapped
                // — entry (f0 walk/hug + --brst3move position + engage at
                // T1's flip+2), set 1 on champion legs, set 2 on champion
                // legs (THE one more mineral vs the 292 builder book), set 3
                // on the SWING chain so it lands ON the TA->G burst line, and
                // the pool run at T3's THIRD flip: the burst move to B
                // manifests at the flip clipping T1's parked empty pin, the
                // deposit-circle return (2.75 + --brspoolretd) deposits the
                // very next frame, then the queued thru 0.528 past the pool
                // and the snap. The book ends at the pool (telemetry only).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                var (t3bRpX, t3bRpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                var t3bTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var t3bUx = (double)(hatchery.Position.X - ta.Position.X);
                var t3bUy = (double)(hatchery.Position.Y - ta.Position.Y);
                var t3bUlen = Math.Sqrt(t3bUx * t3bUx + t3bUy * t3bUy);
                t3bUx /= t3bUlen;
                t3bUy /= t3bUlen;
                var t3bChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t3bUx * Math.Cos(t3bTheta) - t3bUy * Math.Sin(t3bTheta)));
                var t3bChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t3bUx * Math.Sin(t3bTheta) + t3bUy * Math.Cos(t3bTheta)));
                var w3bBook = new List<WorkerInstruction>
                {
                    Settings.BlackrockSwTealT3Walk ? GatherRow(ta.UnitTag, 0) : MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: f0 hug (or f0 TA mineral walk with --brst3walk)
                    MoveRow(ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealT3MoveFrame), // 1: position on T1 (--brst3move)
                    HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: T1's hf43 = its flip-3
                };
                var t3bEntry = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, 0); // 3: engage just after T1's flip (the pool1 cascade law)
                t3bEntry.RelativeFrame = 5;
                w3bBook.Add(t3bEntry);
                for (var t3bCycle = 0; t3bCycle < 1; t3bCycle++)
                {
                    // ONE champion cycle — its legs engage set 2 (the wait
                    // reads set 1 -> flip 1). The one more mineral vs the
                    // 292 builder book is this champion cycle itself: 292
                    // swung straight onto set 2 and ran the pool at flip 2.
                    w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var t3bFlip = MoveRow(t3bRpX, t3bRpY, -1);
                    t3bFlip.Queue = true;
                    t3bFlip.NoCondition = true;
                    w3bBook.Add(t3bFlip);
                    w3bBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var t3bChain = MoveRow(t3bChainX, t3bChainY, -1);
                    t3bChain.Queue = true;
                    t3bChain.NoCondition = true;
                    w3bBook.Add(t3bChain);
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var t3bGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        t3bGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w3bBook.Add(t3bGather);
                    }
                    else
                    {
                        var t3bGatherQ = GatherRow(ta.UnitTag, -1);
                        t3bGatherQ.Queue = true;
                        w3bBook.Add(t3bGatherQ);
                    }
                }
                // Flip 2 legs — the SWING chain puts set 3 ON the burst line
                // (hf trigger -1: T1 has deposited set 3 and is walking the
                // pin; an early fire lands the engine's N face — 340 cycle-2
                // law). No frame floor: T1's pin parks during set 3, after
                // the swing lands (340 gave its swing no delay either).
                w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // set 2 -> flip 2
                var t3bFlip2 = MoveRow(t3bRpX, t3bRpY, -1);
                t3bFlip2.Queue = true;
                t3bFlip2.NoCondition = true;
                w3bBook.Add(t3bFlip2);
                w3bBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                var t3bSwing = MoveRow(poolChainThruX, poolChainThruY, -1);
                t3bSwing.Queue = true;
                t3bSwing.NoCondition = true;
                w3bBook.Add(t3bSwing);
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var t3bSwingGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.528 + 0.1);
                    t3bSwingGather.RequireHarvestFrames = -1;
                    w3bBook.Add(t3bSwingGather);
                }
                else
                {
                    var t3bSwingGatherQ = GatherRow(ta.UnitTag, -1);
                    t3bSwingGatherQ.Queue = true;
                    w3bBook.Add(t3bSwingGatherQ);
                }
                if (!Settings.BlackrockSwTealPool388T1Build)
                {
                if (Settings.BlackrockSwTealPool388T3Late)
                {
                    // --brspool388t3late (owner spec 2026-12-09 13:10 "lets
                    // try that one set later with T3 as the builder"): ONE
                    // more champion cycle before the pool run — set 4 on the
                    // champion legs verbatim (the t3bCycle body shape), so
                    // the pool run below departs T3's FLIP 4 instead of its
                    // flip 3. The bank-200 Wait below then passes at the
                    // dock (the kept-egg bank of 200 is already in by T3's
                    // flip 4) instead of holding T3 at the site.
                    w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // set 3 -> flip 3 (champion cycle, NOT the pool run)
                    var t3bLateFlip = MoveRow(t3bRpX, t3bRpY, -1);
                    t3bLateFlip.Queue = true;
                    t3bLateFlip.NoCondition = true;
                    w3bBook.Add(t3bLateFlip);
                    w3bBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var t3bLateChain = MoveRow(t3bChainX, t3bChainY, -1);
                    t3bLateChain.Queue = true;
                    t3bLateChain.NoCondition = true;
                    w3bBook.Add(t3bLateChain);
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var t3bLateGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        t3bLateGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w3bBook.Add(t3bLateGather);
                    }
                    else
                    {
                        var t3bLateGatherQ = GatherRow(ta.UnitTag, -1);
                        t3bLateGatherQ.Queue = true;
                        w3bBook.Add(t3bLateGatherQ);
                    }
                }
                // Flip 3 (flip 4 under --brspool388t3late) — the pool run (pool8 legs verbatim).
                w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // set 3 -> flip 3
                var t3bBurst = MoveRow(poolBx, poolBy, -1);
                t3bBurst.Queue = true;
                t3bBurst.NoCondition = true;
                w3bBook.Add(t3bBurst);                             // the burst — manifests at the flip, clips T1's parked empty pin
                w3bBook.Add(DistanceReturnRowAt(ta.UnitTag, hatchery.Position.X, hatchery.Position.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist)); // deposit-circle gate — the very next frame
                var t3bThru = MoveRow(poolThruX, poolThruY, -1);
                t3bThru.Queue = true;
                t3bThru.NoCondition = true;
                w3bBook.Add(t3bThru);                              // thru 0.528 past the pool
                var t3bSnap = MoveRow(poolPx, poolPy, -1);
                t3bSnap.PositionTolerance = 0.25f;
                w3bBook.Add(t3bSnap);                              // snap one frame before arrival
                if (Settings.BlackrockSwTealPool388Stay)
                {
                    // --brspool388stay (owner spec 2026-12-08 13:32 "T3 will
                    // build the pool on Arrival"): the telemetry-only book
                    // becomes a real build — the executor's BuildSpawningPool
                    // row resolves the pool site from map data and issues
                    // BUILD_SPAWNINGPOOL the frame the snap completes.
                    // Owner spec 2026-12-09 07:37 "Make the pool build at
                    // 200": a mineral-gated Wait row (the B2-pool precedent —
                    // a gated build row holds forever, no frame/ability/
                    // point signature, brs_pool388_stay1) holds the build
                    // until the bank reaches 200, replacing the old
                    // RequireFrame=390 absolute gate. The snap row in front
                    // parks T3 at the site first, so the Wait becomes current
                    // only at the dock: champion bank 200 from f349 (the
                    // set-3 deposit) -> build fires at the f384-385 dock
                    // instead of f390; a no-cancel bank (f440, brs_pool388_
                    // nocancel) now HOLDS to f440 instead of fizzling at
                    // f390 on 170 minerals (the frame gate issued the build
                    // with insufficient bank and the row consumed, pool
                    // never built).
                    w3bBook.Add(new WorkerInstruction
                    {
                        InstructionSet = Set,
                        Command = WorkerInstructionCommand.Wait,
                        RequireMinerals = 200,
                    });                                        // bank gate — the 200th mineral
                    w3bBook.Add(new WorkerInstruction
                    {
                        InstructionSet = Set,
                        Command = WorkerInstructionCommand.BuildSpawningPool,
                        // NoCondition: the executor's own build-morph category
                        // (manager ~2945 "mineral walks, build morphs ... pass
                        // every gate") — a gated build row holds forever (the
                        // f384 stall measured brs_pool388_stay1: no frame,
                        // ability, or point signature on a BuildSpawningPool
                        // row, so the pass gate never opened and T3 stood
                        // orderless at the site).
                        // Queue=true (measured brs_pool388_bank200): the bank
                        // Wait passes in the snap row's SAME-FRAME cascade
                        // (T3 0.16u out, orders=[16]) — an interrupting
                        // q=false build issued mid-cascade fizzles (bank never
                        // spent, no structure, T3 idle at f385). Queued, the
                        // build chains behind the snap move and activates the
                        // frame T3 lands: structure ~f385, the earliest the
                        // 200-bank build can physically start.
                        NoCondition = true,
                        Queue = true,
                    });                                            // the real pool build
                }
                }
                else
                {
                    // --brspool388t1build (owner spec 2026-12-09 10:42):
                    // T1 is the builder — T3 NEVER peels. Sets 3 and 4 on
                    // the champion legs (set 4 is the pair's "one more
                    // time"), then the infinite champion loop on TA (the
                    // t1Loop body shape — hf-gated queued flip move,
                    // distance return, queued chain move-thru, gated
                    // gather, Jump).
                    for (var t3tCycle = 0; t3tCycle < 2; t3tCycle++)
                    {
                        w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                        var t3tFlip = MoveRow(t3bRpX, t3bRpY, -1);
                        t3tFlip.Queue = true;
                        t3tFlip.NoCondition = true;
                        w3bBook.Add(t3tFlip);
                        w3bBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                        var t3tChain = MoveRow(t3bChainX, t3bChainY, -1);
                        t3tChain.Queue = true;
                        t3tChain.NoCondition = true;
                        w3bBook.Add(t3tChain);
                        if (Settings.BlackrockSwTealNoDecel)
                        {
                            var t3tGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                            t3tGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                            w3bBook.Add(t3tGather);
                        }
                        else
                        {
                            var t3tGatherQ = GatherRow(ta.UnitTag, -1);
                            t3tGatherQ.Queue = true;
                            w3bBook.Add(t3tGatherQ);
                        }
                    }
                    var t3tLoopStart = w3bBook.Count;
                    w3bBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var t3tLoopFlip = MoveRow(t3bRpX, t3bRpY, -1);
                    t3tLoopFlip.Queue = true;
                    t3tLoopFlip.NoCondition = true;
                    w3bBook.Add(t3tLoopFlip);
                    w3bBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var t3tLoopChain = MoveRow(t3bChainX, t3bChainY, -1);
                    t3tLoopChain.Queue = true;
                    t3tLoopChain.NoCondition = true;
                    w3bBook.Add(t3tLoopChain);
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var t3tLoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        t3tLoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w3bBook.Add(t3tLoopGather);
                    }
                    else
                    {
                        var t3tLoopGatherQ = GatherRow(ta.UnitTag, -1);
                        t3tLoopGatherQ.Queue = true;
                        w3bBook.Add(t3tLoopGatherQ);
                    }
                    w3bBook.Add(JumpRow(t3tLoopStart));
                }
                SeedBook(w1.UnitTag, w3bBook, relativeFrame, "W1");
            }
            else if (t3Partner)
            {
                // W3's book references TA — its MiningTargets must list TA
                // for the Harvest/Return point resolution (same contract as
                // W1/W2).
                RewriteTargets(assigned, w1.UnitTag, hatchTag, new[] { ta });
                var (t3RpX, t3RpY) = HatcheryReturnPoint(ta.Position, hatchery.Position);
                var t3Theta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var t3Ux = (double)(hatchery.Position.X - ta.Position.X);
                var t3Uy = (double)(hatchery.Position.Y - ta.Position.Y);
                var t3Ulen = Math.Sqrt(t3Ux * t3Ux + t3Uy * t3Uy);
                t3Ux /= t3Ulen;
                t3Uy /= t3Ulen;
                var t3ChainX = (float)(ta.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (t3Ux * Math.Cos(t3Theta) - t3Uy * Math.Sin(t3Theta)));
                var t3ChainY = (float)(ta.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (t3Ux * Math.Sin(t3Theta) + t3Uy * Math.Cos(t3Theta)));
                var w3PartnerBook = new List<WorkerInstruction>
                {
                    MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: f0 hug (bursts ride it)
                    MoveRow(ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealT3MoveFrame), // 1: f17 position on T1 (--brst3move)
                    HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: wait for just before T1's flip
                    DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol), // 3: mineral walk in
                };
                var t3LoopStart = w3PartnerBook.Count;
                w3PartnerBook.Add(HarvestFramesWaitRow(ta.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: loop start
                var t3FlipMove = MoveRow(t3RpX, t3RpY, -1);
                t3FlipMove.Queue = true;
                t3FlipMove.NoCondition = true;
                w3PartnerBook.Add(t3FlipMove);                            // 5: queued flip move
                w3PartnerBook.Add(DistanceReturnRow(ta.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                var t3ChainMove = MoveRow(t3ChainX, t3ChainY, -1);
                t3ChainMove.Queue = true;
                t3ChainMove.NoCondition = true;
                w3PartnerBook.Add(t3ChainMove);                           // 7: queued chain move-thru
                if (Settings.BlackrockSwTealNoDecel)
                {
                    // Same partner mineral-walk trigger as T1's loop gather
                    // (owner spec 2026-12-01 18:09) — T3 mineral-walks in
                    // just before T1's flip.
                    var t3LoopGather = DistanceGatherRow(ta.UnitTag, ta.Position.X, ta.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    t3LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w3PartnerBook.Add(t3LoopGather); // 8
                }
                else
                {
                    var t3Gather = GatherRow(ta.UnitTag, -1);
                    t3Gather.Queue = true;
                    w3PartnerBook.Add(t3Gather);
                }
                w3PartnerBook.Add(JumpRow(t3LoopStart));
                SeedBook(w1.UnitTag, w3PartnerBook, relativeFrame, "W1");
            }
            else
            {
                var w3Book = new List<WorkerInstruction>
                {
                    MoveRow(hatchery.Position.X + 2f, hatchery.Position.Y, 0), // 0: 2u east of H1
                    FrameWait(Settings.BlackrockSwTealSuicideFrame), // 1: hold to the suicide frame
                    AttackRow(hatchTag),                      // 2: terminal suicide
                };
                SeedBook(w1.UnitTag, w3Book, relativeFrame, "W1");
            }

            if (Settings.BlackrockSwTealFlip)
            {
                flipDesc = $"taRp={flipTaRpDesc} taThru={flipTaThruDesc} tbStand={flipTbStandDesc} tbRp={flipTbRpDesc}";
            }

            // --brs13pool (owner spec 2026-12-02 13:22 "We will add W4 and
            // W5 in now"): W4 (S1) + W5 (S3) leave the suicide squad and
            // pair-mine SA. W4 "will mine SA first using all that we have
            // learned" — T1's whole champion book transplanted to SA: f0
            // mineral walk ("BA,YB, or YA for the best angle. My guess is
            // YA" — --brsw4walk, default YA), f7 MOVE to SA's exact x,y
            // (the --brsmove frame), f18 SMART (the --brstasmart frame),
            // then the steady loop: hf43 Wait -> queued flip move to the
            // 0.528-inside-hatchery return point on the SA line -> distance
            // return -> queued chain move-thru at the -30deg champion angle
            // -> gated gather (partner-hf mineral-walk trigger) -> Jump.
            var sPair = Settings.BlackrockSwTeal13Pool && t1Loop;
            if (sPair)
            {
                // --brsw4farwalk: the f0 walk target is the far mineral —
                // it must ride W4's MiningTargets so the walk row resolves
                // its Harvest point (same contract as the main-mineral walk).
                // --brs13t4 (owner spec 2026-12-03 04:53): the far walk
                // moves to W5 — W4 walks the --brsw4walk mineral exactly as
                // in the plain morph variant.
                var w4FarActive = w4FarMineral != null && !Settings.BlackrockSwTeal13T4;
                var w4WalkTarget = w4FarActive ? w4FarMineral : w4WalkMineral;
                // --brss1egg (owner spec 2026-12-04 10:31 "moving S1 slightly
                // closer to SA than the Egg when it gets created should burst
                // it in SA's general direction. I think Giving it a Move thru
                // on SA and A new egg on frame N should work"): replaces W4's
                // whole champion book. S1 HOLDS its f0 cell (already ~0.25u
                // SA-side of the larva that becomes the cycle's West egg) and
                // fires a collision-enabled move-THRU 0.528 inside SA's rim
                // the frame the West egg appears (measured: cancelat N + 4,
                // brs_13t4_cycle1) — the egg-creation overlap is the burst
                // probe; a mid-flight distance-gated SMART closes on SA.
                // Requires --brs13t4cycle + --brs13t4cancelat=N.
                // S1's SA return point + chain move-thru point — hoisted
                // above the --brss1egg branch: the W5/W7 partner books
                // below reuse them.
                var (s1RpX, s1RpY) = HatcheryReturnPoint(sa.Position, hatchery.Position);
                var s1Theta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                var s1Ux = (double)(hatchery.Position.X - sa.Position.X);
                var s1Uy = (double)(hatchery.Position.Y - sa.Position.Y);
                var s1Ulen = Math.Sqrt(s1Ux * s1Ux + s1Uy * s1Uy);
                s1Ux /= s1Ulen;
                s1Uy /= s1Ulen;
                var s1ChainX = (float)(sa.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (s1Ux * Math.Cos(s1Theta) - s1Uy * Math.Sin(s1Theta)));
                var s1ChainY = (float)(sa.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (s1Ux * Math.Sin(s1Theta) + s1Uy * Math.Cos(s1Theta)));
                var s1EggActive = Settings.BlackrockSwTealS1Egg
                    && Settings.BlackrockSwTeal13T4Cycle
                    && Settings.BlackrockSwTeal13T4CancelAt >= 0;
                if (Settings.BlackrockSwTealS1Egg && !s1EggActive)
                {
                    Console.WriteLine("[BLACKROCK-SW-TEAL S1-EGG] --brss1egg requires --brs13t4cycle + --brs13t4cancelat=N — W4 keeps the champion book");
                }
                if (s1EggActive)
                {
                    RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { sa });
                    var s1eHoldX = Settings.BlackrockSwTealS1EggX >= 0 ? Settings.BlackrockSwTealS1EggX : w4.Position.X;
                    var s1eHoldY = Settings.BlackrockSwTealS1EggY >= 0 ? Settings.BlackrockSwTealS1EggY : w4.Position.Y;
                    var s1eDx = (double)sa.Position.X - w4.Position.X;
                    var s1eDy = (double)sa.Position.Y - w4.Position.Y;
                    var s1eLen = Math.Sqrt(s1eDx * s1eDx + s1eDy * s1eDy);
                    s1eDx /= s1eLen;
                    s1eDy /= s1eLen;
                    var s1eThruX = (float)(sa.Position.X + (0.75 - 0.528) * s1eDx);
                    var s1eThruY = (float)(sa.Position.Y + (0.75 - 0.528) * s1eDy);
                    var s1eEggFrame = Settings.GetRelativeFrame(_t4CancelTraceStart + Settings.BlackrockSwTeal13T4CancelAt + 4);
                    var w4EggBook = new List<WorkerInstruction>
                    {
                        MoveRow(s1eHoldX, s1eHoldY, 0), // 0: hold SA-side of the larva spot
                        MoveRow(s1eThruX, s1eThruY, s1eEggFrame), // 1: move-thru 0.528 inside SA's rim the frame the West egg appears
                    };
                    // Row 2's RelativeFrame=999999 (measured brs_s1egg1):
                    // the frame-gated thru move leaves CurrentAbilityId=-1
                    // the frame it fires on — a RelativeFrame=-1
                    // position-gated Gather behind it trips the lost-tread
                    // self-heal (RelativeFrame<0 + no current order) and the
                    // SMART fired 3.1u out at f12, the book exhausted, and
                    // S1 parked 1.16u off SA forever. The huge frame skips
                    // the heal; the position gate still fires the SMART
                    // mid-flight on rim contact.
                    var s1eGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealS1EggGate); // 2: mid-flight SMART on rim contact (--brss1egggate)
                    s1eGather.RelativeFrame = 999999;
                    w4EggBook.Add(s1eGather);
                    SeedBook(w4.UnitTag, w4EggBook, relativeFrame, "W4");
                }
                else
                { // flat body: the champion W4 book below keeps its original indentation
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { w4WalkTarget, sa });
                var w4Book = new List<WorkerInstruction>
                {
                    GatherRow(w4WalkTarget.UnitTag, 0), // 0: f0 mineral walk (--brsw4walk target, default YA; --brsw4farwalk far mineral when set)
                };
                if (Settings.BlackrockSwTeal13PoolMorph)
                {
                    // Move-THRU opener (owner spec 2026-12-02 15:07 "First
                    // give S1 a move thru so that it reaches SA asap"): f7
                    // move to 0.528 INSIDE SA's rim on the measured f7
                    // approach line (brs_13pool2: W4 at (15.262,13.629) on
                    // f7). Rim contact is 0.75 from center, so 0.528 past
                    // the rim = 0.222 from center ON THE APPROACH SIDE —
                    // brs_13morph1 lesson: aiming 0.528 past the CENTER
                    // routed the engine around the west side of the
                    // mineral, the SMART fired f44, and S1 mined the
                    // backside (13.78,9.70). The distance-gated SMART on
                    // SA's center fires mid-flight at D = 0.528 +
                    // --brsgatetol — no deceleration leg.
                    var s1F7X = 15.262;
                    var s1F7Y = 13.629;
                    var s1ThruDx = (double)sa.Position.X - s1F7X;
                    var s1ThruDy = (double)sa.Position.Y - s1F7Y;
                    var s1ThruLen = Math.Sqrt(s1ThruDx * s1ThruDx + s1ThruDy * s1ThruDy);
                    s1ThruDx /= s1ThruLen;
                    s1ThruDy /= s1ThruLen;
                    var s1ThruX = (float)(sa.Position.X + (0.75 - 0.528) * s1ThruDx);
                    var s1ThruY = (float)(sa.Position.Y + (0.75 - 0.528) * s1ThruDy);
                    // --brsw4farwalk: "mineral walk S1 for 5 frames then
                    // change to a move thru SA on frame 6" — the far-walk
                    // variant cuts at --brsw4samove (default 6), not the
                    // --brsmove frame. NOTE the thru anchor (15.262,13.629)
                    // was measured on the YA-walk f7 approach (brs_13pool2);
                    // off the M42-E12 walk the approach line differs — the
                    // anchor may need re-measuring from this variant's
                    // telemetry.
                    w4Book.Add(MoveRow(s1ThruX, s1ThruY, w4FarActive ? Settings.BlackrockSwTealW4SaMoveFrame : Settings.BlackrockSwTealT1TaMoveFrame)); // 1: f7 (f6 far-walk) move-THRU 0.528 inside SA's rim
                    w4Book.Add(DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, 0.528 + Settings.BlackrockSwTealGatherGateTol)); // 2: mid-flight SMART
                }
                else
                {
                    w4Book.Add(MoveRow(sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealT1TaMoveFrame)); // 1: move to SA x,y on the --brsmove frame
                    w4Book.Add(GatherRow(sa.UnitTag, Settings.BlackrockSwTealTaSmartFrame)); // 2: SMART SA on the --brstasmart frame
                }
                // --brs13t4 (owner spec 2026-12-03 04:53 "When W4 flips ...
                // W4 Move thru to position it on top of 13-T4"): cycle 1's
                // flip leg is replaced — hf43 wait, then a queued move-THRU
                // onto the EGG's position (a collision-enabled MOVE: the
                // bump off the Morph the walk-transparency probe showed a
                // walk can never produce), the distance return (the egg is
                // ~0.83u from SA's return point — inside D), the queued
                // chain, and the gated gather; cycles 2+ run the normal
                // loop below.
                if (Settings.BlackrockSwTeal13T4 && _t4Tag != 0)
                {
                    w4Book.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // cycle-1: hf43
                    var s1EggMove = MoveRow(_t4X, _t4Y, -1);
                    s1EggMove.Queue = true;
                    s1EggMove.NoCondition = true;
                    w4Book.Add(s1EggMove);                            // cycle-1: queued flip move-thru ONTO the 13-T4 egg
                    w4Book.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // cycle-1: distance return
                    var s1EggChain = MoveRow(s1ChainX, s1ChainY, -1);
                    s1EggChain.Queue = true;
                    s1EggChain.NoCondition = true;
                    w4Book.Add(s1EggChain);                           // cycle-1: queued chain move-thru
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var s1EggGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        s1EggGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w4Book.Add(s1EggGather);                      // cycle-1: gated gather
                    }
                    else
                    {
                        var s1EggGatherQ = GatherRow(sa.UnitTag, -1);
                        s1EggGatherQ.Queue = true;
                        w4Book.Add(s1EggGatherQ);
                    }
                }
                var s1LoopStart = w4Book.Count;
                w4Book.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 3: loop start — hf43
                var s1FlipMove = MoveRow(s1RpX, s1RpY, -1);
                s1FlipMove.Queue = true;
                s1FlipMove.NoCondition = true;
                w4Book.Add(s1FlipMove);                               // 4: queued flip move
                w4Book.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // 5
                var s1ChainMove = MoveRow(s1ChainX, s1ChainY, -1);
                s1ChainMove.Queue = true;
                s1ChainMove.NoCondition = true;
                w4Book.Add(s1ChainMove);                              // 6: queued chain move-thru (-30deg champion)
                if (Settings.BlackrockSwTealNoDecel)
                {
                    // Same partner mineral-walk trigger as T1's loop gather
                    // (owner spec 2026-12-01 18:09) — W4 mineral-walks in
                    // just before W5's flip.
                    var s1LoopGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    s1LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w4Book.Add(s1LoopGather);                         // 7
                }
                else
                {
                    var s1LoopGatherQ = GatherRow(sa.UnitTag, -1);
                    s1LoopGatherQ.Queue = true;
                    w4Book.Add(s1LoopGatherQ);
                }
                w4Book.Add(JumpRow(s1LoopStart));
                SeedBook(w4.UnitTag, w4Book, relativeFrame, "W4");
                } // end else (!s1EggActive)

                // --brs13t4 W5 (owner spec 2026-12-03 04:53 "Mineral Walk W5
                // to M42-E12 until it is almost on top of the Morph then
                // Burst it to BB"): the far walk transfers to W5 — f0
                // mineral walk to the --brsw4farwalk mineral (transparent,
                // harvest-state: it passes THROUGH the egg, the measured
                // law), at --brsw5burst a collision-enabled MOVE to BB back
                // through the egg (the bump), then a queued gather on BB.
                // --brss3t2 (owner spec 2026-12-04 10:31 "We want to find if
                // 5-S3 can be a better T2 champion. After we have Frame N
                // Move it W SW of the Egg and Mineral Walk to M42-E12 enough
                // frames to position for a Burst move to TB"): S3 (W5) as
                // the T2 challenger. f0 MOVE to a point W-SW of the West egg
                // puts the far-mineral walk line THROUGH the egg
                // (transparent); the walk carries S3 NE past the egg; the
                // burst MOVE to TB CENTER comes back through the egg — the
                // radial eject is the boost (measured law, brs_race1: the
                // contact kick jumped 0.163 -> 0.176 instantly). Queued
                // gather on TB closes the leg.
                if (Settings.BlackrockSwTealS3T2 && w4FarMineral != null)
                {
                    RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { w4FarMineral, tb });
                    var w5T2Book = new List<WorkerInstruction>
                    {
                        MoveRow(Settings.BlackrockSwTealS3T2X, Settings.BlackrockSwTealS3T2Y, 0), // 0: f0 move W-SW of the West egg
                        GatherRow(w4FarMineral.UnitTag, Settings.BlackrockSwTealS3T2WalkFrame), // 1: mineral walk to the far mineral (transparent, over the egg)
                        MoveRow(tb.Position.X, tb.Position.Y, Settings.BlackrockSwTealS3T2BurstFrame), // 2: burst MOVE to TB back thru the egg
                    };
                    var w5T2Gather = GatherRow(tb.UnitTag, -1);
                    w5T2Gather.Queue = true;
                    w5T2Gather.NoCondition = true;
                    w5T2Book.Add(w5T2Gather);                         // 3: queued gather on TB
                    SeedBook(w5.UnitTag, w5T2Book, relativeFrame, "W5");
                }
                else if (Settings.BlackrockSwTealRace && w4FarMineral != null)
                {
                    // --brsrace (owner spec 2026-12-04 07:21): f0 MOVE East
                    // (2u, collision-enabled), then the far-mineral walk
                    // (transparent speed battery — the line passes ~0.15u S
                    // of the West egg), and at --brsraceburst a MOVE to TB
                    // CENTER: solidifies on the West egg, the radial eject
                    // is the boost (brs_13t4_cycle1: the f16 burst off the
                    // West egg jumped 0.154 -> 0.176 instantly). Queued
                    // gather on TB closes the race leg.
                    RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { w4FarMineral, tb });
                    var w5RaceBook = new List<WorkerInstruction>
                    {
                        MoveRow(w5.Position.X + 2f, w5.Position.Y, 0), // 0: f0 move East
                        GatherRow(w4FarMineral.UnitTag, Settings.BlackrockSwTealRaceWalkFrame), // 1: mineral walk to the far mineral (transparent)
                        MoveRow(tb.Position.X, tb.Position.Y, Settings.BlackrockSwTealRaceBurstFrame), // 2: burst MOVE to TB off the West egg
                    };
                    var w5TbGather = GatherRow(tb.UnitTag, -1);
                    w5TbGather.Queue = true;
                    w5TbGather.NoCondition = true;
                    w5RaceBook.Add(w5TbGather);                       // 3: queued gather on TB
                    SeedBook(w5.UnitTag, w5RaceBook, relativeFrame, "W5");
                }
                else if (Settings.BlackrockSwTealB2Race && w4FarMineral != null)
                {
                    // --brsb2race (owner spec 2026-12-05 10:22): same opener,
                    // but the bump-frame MOVE goes to the common test point
                    // 1u E / 0.75u N of BB center — arrival vs W7 decides the
                    // B2 champion. Test point only, no gather.
                    RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { w4FarMineral, bb });
                    var w5Book = new List<WorkerInstruction>
                    {
                        GatherRow(w4FarMineral.UnitTag, 0), // 0: f0 mineral walk to the far mineral (M42-E12)
                        MoveRow(bb.Position.X + 1.0f, bb.Position.Y + 0.75f, Settings.BlackrockSwTealW5BurstFrame), // 1: bump-frame MOVE to the race test point
                    };
                    SeedBook(w5.UnitTag, w5Book, relativeFrame, "W5");
                }
                else if (Settings.BlackrockSwTeal13T4 && w4FarMineral != null)
                {
                    RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { w4FarMineral, bb });
                    var w5Book = new List<WorkerInstruction>
                    {
                        GatherRow(w4FarMineral.UnitTag, 0), // 0: f0 mineral walk to the far mineral (M42-E12)
                        MoveRow(bb.Position.X, bb.Position.Y, Settings.BlackrockSwTealW5BurstFrame), // 1: burst MOVE to BB back thru the egg
                    };
                    var w5BbGather = GatherRow(bb.UnitTag, -1);
                    w5BbGather.Queue = true;
                    w5BbGather.NoCondition = true;
                    w5Book.Add(w5BbGather);                           // 2: queued gather on BB
                    SeedBook(w5.UnitTag, w5Book, relativeFrame, "W5");
                }

                // --brs13t4 W7 (owner spec 2026-12-03 04:53 "Mineral Walk W7
                // to SA when it is near SA it need to position on W4 and
                // wait to Harvest"): f0 mineral walk to SA (transit only),
                // at --brsw7park a MOVE park on SA's center (NO gather —
                // the wander law), then the proven non-morph W5-partner
                // book on SA: hf43 wait, mineral-walk in, and the flip
                // loop.
                if (Settings.BlackrockSwTeal13T4 && W7RoleActive())
                {
                    RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { sa });
                    var w7Book = new List<WorkerInstruction>();
                    // --brsb1bb (owner spec 2026-12-05 08:51 "Move B2 to the
                    // Hatchery Same as 5-S3 does for 4-S1 ... it performs the
                    // same role"): B2 hugs the hatchery (f0 MOVE to the
                    // center grinds it onto the WSW rim, ~(14.4,15.1)) as the
                    // bump body for B1's TA mineral walk — the walk line
                    // passes ~0.5u off the hug. After the hug window the
                    // same SA park + partner loop continues.
                    if (Settings.BlackrockSwTealB2Race)
                    {
                        // --brsb2race (owner spec 2026-12-05 10:22): hug for
                        // B1's bump, then at --brsw7bump (default f13, after
                        // the f12 kick lands) MOVE to the common test point
                        // 1u E / 0.75u N of BB center. Test point only.
                        w7Book.Add(MoveRow(hatchery.Position.X + Settings.BlackrockSwTealB2HugX, hatchery.Position.Y + Settings.BlackrockSwTealB2HugY, 0)); // 0: f0 hatchery hug — bump body for B1's walk
                        w7Book.Add(MoveRow(bb.Position.X + 1.0f, bb.Position.Y + 0.75f, Settings.BlackrockSwTealW7BumpFrame)); // 1: bump-frame MOVE to the race test point
                        SeedBook(w7.UnitTag, w7Book, relativeFrame, "W7");
                    }
                    else
                    {
                    if (Settings.BlackrockSwTealB1Bb)
                    {
                        w7Book.Add(MoveRow(hatchery.Position.X + Settings.BlackrockSwTealB2HugX, hatchery.Position.Y + Settings.BlackrockSwTealB2HugY, 0)); // 0: f0 hatchery hug (--brsb2hugy north offset) — bump body for B1's walk
                    }
                    else
                    {
                        w7Book.Add(GatherRow(sa.UnitTag, 0)); // 0: f0 mineral walk to SA (transit)
                    }
                    if (Settings.BlackrockSwTealB7RaceFrame >= 0)
                    {
                        // --brs7race (owner spec 2026-12-05 22:08 "Then on
                        // the Hug Burst Frame S3 and B2 race to BB"): on
                        // the hug burst frame the NE hug RELEASES — MOVE
                        // to the race test point 1u E / 0.75u N of BB
                        // center, no SA park, no partner loop.
                        w7Book.Add(MoveRow(bb.Position.X + 1.0f, bb.Position.Y + 0.75f, Settings.BlackrockSwTealB7RaceFrame)); // 1: race-release MOVE to the BB test point
                    }
                    else
                    {
                    w7Book.Add(MoveRow(sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealW7ParkFrame)); // 1: park-grind on SA (position on W4)
                    w7Book.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 2: wait for just before W4's flip
                    w7Book.Add(DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol)); // 3: mineral walk in
                    var w7LoopStart = w7Book.Count;
                    w7Book.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: loop start
                    var w7FlipMove = MoveRow(s1RpX, s1RpY, -1);
                    w7FlipMove.Queue = true;
                    w7FlipMove.NoCondition = true;
                    w7Book.Add(w7FlipMove);                           // 5: queued flip move
                    w7Book.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                    var w7ChainMove = MoveRow(s1ChainX, s1ChainY, -1);
                    w7ChainMove.Queue = true;
                    w7ChainMove.NoCondition = true;
                    w7Book.Add(w7ChainMove);                          // 7: queued chain move-thru
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var w7LoopGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        w7LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w7Book.Add(w7LoopGather);                     // 8
                    }
                    else
                    {
                        var w7Gather = GatherRow(sa.UnitTag, -1);
                        w7Gather.Queue = true;
                        w7Book.Add(w7Gather);
                    }
                    w7Book.Add(JumpRow(w7LoopStart));
                    }
                    // Seeded in BOTH branches: race mode's book is
                    // hug + race move only (bug 2026-12-05: the call
                    // sat inside the else — race mode left W7
                    // bookless, engine auto-mined it).
                    SeedBook(w7.UnitTag, w7Book, relativeFrame, "W7");
                    }
                }

                // --brsb1bb (owner spec 2026-12-04 14:15 "8-B1 Mineral Walks
                // to SA or TA then a hug Boost to B1" + 21:34 "Lets get BB1
                // "and B2 working"): B1 (W8) leaves the squad — f0 mineral
                // walk to --brsb1walk (default SA), at --brsb1burst a
                // collision-enabled MOVE to BA CENTER (the hug boost/
                // solidify probe), a queued gather on BA, then the champion
                // flip loop transplanted to BA (hf43 wait -> queued flip move
                // to the 0.528-inside-hatchery return point on the BA line ->
                // distance return -> queued -30deg chain move-thru -> gated
                // gather -> Jump). Canon 2026-12-05: role 1 mines the A
                // mineral (owner: "Why is B1 going to BB and not the A
                // mineral like every role 1 worker does").
                if (Settings.BlackrockSwTealB1Bb)
                {
                    var b1WalkMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, Settings.BlackrockSwTealB1WalkMineral, StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                    if (b1WalkMineral == null)
                    {
                        LogPending($"B1 walk mineral [{Settings.BlackrockSwTealB1WalkMineral}] not resolved yet");
                        return;
                    }
                    RewriteTargets(assigned, w8.UnitTag, hatchTag, new[] { b1WalkMineral, ba });
                    var (b1RpX, b1RpY) = HatcheryReturnPoint(ba.Position, hatchery.Position);
                    var b1Theta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
                    var b1Ux = (double)(hatchery.Position.X - ba.Position.X);
                    var b1Uy = (double)(hatchery.Position.Y - ba.Position.Y);
                    var b1Ulen = Math.Sqrt(b1Ux * b1Ux + b1Uy * b1Uy);
                    b1Ux /= b1Ulen;
                    b1Uy /= b1Ulen;
                    var b1ChainX = (float)(ba.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (b1Ux * Math.Cos(b1Theta) - b1Uy * Math.Sin(b1Theta)));
                    var b1ChainY = (float)(ba.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (b1Ux * Math.Sin(b1Theta) + b1Uy * Math.Cos(b1Theta)));
                    var w8Book = new List<WorkerInstruction>
                    {
                        GatherRow(b1WalkMineral.UnitTag, 0), // 0: f0 mineral walk (--brsb1walk, default SA)
                        MoveRow(ba.Position.X, ba.Position.Y, Settings.BlackrockSwTealB1BurstFrame), // 1: burst MOVE to BA center
                    };
                    var b1Gather = GatherRow(ba.UnitTag, -1);
                    b1Gather.Queue = true;
                    b1Gather.NoCondition = true;
                    w8Book.Add(b1Gather);                         // 2: queued gather on BA
                    var b1LoopStart = w8Book.Count;
                    w8Book.Add(HarvestFramesWaitRow(ba.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 3: loop start — hf43
                    var b1FlipMove = MoveRow(b1RpX, b1RpY, -1);
                    b1FlipMove.Queue = true;
                    b1FlipMove.NoCondition = true;
                    w8Book.Add(b1FlipMove);                       // 4: queued flip move
                    w8Book.Add(DistanceReturnRow(ba.UnitTag, Settings.BlackrockSwTealReturnDist)); // 5
                    var b1ChainMove = MoveRow(b1ChainX, b1ChainY, -1);
                    b1ChainMove.Queue = true;
                    b1ChainMove.NoCondition = true;
                    w8Book.Add(b1ChainMove);                      // 6: queued chain move-thru (-30deg champion)
                    if (Settings.BlackrockSwTealNoDecel)
                    {
                        var b1LoopGather = DistanceGatherRow(ba.UnitTag, ba.Position.X, ba.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                        b1LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                        w8Book.Add(b1LoopGather);                 // 7
                    }
                    else
                    {
                        var b1GatherQ = GatherRow(ba.UnitTag, -1);
                        b1GatherQ.Queue = true;
                        w8Book.Add(b1GatherQ);
                    }
                    w8Book.Add(JumpRow(b1LoopStart));
                    SeedBook(w8.UnitTag, w8Book, relativeFrame, "W8");
                }

                // W5 (S3): "W5 will start like W3 and hug the Hatchery"
                // + "It might be that W5 needs to move straight to the
                // Hatchery to hug it" — f0 MOVE to the hatchery CENTER
                // (W3 hugs 2u east; the center is W5's own rim cell), then
                // f17 park-grind onto SA ("W5 after hugging the Hatchery
                // will then park on SA and Wait for a turn to mine" — NO
                // gather order while waiting: the wander law), the hf43
                // wait + gated mineral-walk gather releases it into W3's
                // partner loop on SA (the gather-send gate holds the SMART
                // until SA is free or W4 passes hf32 — the anti-wander
                // rule). --brs13morph (owner spec 2026-12-02 15:07 "Start
                // S3 on suicide squad until we have data") keeps W5 on the
                // squad instead.
                // --brsw5hug (owner spec 2026-12-04 13:16) forces the hug
                // even with the morph on (the egg is kept, S1 gets the hug
                // burst off its mineral walk).
                if (!Settings.BlackrockSwTeal13PoolMorph || Settings.BlackrockSwTealW5Hug)
                {
                RewriteTargets(assigned, w5.UnitTag, hatchTag, new[] { sa });
                var w5PartnerBook = new List<WorkerInstruction>
                {
                    MoveRow(hatchery.Position.X + Settings.BlackrockSwTealW5HugX, hatchery.Position.Y + Settings.BlackrockSwTealW5HugY, 0), // 0: f0 hug — to the hatchery center + --brsw5hugx/y offset (a south offset parks on the south rim; the center default grinds into the SW corner pocket)
                    MoveRow(sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealW5ParkFrame), // 1: f17 park on SA (position on W4) — --brsw5park, NOT T3MoveFrame (the champion --brst3move=3 killed the hug at f3, owner report 2026-12-05 21:56)
                    HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: wait for just before W4's flip
                    DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol), // 3: mineral walk in
                };
                if (Settings.BlackrockSwTealW5RaceFrame >= 0)
                {
                    // --brsw5race (owner spec 2026-12-05 22:08): on the
                    // hug burst frame the hug RELEASES — the SA park row
                    // (index 1) is dropped and replaced by the race MOVE
                    // to the common test point 1u E / 0.75u N of BB
                    // center; no park, no partner loop.
                    // Staged release (measured brs_hugrace2): the center
                    // hug grinds W5 into the hatchery's SW corner pocket —
                    // a west move from there mis-pathed (SC2 routed it out
                    // the SE side and dropped the order 4u short). Leg 1
                    // exits due SOUTH to the staging point; leg 2 is
                    // staging-gated and fires the test-point move only
                    // from clean ground.
                    // The initializer carried FOUR rows (hug, park, hfWait,
                    // distanceGather) — RemoveAt(1) x3 drops park + hfWait +
                    // SA gather (brs_hugrace6: the leftovers held the release
                    // to f85 and the unmanaged hug move wandered).
                    w5PartnerBook.RemoveAt(1);
                    w5PartnerBook.RemoveAt(1);
                    w5PartnerBook.RemoveAt(1);
                    w5PartnerBook.Add(MoveRow((float)Settings.BlackrockSwTealW5StageX, (float)Settings.BlackrockSwTealW5StageY, Settings.BlackrockSwTealW5RaceFrame)); // 1: release — exit south to staging
                    var w5RaceRow = MoveRow(bb.Position.X + 1.0f, bb.Position.Y + 0.75f, -1); // 2: staging-gated race move to the BB test point
                    w5RaceRow.GatePointX = (float)Settings.BlackrockSwTealW5StageX;
                    w5RaceRow.GatePointY = (float)Settings.BlackrockSwTealW5StageY;
                    w5RaceRow.PositionTolerance = 0.3f;
                    w5PartnerBook.Add(w5RaceRow);
                }
                else
                {
                var s3LoopStart = w5PartnerBook.Count;
                w5PartnerBook.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 4: loop start
                var s3FlipMove = MoveRow(s1RpX, s1RpY, -1);
                s3FlipMove.Queue = true;
                s3FlipMove.NoCondition = true;
                w5PartnerBook.Add(s3FlipMove);                        // 5: queued flip move
                w5PartnerBook.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // 6
                var s3ChainMove = MoveRow(s1ChainX, s1ChainY, -1);
                s3ChainMove.Queue = true;
                s3ChainMove.NoCondition = true;
                w5PartnerBook.Add(s3ChainMove);                       // 7: queued chain move-thru
                if (Settings.BlackrockSwTealNoDecel)
                {
                    var s3LoopGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    s3LoopGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames;
                    w5PartnerBook.Add(s3LoopGather);                  // 8
                }
                else
                {
                    var s3Gather = GatherRow(sa.UnitTag, -1);
                    s3Gather.Queue = true;
                    w5PartnerBook.Add(s3Gather);
                }
                w5PartnerBook.Add(JumpRow(s3LoopStart));
                }
                // Seeded in BOTH branches: race mode's book is hug +
                // race move only (same bug as W7).
                SeedBook(w5.UnitTag, w5PartnerBook, relativeFrame, "W5");
                }

                // --brss2sb (owner spec 2026-12-04 14:15 "Create a Book for
                // 6-S2 to Speed Mine SB It is the only worker that goes
                // straight to a mineral on any Build"): f0 move-THRU 0.528
                // inside SB's rim on the straight start->SB line (no walk),
                // mid-flight distance-gated SMART, then S1's champion flip
                // loop transplanted to SB. SB is solo — the loop gather is
                // distance-only (the partner harvest-frame trigger has no
                // partner; the anti-wander rule is satisfied because SB is
                // free whenever S2 returns).
                if (Settings.BlackrockSwTealS2Sb)
                {
                    RewriteTargets(assigned, w6.UnitTag, hatchTag, new[] { sb });
                    // Owner report 2026-12-04 17:00 ("S2 Reaches the Face and
                    // tries to Move around the mineral and either Mines the
                    // North or the East side"): the 0.222-inside-footprint
                    // target bows the path around the collision boundary and
                    // the 0.928 circle-gate crossing lands at 61-66deg (N
                    // side), not the 42deg hatchery line. The thru target is
                    // flag-driven off that line (--brss2thrudepth /
                    // --brss2thrudeg, same rotation convention as
                    // --brstbthrud): default 0.222 @ 0deg reproduces the
                    // MineralMoveThruPoint canon exactly; 0.75 @ 0 aims at
                    // the rim contact ON the line (the NE face). The
                    // mid-flight distance-gated SMART interrupts before
                    // arrival, so move completion is not required (the
                    // worker-knowledge asymmetry law — 0.75 on-line BREAKS —
                    // is about completion, not the interrupted flight).
                    var (s2RpX, s2RpY) = HatcheryReturnPoint(sb.Position, hatchery.Position);
                    var s2Ux = (double)(hatchery.Position.X - sb.Position.X);
                    var s2Uy = (double)(hatchery.Position.Y - sb.Position.Y);
                    var s2Ulen = Math.Sqrt(s2Ux * s2Ux + s2Uy * s2Uy);
                    s2Ux /= s2Ulen;
                    s2Uy /= s2Ulen;
                    var s2ThruTheta = Settings.BlackrockSwTealS2ThruDeg * Math.PI / 180.0;
                    var s2ThruX = (float)(sb.Position.X + Settings.BlackrockSwTealS2ThruDepth * (s2Ux * Math.Cos(s2ThruTheta) - s2Uy * Math.Sin(s2ThruTheta)));
                    var s2ThruY = (float)(sb.Position.Y + Settings.BlackrockSwTealS2ThruDepth * (s2Ux * Math.Sin(s2ThruTheta) + s2Uy * Math.Cos(s2ThruTheta)));
                    // Owner 2026-12-08 ("S2 does not appear to mine very
                    // efficiently ... moving to the side of the mineral"): the
                    // TA-chain rotation (TaThruDeg, ~-30 deg in SB's frame)
                    // booked the loop gather-leg toward SB's EAST face —
                    // measured brs_rotate2: opener anchor (12.00,12.37) 39 deg
                    // NE on the hatchery line, but every loop re-anchor slid to
                    // (12.25,11.66) 7 deg east. The loop leg reuses the row-0
                    // thru point (S2ThruDepth/S2ThruDeg, the SB->hatchery
                    // line) so every gather leg matches the opener.
                    var w6Book = new List<WorkerInstruction>
                    {
                        MoveRow(s2ThruX, s2ThruY, 0), // 0: f0 move-thru 0.528 inside SB's rim (straight — no walk)
                    };
                    // Row 1's RelativeFrame=999999 (measured brs_s2sb1):
                    // the f0 move leaves CurrentAbilityId=-1 the frame it
                    // fires on — a RelativeFrame=-1 position-gated Gather
                    // behind it trips the lost-tread self-heal (the S1-egg
                    // trap) and the SMART fired 3.19u out at f1, the game
                    // walked it as a bare [16] that completed at SB contact,
                    // and S2 sat orderless from f35 to f271. The huge frame
                    // skips the heal; the position gate still fires the
                    // SMART mid-flight on rim contact.
                    // Gate-depth law (measured brs_s2sb6_d1.0/d1.2/d1.5):
                    // with the thru target OUTSIDE the 0.528+tol gate circle
                    // the path stays straight (no bow - d1.2 settles dead-on
                    // the 42deg hatchery line) but the distance-gated SMART
                    // NEVER fires (target depth > gate), so S2 parks orderless
                    // without harvesting. The gate must ride the thru depth:
                    // max(0.528, depth) + tol - the 0.528 floor preserves the
                    // default 0.222 canon gate (0.928); deeper targets fire
                    // the SMART at the straight-path circle crossing (~41deg,
                    // the NE face) before any bow can start.
                    var s2Gather = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, Math.Max(0.528, Settings.BlackrockSwTealS2ThruDepth) + Settings.BlackrockSwTealGatherGateTol); // 1: mid-flight SMART
                    s2Gather.RelativeFrame = 999999;
                    w6Book.Add(s2Gather);
                    var s2LoopStart = w6Book.Count;
                    w6Book.Add(HarvestFramesWaitRow(sb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // 2: loop start — hf43
                    var s2FlipMove = MoveRow(s2RpX, s2RpY, -1);
                    s2FlipMove.Queue = true;
                    s2FlipMove.NoCondition = true;
                    w6Book.Add(s2FlipMove);                           // 3: queued flip move
                    w6Book.Add(DistanceReturnRow(sb.UnitTag, Settings.BlackrockSwTealReturnDist)); // 4
                    var s2ChainMove = MoveRow(s2ThruX, s2ThruY, -1);
                    s2ChainMove.Queue = true;
                    s2ChainMove.NoCondition = true;
                    w6Book.Add(s2ChainMove);                          // 5: queued chain move-thru
                    w6Book.Add(DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, Math.Max(0.528, Settings.BlackrockSwTealS2ThruDepth) + Settings.BlackrockSwTealGatherGateTol)); // 6: distance gather (solo) — gate rides the thru depth (row-1 gate-depth law)
                    w6Book.Add(JumpRow(s2LoopStart));
                    SeedBook(w6.UnitTag, w6Book, relativeFrame, "W6");
                }
            }

            // W4 (S1) + W5-W12 ("suicide squad"): f0 MOVE to ~2u north of
            // W12's live start; suicide f80. One shared park point per the
            // spec ("about 2U North of W12") — the engine spreads the nine
            // around the cell. (Owner spec 2026-11-30 18:58: "Put S3 back
            // on W4 and send it to the Suicide zone with the rest of the
            // non-Teal workers"; seats re-canonized 2026-12-02 13:22.)
            // --brs13pool pulls W4 and W5 out of the squad onto SA;
            // --brs13morph (owner spec 2026-12-02 15:07 "Start S3 on
            // suicide squad until we have data") pulls only W4.
            // --brs13t4 (owner spec 2026-12-03 04:53) also pulls W5 (far-
            // walk burst to BB) and W7 (SA partner) out.
            var parkX = w12Unit.Position.X;
            var parkY = w12Unit.Position.Y + 2f;
            var squad = sPair
                ? (Settings.BlackrockSwTeal13T4
                    ? (w4FarMineral != null
                        ? (Settings.BlackrockSwTealS2Sb
                            ? (Settings.BlackrockSwTealB1Bb
                                ? new[] { w9, w10, w11, w12 } // --brsb1bb: W8 speed-mines BA (seeded above), not the squad — the squad book is seeded LAST and would overwrite the B1 book
                                : new[] { w8, w9, w10, w11, w12 }) // --brss2sb: W6 speed-mines SB, not the squad
                            : new[] { w6, w8, w9, w10, w11, w12 })
                        : new[] { w5, w6, w8, w9, w10, w11, w12 })
                    : Settings.BlackrockSwTeal13PoolMorph
                        ? (Settings.BlackrockSwTealW5Hug
                            ? new[] { w6, w7, w8, w9, w10, w11, w12 } // --brsw5hug: W5 hugs the hatchery (seeded above), not the squad — the squad book is seeded LAST and would overwrite the hug (brs_egghug1)
                            : new[] { w5, w6, w7, w8, w9, w10, w11, w12 })
                        : new[] { w6, w7, w8, w9, w10, w11, w12 })
                : new[] { w4, w5, w6, w7, w8, w9, w10, w11, w12 };
            // B2 back on the suicide squad (owner spec 2026-12-06 07:41): W7
            // joins the squad whenever no B2 role is active — the B1 hug body
            // (--brsb1bb), a race release (--brsb2race / --brs7race), or the
            // original 13T4 SA-partner role (--brsw7sa).
            if (Settings.BlackrockSwTeal13T4 && !W7RoleActive() && !squad.Contains(w7))
            {
                squad = squad.Concat(new[] { w7 }).ToArray();
            }
            foreach (var parked in squad)
            {
                var book = new List<WorkerInstruction>
                {
                    MoveRow(parkX, parkY, 0),             // 0: f0 park 2u north of W12
                    FrameWait(Settings.BlackrockSwTealSuicideFrame), // 1: hold to the suicide frame
                    AttackRow(hatchTag),                  // 2: terminal suicide
                };
                SeedBook(parked.UnitTag, book, relativeFrame, parked.StartLabel);
            }

            // --brslabeltest seat-swap rehearsal (owner spec 2026-12-06 09:20):
            // each worker replays the OPENING of the role its new label
            // claims — and nothing else. Seeded last so these books overwrite
            // the normal/squad books above; the display map for the same flag
            // already shows 4-B2 / 5-S1 / 7-B1 / 8-S3. Role anchors are
            // telemetry stands (seed 2): S1's SA stand (14.34,11.25 from
            // brs_squad_restore W4), B1's BA stand (11.362,14.056 from
            // brs_b1ba_ta_b12 W8). Hatchery footprint half-extent 2.5 + the
            // 0.375 worker radius puts the hug flush on the rim; +Y is north.
            if (Settings.BlackrockSwTealLabelTest)
            {
                var yaMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "YA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                if (yaMineral == null)
                {
                    LogPending("LABELTEST mineral YA not resolved yet");
                    return;
                }
                var southFootY = hatchery.Position.Y - 2.5f + 0.375f; // south rim, flush
                var westFootX = hatchery.Position.X - 2.5f + 0.375f;  // west rim, flush


                // Owner spec 2026-12-08 (12/16 supply complaint): the
                // labeltest reseed books were opening-only — after each
                // book's last SMART the worker sat under default mining
                // for the rest of the game (stay5 audit: log-label S1 last
                // command f36, S3 f90, B1 f95, Y2 f42, B2 f16, Y1 f100,
                // Y3 f108, B3 f27). Every labeltest worker now gets the
                // brsloop-verified champion tail on its booked mineral:
                // hf43 wait -> queued flip move -> distance return ->
                // queued chain move-thru -> hf-gated gather -> Jump.
                // Two workers sharing one mineral alternate via the
                // gather's RequireHarvestFrames partner trigger
                // (brs_rotate3 verified SB S2/S3). Depth: A-minerals
                // TaThruChainDepth (s1Loop/s3Sb precedent), B-minerals
                // TbThruChainDepth (b1Bb/y2Ba precedent).
                void AppendSpeedLoopTail(List<WorkerInstruction> book, OrderedMineral mineral, double depth, double gateTol = -1, bool holdReturnForCargo = false, bool hfPartnerTrigger = true, bool waitForFree = false)
                {
                    var (rpX, rpY) = HatcheryReturnPoint(mineral.Position, hatchery.Position);
                    var ux = (double)(hatchery.Position.X - mineral.Position.X);
                    var uy = (double)(hatchery.Position.Y - mineral.Position.Y);
                    var len = Math.Sqrt(ux * ux + uy * uy);
                    if (len <= 0) return;
                    var loopStart = book.Count;
                    book.Add(HarvestFramesWaitRow(mineral.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var flip = MoveRow(rpX, rpY, -1);
                    flip.Queue = true;
                    flip.NoCondition = true;
                    book.Add(flip);
                    // holdReturnForCargo (stay7 diagnosis): the hf43 wait reads
                    // the mineral's ACTIVE harvester, so for a pair it passes
                    // on the partner's count while this worker is still
                    // walking in — a bare Return row no-ops, consumes, and
                    // every queued row behind it issues bare (the exact
                    // early-consume shape of brs_pool388c). RequireCargo is
                    // the engine-measured hold (BabySharkMiningManager ~2968).
                    var ret = DistanceReturnRow(mineral.UnitTag, Settings.BlackrockSwTealReturnDist);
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
                        // Owner law 2026-12-08 "12-B3 stays at BA until B1
                        // completes": a freeOnly release wait stands the
                        // worker ON the busy footprint (solid, no SMART) until
                        // the partner's flip — the SMART then lands on a FREE
                        // mineral and can never be re-pathed away (stay9/
                        // stay10: the release-window SMART onto the occupied
                        // face re-pathed B3 onto TB, harvested it 43f).
                        var freeWait = HarvestFramesWaitRow(mineral.UnitTag, -1);
                        freeWait.HarvestReleaseGate = true;
                        freeWait.HarvestReleaseFreeOnly = true;
                        book.Add(freeWait);
                    }
                    // gateTol 1.5 (stay7 diagnosis): the hf<32 park rule holds
                    // the 1183 waiter at the round-footprint standoff
                    // (~1.2-1.9u), outside the default 1.0-1.15 gate — the
                    // parked partner can then never re-fire (ability 1183
                    // blocks the hf term, position blocks the rest).
                    var gather = DistanceGatherRow(mineral.UnitTag, mineral.Position.X, mineral.Position.Y, gateTol >= 0 ? gateTol : depth + Settings.BlackrockSwTealGatherGateTol);
                    // hfPartnerTrigger false (owner 2026-12-08 "12-B3 is
                    // wandering away from BA"): with the hf gate set, the
                    // engine's hf-term fires this SMART from 1.5-3u out on
                    // the chain leg the moment the partner's hf>=32 — the
                    // harvest-walk then re-paths onto ANOTHER mineral
                    // (stay9: B3 SMARTed BA f598, walked to TB, harvested it
                    // f648-691). Send-gated only (-1): B3 finishes the chain
                    // move, PARKS on the partner at BA, and the SMART lands
                    // when the mineral frees (or inside the release window)
                    // — "stays at BA until B1 completes".
                    gather.RequireHarvestFrames = hfPartnerTrigger
                        ? Settings.BlackrockSwTealGatherHarvestFrames
                        : -1;
                    book.Add(gather);
                    book.Add(JumpRow(loopStart));
                }

                // 8-S3 (W8):
                // f16 MOVE grind to the SA pin cell — SA + 0.35u INTERIOR on
                // the SA->hatchery line (pool8 orange-point law, verified
                // brs_pool8/10: the engine parks the SOLID body on the rim
                // ON the line, mineral-ward of S1's stand). NO SMART and NO
                // mineral walk before the flip — 1183/1184 is collision-free
                // and un-burstable (HUG LAW + PIN-1183 LAW); the pin must be
                // a solid MOVE grind / idle body at the flip+8 manifest. The
                // hf43 wait on SA passes a few frames before S1's flip and
                // holds the pin through the manifest; the delayed re-gather
                // (rf=28 off the wait pass ~= flip+19 ~= kick+10, brs_pool10's
                // proven delay) pounces S3 onto the free mineral AFTER the
                // kick clears.
                RewriteTargets(assigned, w8.UnitTag, hatchTag, Settings.BlackrockSwTealRotate ? new[] { ta, sa, sb } : new[] { ta, sa });
                var s3PinUx = (double)(hatchery.Position.X - sa.Position.X);
                var s3PinUy = (double)(hatchery.Position.Y - sa.Position.Y);
                var s3PinLen = Math.Sqrt(s3PinUx * s3PinUx + s3PinUy * s3PinUy);
                var s3PinDepth = Settings.BlackrockSwTealSaPinDepth;
                var s3PinX = (float)(sa.Position.X + s3PinDepth * s3PinUx / s3PinLen);
                var s3PinY = (float)(sa.Position.Y + s3PinDepth * s3PinUy / s3PinLen);
                var w8LabelBook = new List<WorkerInstruction>
                {
                    GatherRow(ta.UnitTag, 0),                                        // 0: f0 mineral walk TA (transit)
                    MoveRow(hatchery.Position.X, southFootY, 7),                     // 1: f7 south hatchery footprint
                    MoveRow(s3PinX, s3PinY, 16),                                     // 2: f16 pin grind — solid body on the rim ON the SA->hatchery line
                    HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 3: S1's hf43 — hold the pin solid through the flip+8 manifest
                };
                var s3ReGather = DistanceGatherRow(sa.UnitTag, sa.Position.X, sa.Position.Y, 0); // 4: pounce re-gather AFTER the kick window
                s3ReGather.RelativeFrame = 28;                                       // ~kick+10 (hf43 wait passes ~9f pre-flip; 28 ~= flip+19 ~= kick+10)
                s3ReGather.RequireHarvestFrames = -1;                                  // hf trigger OFF — the wait already passed pre-flip on S1's count
                w8LabelBook.Add(s3ReGather);
                if (Settings.BlackrockSwTealRotate)
                {
                    // --brsrotate (owner spec 2026-12-07 20:17/20:28): after
                    // the pounce cycle's SA deposit (~f195 — "S3 is returning
                    // from SA and will harvest SB") S3 rotates in one mineral
                    // to SB. Anchor shape = T2's rotation: booked hf43 ->
                    // flip move -> distance return on the CURRENT mineral,
                    // then queued park move -> release-gated wait (free OR
                    // hf>=32) -> SMART -> champion partner loop on the new
                    // mineral. Between anchors the engine auto-loop carries
                    // the re-gather (the wait reads the active harvester, so
                    // a late handoff self-corrects — the queued flip move
                    // fires at the gather end regardless of whose count
                    // passed the wait).
                    var (s3SaRpX, s3SaRpY) = HatcheryReturnPoint(sa.Position, hatchery.Position);
                    w8LabelBook.Add(HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // anchor: SA's active-harvester hf43 (S3's own count once handed off)
                    var s3SaFlip = MoveRow(s3SaRpX, s3SaRpY, -1);
                    s3SaFlip.Queue = true;
                    s3SaFlip.NoCondition = true;
                    w8LabelBook.Add(s3SaFlip);
                    w8LabelBook.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // the ~f195 SA deposit
                    var s3SbUx = (double)(hatchery.Position.X - sb.Position.X);
                    var s3SbUy = (double)(hatchery.Position.Y - sb.Position.Y);
                    var s3SbLen = Math.Sqrt(s3SbUx * s3SbUx + s3SbUy * s3SbUy);
                    var s3SbPark = MoveRow(
                        (float)(sb.Position.X + 0.35 * s3SbUx / s3SbLen),
                        (float)(sb.Position.Y + 0.35 * s3SbUy / s3SbLen),
                        -1);
                    s3SbPark.Queue = true;
                    s3SbPark.NoCondition = true;
                    w8LabelBook.Add(s3SbPark);               // decel-defeating SB leg, queued behind the return-cargo
                    var s3SbArrive = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.1); // arrival-gated SMART (brs_rotate1 fix, same composition as T2's tail)
                    // Owner 2026-12-08: position-less hf trigger removed
                    // (brs_rotate2: fired f187 at 4.4u out — the long gather-
                    // walk leg). Arrival 0.85 + release gate only.
                    w8LabelBook.Add(s3SbArrive);
                    var (s3SbRpX, s3SbRpY) = HatcheryReturnPoint(sb.Position, hatchery.Position);
                    var s3SbChainX = (float)(sb.Position.X + Settings.BlackrockSwTealTaThruChainDepth * s3SbUx / s3SbLen);
                    var s3SbChainY = (float)(sb.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * s3SbUy / s3SbLen);
                    var s3SbLoopStart = w8LabelBook.Count;
                    w8LabelBook.Add(HarvestFramesWaitRow(sb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var s3SbFlip = MoveRow(s3SbRpX, s3SbRpY, -1);
                    s3SbFlip.Queue = true;
                    s3SbFlip.NoCondition = true;
                    w8LabelBook.Add(s3SbFlip);
                    w8LabelBook.Add(DistanceReturnRow(sb.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var s3SbChain = MoveRow(s3SbChainX, s3SbChainY, -1);
                    s3SbChain.Queue = true;
                    s3SbChain.NoCondition = true;
                    w8LabelBook.Add(s3SbChain);
                    var s3SbGather = DistanceGatherRow(sb.UnitTag, sb.Position.X, sb.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    s3SbGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames; // partner trigger: SB now alternates S2/S3
                    w8LabelBook.Add(s3SbGather);
                    w8LabelBook.Add(JumpRow(s3SbLoopStart));
                }
                AppendSpeedLoopTail(w8LabelBook, sa, Settings.BlackrockSwTealTaThruChainDepth);
                SeedBook(w8.UnitTag, w8LabelBook, relativeFrame, "W8");

                // 4-B2 (W4): f0 mineral walk YA, f7 west footprint, f11
                // mineral walk YA, f13 position at BB + 0.2 E / 0.2 N,
                // f35 Smart Harvest BB (owner 2026-12-06 19:33: all the
                // egg-attempt rows are rolled back — only the f0 13-T4
                // morph + the f15-after cancel stay).
                RewriteTargets(assigned, w4.UnitTag, hatchTag, new[] { yaMineral, bb });
                var w4LabelBook = new List<WorkerInstruction>
                {
                    GatherRow(yaMineral.UnitTag, 0),                                 // 0: f0 mineral walk YA
                    MoveRow(westFootX, hatchery.Position.Y, 7),                      // 1: f7 west hatchery footprint
                    GatherRow(yaMineral.UnitTag, 11),                                // 2: f11 mineral walk YA
                    MoveRow(bb.Position.X + 0.2f, bb.Position.Y + 0.2f, 13),         // 3: f13 BB + 0.2 NE
                    GatherRow(bb.UnitTag, 35),                                       // 4: f35 Smart Harvest BB
                };
                AppendSpeedLoopTail(w4LabelBook, bb, Settings.BlackrockSwTealTbThruChainDepth);
                SeedBook(w4.UnitTag, w4LabelBook, relativeFrame, "W4");

                // 5-S1 (W5): f0 2u east, f7 S1's stand + 0.1 E / 0.2 N,
                // f15 Smart Harvest (SA — the mineral at the S1 stand).
                // Pin-and-burst canon (owner 2026-12-07 13:25/13:43): S1's
                // flip MOVE is the repel move — the natural 1184 slide-out
                // gives a pin ZERO bump (jit1184a 2026-11-22, "as if 1-T3
                // weren't there"), so a booked MOVE at the flip is required
                // for the burst. Champion loop rows (brsloop, verified
                // 2026-12-01): hf43 wait -> queued flip move to the
                // 0.528-inside return point -> distance SMART return.
                // hf/distance gated, no absolute frames (owner 2026-12-01
                // 13:02 law).
                var (saSmartRpX, saSmartRpY) = HatcheryReturnPoint(sa.Position, hatchery.Position);
                var w5LabelBook = new List<WorkerInstruction>
                {
                    MoveRow(w5.Position.X + 2f, w5.Position.Y, 0),                   // 0: f0 2u east
                    MoveRow(14.34f + 0.1f, 11.25f + 0.2f, 7),                      // 1: f7 S1 stand + 0.1E + 0.2N
                    GatherRow(sa.UnitTag, 15),                                       // 2: f15 Smart Harvest SA
                    HarvestFramesWaitRow(sa.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 3: S1's own hf43 (its flip-3)
                };
                var s1FlipMove = MoveRow(saSmartRpX, saSmartRpY, -1);                // 4: queued flip move — the repel move off S3's pin
                s1FlipMove.Queue = true;
                s1FlipMove.NoCondition = true;
                w5LabelBook.Add(s1FlipMove);
                if (Settings.BlackrockSwTealReturnDist >= 0)
                {
                    w5LabelBook.Add(DistanceReturnRow(sa.UnitTag, Settings.BlackrockSwTealReturnDist)); // 5: distance SMART return
                }
                AppendSpeedLoopTail(w5LabelBook, sa, Settings.BlackrockSwTealTaThruChainDepth);
                SeedBook(w5.UnitTag, w5LabelBook, relativeFrame, "W5");

                // 7-B1 (W7): f0 2u north, f7 B1's stand + 0.2 E / 0.1 N,
                // f15 Smart Harvest (BA — the mineral at the B1 stand).
                // stay6 fix: native B-team targets resolve no usable BA
                // ReturnPoint (book stalled at the loop's Return row,
                // curInstrIdx=5, from f73 on). Same RewriteTargets the
                // rotate branch uses.
                RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba, bb });
                var w7LabelBook = new List<WorkerInstruction>
                {
                    MoveRow(w7.Position.X, w7.Position.Y + 2f, 0),                   // 0: f0 2u north (+Y)
                    MoveRow(11.362f + 0.2f, 14.056f + 0.1f, 7),                    // 1: f7 B1 stand + 0.2E + 0.1N
                    GatherRow(ba.UnitTag, 15),                                       // 2: f15 Smart Harvest BA
                };
                if (Settings.BlackrockSwTealRotate)
                {
                    // --brsrotate (owner spec 2026-12-07 20:17/20:28): "B1 is
                    // returning from BA and will mine BB next" — two booked BA
                    // anchor cycles (deposit ~f95 and ~f185-211 depending on
                    // whether 12-B3 shares BA; the ~f195 shift lands on the
                    // second), then the same rotation tail to BB (4-B2 stays).
                    RewriteTargets(assigned, w7.UnitTag, hatchTag, new[] { ba, bb });
                    var (b1BaRpX, b1BaRpY) = HatcheryReturnPoint(ba.Position, hatchery.Position);
                    for (var b1Anchor = 0; b1Anchor < 2; b1Anchor++)
                    {
                        w7LabelBook.Add(HarvestFramesWaitRow(ba.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // BA's active-harvester hf43 (B1's own count once handed off)
                        var b1BaFlip = MoveRow(b1BaRpX, b1BaRpY, -1);
                        b1BaFlip.Queue = true;
                        b1BaFlip.NoCondition = true;
                        w7LabelBook.Add(b1BaFlip);
                        w7LabelBook.Add(DistanceReturnRow(ba.UnitTag, Settings.BlackrockSwTealReturnDist));
                    }
                    var b1BbUx = (double)(hatchery.Position.X - bb.Position.X);
                    var b1BbUy = (double)(hatchery.Position.Y - bb.Position.Y);
                    var b1BbLen = Math.Sqrt(b1BbUx * b1BbUx + b1BbUy * b1BbUy);
                    var b1BbPark = MoveRow(
                        (float)(bb.Position.X + 0.35 * b1BbUx / b1BbLen),
                        (float)(bb.Position.Y + 0.35 * b1BbUy / b1BbLen),
                        -1);
                    b1BbPark.Queue = true;
                    b1BbPark.NoCondition = true;
                    w7LabelBook.Add(b1BbPark);               // decel-defeating BB leg, queued behind the second return-cargo
                    var b1BbArrive = DistanceGatherRow(bb.UnitTag, bb.Position.X, bb.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.1); // arrival-gated SMART (brs_rotate1 fix, same composition as T2's tail)
                    // Owner 2026-12-08: position-less hf trigger removed —
                    // arrival 0.85 + release gate only (same as T2/S3 tails).
                    w7LabelBook.Add(b1BbArrive);
                    var (b1BbRpX, b1BbRpY) = HatcheryReturnPoint(bb.Position, hatchery.Position);
                    var b1BbChainX = (float)(bb.Position.X + Settings.BlackrockSwTealTbThruChainDepth * b1BbUx / b1BbLen);
                    var b1BbChainY = (float)(bb.Position.Y + Settings.BlackrockSwTealTbThruChainDepth * b1BbUy / b1BbLen);
                    var b1BbLoopStart = w7LabelBook.Count;
                    w7LabelBook.Add(HarvestFramesWaitRow(bb.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var b1BbFlip = MoveRow(b1BbRpX, b1BbRpY, -1);
                    b1BbFlip.Queue = true;
                    b1BbFlip.NoCondition = true;
                    w7LabelBook.Add(b1BbFlip);
                    w7LabelBook.Add(DistanceReturnRow(bb.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var b1BbChain = MoveRow(b1BbChainX, b1BbChainY, -1);
                    b1BbChain.Queue = true;
                    b1BbChain.NoCondition = true;
                    w7LabelBook.Add(b1BbChain);
                    var b1BbGather = DistanceGatherRow(bb.UnitTag, bb.Position.X, bb.Position.Y, Settings.BlackrockSwTealTbThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    b1BbGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames; // partner trigger: BB alternates B2/B1
                    w7LabelBook.Add(b1BbGather);
                    w7LabelBook.Add(JumpRow(b1BbLoopStart));
                }
                AppendSpeedLoopTail(w7LabelBook, ba, Settings.BlackrockSwTealTbThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
                SeedBook(w7.UnitTag, w7LabelBook, relativeFrame, "W7");

                // Yellow (owner spec 2026-12-06 19:33): Y3 rolls around to
                // the Northwest of the hatchery footprint and hugs the NW
                // rim for both Y1 and Y2; Y1/Y2 mineral-walk to SA and take
                // a boost to their own minerals. Seeds overwrite the squad
                // suicide books for W9-W11 (seeded-last, same as W4/W5/W7/W8).
                var ybMineral = minerals.FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "YB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
                if (ybMineral == null)
                {
                    LogPending("LABELTEST mineral YB not resolved yet");
                    return;
                }
                var nwHugX = hatchery.Position.X - 2.5f + 0.375f; // NW rim, flush
                var nwHugY = hatchery.Position.Y + 2.5f - 0.375f;

                // 9-Y3 (W9): f0 MOVE to the NW corner of the hatchery
                // footprint (owner 2026-12-07 06:08) — the opening hug for
                // Y1/Y2's walk lines, unchanged. Then (owner 15:49 "stop
                // wandering around with Y3") the f23 SMART mineral walk is
                // replaced by the pool8/10-verified PIN: a MOVE grind to
                // YA + 0.35u INTERIOR on the YA->hatchery line parks the
                // SOLID body on the rim ON the line — a SMART would make it
                // an 1183 waiter on busy YA and the engine re-paths it
                // after ~15f (the wander). hf43 wait holds the pin through
                // Y1's flip+8 manifest; re-gather +28 (~= kick+10).
                RewriteTargets(assigned, w9.UnitTag, hatchTag, new[] { yaMineral });
                var y3PinUx = (double)(hatchery.Position.X - yaMineral.Position.X);
                var y3PinUy = (double)(hatchery.Position.Y - yaMineral.Position.Y);
                var y3PinLen = Math.Sqrt(y3PinUx * y3PinUx + y3PinUy * y3PinUy);
                var y3PinX = (float)(yaMineral.Position.X + 0.35 * y3PinUx / y3PinLen);
                var y3PinY = (float)(yaMineral.Position.Y + 0.35 * y3PinUy / y3PinLen);
                var w9LabelBook = new List<WorkerInstruction>
                {
                    MoveRow(nwHugX, nwHugY, 0),                                   // 0: f0 to the NW corner of the footprint — opening hug
                    MoveRow(y3PinX, y3PinY, 23),                                  // 1: f23 pin grind — solid body on the rim ON the YA->hatchery line
                    HarvestFramesWaitRow(yaMineral.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 2: Y1's hf43 — hold the pin solid through the flip+8 manifest
                };
                var y3ReGather = DistanceGatherRow(yaMineral.UnitTag, yaMineral.Position.X, yaMineral.Position.Y, 0); // 3: pounce re-gather AFTER the kick window
                y3ReGather.RelativeFrame = 28;                                    // ~kick+10 (hf43 wait passes ~9f pre-flip; 28 ~= flip+19 ~= kick+10)
                y3ReGather.RequireHarvestFrames = -1;                               // hf trigger OFF — the wait already passed pre-flip on Y1's count
                w9LabelBook.Add(y3ReGather);
                AppendSpeedLoopTail(w9LabelBook, yaMineral, Settings.BlackrockSwTealTaThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
                SeedBook(w9.UnitTag, w9LabelBook, relativeFrame, "W9");

                // 10-Y1 (W10): f0 mineral walk SA, provisional f20 boost move
                // to the YA rim stand (THE frame to sweep per telemetry),
                // then the decel-defeating distance SMART into YA.
                // Pin-and-burst canon (owner 2026-12-07 13:25/13:43): Y1's
                // flip MOVE is the repel move off Y3's pin — the natural
                // 1184 slide-out gives a pin ZERO bump (jit1184a), so the
                // brsloop-verified chain is appended: hf43 wait -> queued
                // flip move to the 0.528-inside return point -> distance
                // SMART return. hf/distance gated, no absolute frames.
                var (yaSmartRpX, yaSmartRpY) = HatcheryReturnPoint(yaMineral.Position, hatchery.Position);
                RewriteTargets(assigned, w10.UnitTag, hatchTag, new[] { sa, yaMineral });
                var w10LabelBook = new List<WorkerInstruction>
                {
                    GatherRow(sa.UnitTag, 0),                                      // 0: f0 mineral walk SA
                    MoveRow(yaMineral.Position.X + 0.2f, yaMineral.Position.Y - 0.2f, 8), // 1: owner 08:11 — f8 Move to 0.2 SE of YA x,y
                    DistanceGatherRow(yaMineral.UnitTag, yaMineral.Position.X, yaMineral.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol), // 2: SMART into YA on arrival
                    HarvestFramesWaitRow(yaMineral.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // 3: Y1's own hf43 (its flip-3)
                };
                var y1FlipMove = MoveRow(yaSmartRpX, yaSmartRpY, -1);              // 4: queued flip move — the repel move off Y3's pin
                y1FlipMove.Queue = true;
                y1FlipMove.NoCondition = true;
                w10LabelBook.Add(y1FlipMove);
                if (Settings.BlackrockSwTealReturnDist >= 0)
                {
                    w10LabelBook.Add(DistanceReturnRow(yaMineral.UnitTag, Settings.BlackrockSwTealReturnDist)); // 5: distance SMART return
                }
                AppendSpeedLoopTail(w10LabelBook, yaMineral, Settings.BlackrockSwTealTaThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
                SeedBook(w10.UnitTag, w10LabelBook, relativeFrame, "W10");

                // 11-Y2 (W11): same shape toward YB.
                RewriteTargets(assigned, w11.UnitTag, hatchTag, Settings.BlackrockSwTealRotate ? new[] { sa, ybMineral, ba } : new[] { sa, ybMineral });
                var w11LabelBook = new List<WorkerInstruction>
                {
                    GatherRow(sa.UnitTag, 0),                                      // 0: f0 mineral walk SA
                    MoveRow(ybMineral.Position.X + 0.3f, ybMineral.Position.Y - 0.3f, 14), // 1: owner 08:16/08:21 — f14 Move to 0.3 SE of YB x,y
                    DistanceGatherRow(ybMineral.UnitTag, ybMineral.Position.X, ybMineral.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol), // 2: SMART into YB on arrival
                    GatherRow(ybMineral.UnitTag, 20),                            // 3: owner 08:26 — f20 SMART walk through Y1 to YB (burst off Y1 at YA)
                };
                if (Settings.BlackrockSwTealRotate)
                {
                    // --brsrotate (owner spec 2026-12-07 20:17/20:28): "when
                    // Y2 returns cargo it will go to BA" — two booked YB
                    // anchor cycles (deposits ~f102 and ~f185-220; the ~f195
                    // shift lands on the second), then the same rotation
                    // tail to BA (12-B3 stays; B1 vacates via its own tail).
                    var (y2YbRpX, y2YbRpY) = HatcheryReturnPoint(ybMineral.Position, hatchery.Position);
                    for (var y2Anchor = 0; y2Anchor < 2; y2Anchor++)
                    {
                        w11LabelBook.Add(HarvestFramesWaitRow(ybMineral.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // YB's active-harvester hf43 (Y2's own count once handed off)
                        var y2YbFlip = MoveRow(y2YbRpX, y2YbRpY, -1);
                        y2YbFlip.Queue = true;
                        y2YbFlip.NoCondition = true;
                        w11LabelBook.Add(y2YbFlip);
                        w11LabelBook.Add(DistanceReturnRow(ybMineral.UnitTag, Settings.BlackrockSwTealReturnDist));
                    }
                    var y2BaUx = (double)(hatchery.Position.X - ba.Position.X);
                    var y2BaUy = (double)(hatchery.Position.Y - ba.Position.Y);
                    var y2BaLen = Math.Sqrt(y2BaUx * y2BaUx + y2BaUy * y2BaUy);
                    var y2BaPark = MoveRow(
                        (float)(ba.Position.X + 0.35 * y2BaUx / y2BaLen),
                        (float)(ba.Position.Y + 0.35 * y2BaUy / y2BaLen),
                        -1);
                    y2BaPark.Queue = true;
                    y2BaPark.NoCondition = true;
                    w11LabelBook.Add(y2BaPark);              // decel-defeating BA leg, queued behind the second return-cargo
                    var y2BaArrive = DistanceGatherRow(ba.UnitTag, ba.Position.X, ba.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + 0.1); // arrival-gated SMART (brs_rotate1 fix, same composition as T2's tail)
                    // Owner 2026-12-08: position-less hf trigger removed —
                    // arrival 0.85 + release gate only (same as T2/S3 tails).
                    w11LabelBook.Add(y2BaArrive);
                    var (y2BaRpX, y2BaRpY) = HatcheryReturnPoint(ba.Position, hatchery.Position);
                    var y2BaChainX = (float)(ba.Position.X + Settings.BlackrockSwTealTbThruChainDepth * y2BaUx / y2BaLen);
                    var y2BaChainY = (float)(ba.Position.Y + Settings.BlackrockSwTealTbThruChainDepth * y2BaUy / y2BaLen);
                    var y2BaLoopStart = w11LabelBook.Count;
                    w11LabelBook.Add(HarvestFramesWaitRow(ba.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames));
                    var y2BaFlip = MoveRow(y2BaRpX, y2BaRpY, -1);
                    y2BaFlip.Queue = true;
                    y2BaFlip.NoCondition = true;
                    w11LabelBook.Add(y2BaFlip);
                    w11LabelBook.Add(DistanceReturnRow(ba.UnitTag, Settings.BlackrockSwTealReturnDist));
                    var y2BaChain = MoveRow(y2BaChainX, y2BaChainY, -1);
                    y2BaChain.Queue = true;
                    y2BaChain.NoCondition = true;
                    w11LabelBook.Add(y2BaChain);
                    var y2BaGather = DistanceGatherRow(ba.UnitTag, ba.Position.X, ba.Position.Y, Settings.BlackrockSwTealTbThruChainDepth + Settings.BlackrockSwTealGatherGateTol);
                    y2BaGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames; // partner trigger: BA alternates B3/Y2
                    w11LabelBook.Add(y2BaGather);
                    w11LabelBook.Add(JumpRow(y2BaLoopStart));
                }
                AppendSpeedLoopTail(w11LabelBook, ybMineral, Settings.BlackrockSwTealTbThruChainDepth);
                SeedBook(w11.UnitTag, w11LabelBook, relativeFrame, "W11");

                // 12-B3 (W12): owner spec 2026-12-07 10:07 transit kept
                // (f0 walk SA); pin-and-burst canon 13:09 — hold OFF BA at
                // the west footprint, then a timed walk pins against BA
                // when B1 flips (~f61).
                RewriteTargets(assigned, w12.UnitTag, hatchTag, new[] { sa, ba });
                var w12LabelBook = new List<WorkerInstruction>
                {
                    GatherRow(sa.UnitTag, 0),                                      // 0: f0 mineral walk SA (transit)
                    MoveRow(westFootX, hatchery.Position.Y, 18),                   // 1: f18 west hatchery footprint — hold OFF BA
                    GatherRow(ba.UnitTag, 26),                                     // 2: f26 mineral walk to BA — arrives ~f61 as B1 flips (canon: no waiting on the mineral)
                };
                // First turn on BA: the f26 mineral walk never got a SMART
                // (owner 12/16 law — a bare walk leaves default mining).
                // Arrival-gated gather fires when BA is free or hf>=32.
                // Gate widened to the parked-waiter standoff (~1.2u): a 1.0u
                // gate never closes because the hf<32 park rule holds the
                // 1183 waiter at harvest range without closing distance
                // (stay6: B3 sat at idx3 from f69 on).
                var b3FirstGather = DistanceGatherRow(ba.UnitTag, ba.Position.X, ba.Position.Y, 1.5);
                // hf gate OFF (same wander law as the loop gather): the
                // f26 mineral-walk already parks B3 on B1 at BA; the SMART
                // lands via the send gate when BA frees.
                b3FirstGather.RequireHarvestFrames = -1;
                var b3FreeWait = HarvestFramesWaitRow(ba.UnitTag, -1);
                b3FreeWait.HarvestReleaseGate = true;
                b3FreeWait.HarvestReleaseFreeOnly = true;
                w12LabelBook.Add(b3FreeWait);
                w12LabelBook.Add(b3FirstGather);
                AppendSpeedLoopTail(w12LabelBook, ba, Settings.BlackrockSwTealTbThruChainDepth, 1.5, holdReturnForCargo: true, hfPartnerTrigger: false, waitForFree: true);
                SeedBook(w12.UnitTag, w12LabelBook, relativeFrame, "W12");
            }

            _w1Tag = w1.UnitTag;
            _w2Tag = w2.UnitTag;
            _w3Tag = w3.UnitTag;
            _w4Tag = w4.UnitTag;
            _w5Tag = w5.UnitTag;
            _saX = sa.Position.X;
            _saY = sa.Position.Y;
            _taTag = ta.UnitTag;
            if (ta.SmReturnPoint != null)
            {
                _taSmrX = ta.SmReturnPoint.X;
                _taSmrY = ta.SmReturnPoint.Y;
            }
            if (Settings.BlackrockSwTealLabelTest)
            {
                Console.WriteLine("[BLACKROCK-SW-TEAL] LABELTEST display map: W4=4-B2 W5=5-S1 W7=7-B1 W8=8-S3 (DrawText only — books unchanged)");
            }
            _seeded = true;
            var taRp = ta.ReturnPoint != null ? $"({ta.ReturnPoint.X:F3},{ta.ReturnPoint.Y:F3})" : "null";
            var taSmr = ta.SmReturnPoint != null ? $"({ta.SmReturnPoint.X:F3},{ta.SmReturnPoint.Y:F3})" : "null";
            var t4Desc = _t4Tag != 0 ? $"{_t4Tag}@({_t4X:F2},{_t4Y:F2})" : "off";
            Console.WriteLine($"[BLACKROCK-SW-TEAL] seeded 12 worker books at frame={frame} relative={relativeFrame} startIndex={startIndex} hatch={hatchTag} TA={ta.UnitTag} walk[{Settings.BlackrockSwTealWalkMineral}]={walkMineral.UnitTag} BA={ba.UnitTag} T3hug=({hatchery.Position.X + 2f:F2},{hatchery.Position.Y:F2}) T1move=f{Settings.BlackrockSwTealT1TaMoveFrame} T1aim={t1AimDesc} T2move=f{Settings.BlackrockSwTealT2MoveFrame} T2t={Settings.BlackrockSwTealT2CorridorT} T2mid=({t2X:F2},{t2Y:F2}) flip={flipDesc} park=({parkX:F2},{parkY:F2}) w4far={(w4FarMineral != null ? w4FarMineral.FinalLabel + ":" + w4FarMineral.UnitTag : "off")} t4={t4Desc} w5burst=f{Settings.BlackrockSwTealW5BurstFrame} w7park=f{Settings.BlackrockSwTealW7ParkFrame} TAtarget=({ta.Position.X:F2},{ta.Position.Y:F2}) TArp={taRp} TAsmr={taSmr}");
        }

        private void LogTelemetry(ResponseObservation observation, int relativeFrame)
        {
            _telemetryLogged = true;
            var units = observation.Observation.RawData.Units;
            foreach (var (name, tag) in new[] { ("W1", _w1Tag), ("W2", _w2Tag), ("W3", _w3Tag), ("W4", _w4Tag), ("W5", _w5Tag) })
            {
                var u = units.FirstOrDefault(x => x != null && x.Tag == tag);
                if (u == null)
                {
                    Console.WriteLine($"[BLACKROCK-SW-TEAL f{relativeFrame}] {name} tag={tag} NOT OBSERVED");
                    continue;
                }
                Console.WriteLine($"[BLACKROCK-SW-TEAL f{relativeFrame}] {name} tag={tag} pos=({u.Pos.X:F3},{u.Pos.Y:F3}) facing={u.Facing:F3} orders=[{string.Join(",", u.Orders.Select(o => o.AbilityId))}]");
            }
        }

        // 0.528-inside-the-hatchery return point on the mineral->hatchery
        // line (owner canon: "returning Cargo to a point 0.528 inside the
        // Hatchery then smart return before deceleration"). Ray from the
        // mineral center toward the hatchery center; first square-edge
        // crossing (half-width 2.75, measured: rim y=13.75 at center
        // y=16.5) + 0.528u further inside.
        private static (float, float) HatcheryReturnPoint(Vector2Dto mineral, Vector2Dto hatch)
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

        // Mineral rim stand point on the hatchery side: center + 0.75u
        // toward the hatchery (0.75u = measured rim-contact radius, brsx35
        // runs).
        private static (float, float) MineralRimStandPoint(Vector2Dto mineral, Vector2Dto hatch)
        {
            var dx = (double)hatch.X - mineral.X;
            var dy = (double)hatch.Y - mineral.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            return ((float)(mineral.X + 0.75 * dx), (float)(mineral.Y + 0.75 * dy));
        }

        // 0.528-inside-the-mineral move-thru probe point (owner spec
        // 2026-11-30 18:20: "A move thru of 0.528 inside the mineral may or
        // may not be possible, and may result in the worker trying to mine
        // the backside of the mineral"): 0.528u inside the 0.75u rim along
        // the approach line = 0.222u from center on the hatchery side.
        private static (float, float) MineralMoveThruPoint(Vector2Dto mineral, Vector2Dto hatch)
        {
            var dx = (double)hatch.X - mineral.X;
            var dy = (double)hatch.Y - mineral.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            const double depth = 0.75 - 0.528;
            return ((float)(mineral.X + depth * dx), (float)(mineral.Y + depth * dy));
        }

        private static float DistanceSquared(Vector2Dto a, Vector2Dto b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        private string _seedPendingLastWhy = string.Empty;
        private int _seedPendingLastFrame = -1;

        // Diagnostics (brs_s2sb2 post-mortem): the once-only log hid the
        // reason a run never seeded — log on reason CHANGE and re-log a
        // persistent reason every 200 frames instead of only the first.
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
                Console.WriteLine($"[BLACKROCK-SW-TEAL] seed pending: {why}");
            }
        }

        // W7 leaves the suicide squad only when an explicit B2 role is on.
        private static bool W7RoleActive() =>
            Settings.BlackrockSwTealB1Bb
            || Settings.BlackrockSwTealB2Race
            || Settings.BlackrockSwTealB7RaceFrame >= 0
            || Settings.BlackrockSwTealW7SaPartner;

        // --brst4gas (owner spec 2026-12-09 13:49 + 14:31 + 18:13): the
        // drone-first hatchling's one-trip book — SMART TB (mine TB once),
        // hf43 hold, then the rerouted return (the f897 screenshot: a straight
        // return meets 2-T2 head-on on the TB↔hatchery corridor; the f909
        // screenshot: a SOLID side-parked drone makes 2-T2 path AROUND it —
        // 18:13 "T4G needs Mineral Walk Before contact"):
        //   [2] MOVE to the EAST side of the hatchery (the T3hug point,
        //       hatchery + 2u E — the owner's arrow side), fired on the
        //       pickup edge (RequireCargo);
        //   [3] MINERAL WALK to M42-E12 (the --brsw4farwalk far mineral,
        //       NoCondition SMART walk) armed by RequirePartnerWithin=2.5 —
        //       BEFORE contact (2.5u is inside SC2's avoidance radius, so 2-T2
        //       phases through instead of pathing around), and under no
        // circumstance may the walk carry the drone 2-3u toward the ramp:
        //       the executor also passes the row once the partner is already
        //       past, so a pass that happened before the row armed can never
        //       park the book;
        //   [4] WAIT PartnerCrossedRelease — "once it has passed thru": the
        //       contact-then-separation state machine (the walk stays live
        //       while it blocks, and only a real through releases it);
        //   [5] the return-cargo SMART fires the frame [4] passes — from
        //       WHEREVER the drone stands, no move-back-to-the-side leg
        //       (18:13 "once it has passed thru it can return cargo"), then
        //       the queued VB move + plain queued BUILD_EXTRACTOR (13:49).
        // Null when TB/VB/M42/2-T2 can't be resolved from THIS game's live
        // data — the caller retries next frame (the TrySeed contract).
        private const float T4GasPartnerTriggerRange = 2.5f;
        // --brss2ta staging geometry (measured fix3/fix4/fix5): a harvest-leg
        // gather that arrives while TA's face is OCCUPIED gets engine-
        // bounced to a free mineral (fix3 f1098 -> SB, fix4 f1165 -> SB),
        // while an arrival early in the partner's FREE window parks as the
        // second worker (fix1 f2700, ~8f after the flip). The fix5 trace
        // measured T1's true solo cycle: harvest ~65f, FREE window (flip ->
        // walk-back arrival) only ~35f. The stage point sits EAST of the
        // TA->hatchery corridor (the deposit-landing side): the fix5 west
        // stage point's walk crossed the corridor, T1 resumed at the face
        // in S2's path, and the move died 1.2u short (f1088) — the book
        // then parked 0.02u outside the anchor tolerance for 4200 frames.
        // Sequencing law (fix5 cascade post-mortem): a NoCondition MOVE is
        // one-shot (the book consumed rows [4][5][6] on the deposit frame
        // and the gate's pass was spent before S2's body was in position),
        // so a gated position hold (the anchor recipe: TargetId=0 keeps
        // the hf clause inert, RequireHarvestFrames=0 makes it gated so
        // the cargo edge can't leak it) must separate the move from the
        // release gate.
        private const double S2TaStageDistance = 2.0;
        private static bool TryBuildT4GasBook(IEnumerable<Unit> stayUnits, ulong crossPartnerTag, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var tbEntry = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var liveTb = tbEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == tbEntry.UnitTag) : null;
            var vbEntry = Globals.CurrentMapData?.OrderedMainVespene?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(v => v != null && string.Equals(v.Label, "VB", StringComparison.OrdinalIgnoreCase));
            var liveVb = vbEntry?.Position != null && (vbEntry.Position.X != 0f || vbEntry.Position.Y != 0f)
                ? stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Neutral && u.Tag != 0
                    && IsGasGeyserType(u.UnitType)
                    && Math.Abs(u.Pos.X - vbEntry.Position.X) < 1.0f
                    && Math.Abs(u.Pos.Y - vbEntry.Position.Y) < 1.0f)
                : null;
            // The reroute's live anchors: the hatchery (the E-side point), the
            // M42-E12 far mineral (owner spec 14:31 "Mineral Walk to M42" —
            // the --brsw4farwalk target, resolved exactly like the W4 far
            // walk: ExpansionMineralLabels -> position -> live neutral unit),
            // and 2-T2 (the crossing partner, crossPartnerTag — W2 IS 2-T2, verified
            // brs_pool388_t4gas3: W2's book worker 4355260417 == the 2-T2
            // assignment ID).
            var liveHatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
            var m42Entry = (Globals.CurrentMapData?.ExpansionMineralLabels ?? new Dictionary<string, string>())
                .FirstOrDefault(kvp => string.Equals(kvp.Value, "M42-E12", StringComparison.OrdinalIgnoreCase));
            var m42Parts = m42Entry.Key?.Split(',');
            float m42X = 0, m42Y = 0;
            var m42PosOk = m42Parts != null && m42Parts.Length == 3
                && float.TryParse(m42Parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out m42X)
                && float.TryParse(m42Parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out m42Y);
            var liveM42 = m42PosOk
                ? stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Neutral && u.Tag != 0 && IsMineralFieldType(u.UnitType)
                    && Math.Abs(u.Pos.X - m42X) <= 0.5f && Math.Abs(u.Pos.Y - m42Y) <= 0.5f)
                : null;
            var liveHatchOk = liveHatch != null && liveHatch.Tag != 0;
            if (liveTb == null || vbEntry == null || vbEntry.HarvestPoint == null || (vbEntry.HarvestPoint.X == 0f && vbEntry.HarvestPoint.Y == 0f) || liveVb == null
                || !liveHatchOk || liveM42 == null || crossPartnerTag == 0)
            {
                return false;
            }

            var sideX = liveHatch.Pos.X + 2f; // the east footprint of the hatchery (the T3hug point precedent)
            var sideY = liveHatch.Pos.Y;

            book = new List<WorkerInstruction>
            {
                GatherRow(liveTb.Tag, 0), // SMART TB — mine TB (owner spec: the move at ~f787-788, the hatch frame)
                HarvestFramesWaitRow(liveTb.Tag, Settings.BlackrockSwTealFaceHarvestFrames), // hf43 — TB's active harvester count (T2 early, the drone once mining)
            };
            var sideMove = MoveRow(sideX, sideY, -1); // [2] the reroute's first leg — off the corridor, to the hatchery's east side
            sideMove.NoCondition = true;              // fires on the pickup edge, not at arrival
            sideMove.RequireCargo = true;             // only the drone's own carrying leg may start the reroute
            book.Add(sideMove);
            var m42Walk = GatherRow(liveM42.Tag, -1); // [3] the mineral walk — NoCondition SMART, stays live while [4] blocks
            m42Walk.RequirePartnerWithin = T4GasPartnerTriggerRange; // BEFORE contact (18:13) — 2-T2 phases through instead of pathing around
            m42Walk.CrossPartnerTag = crossPartnerTag;
            book.Add(m42Walk);
            book.Add(new WorkerInstruction                // [4] "once it has passed thru" — gate-only wait, the walk above stays the current order
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = liveTb.Tag,
                CrossPartnerTag = crossPartnerTag,
                PartnerCrossedRelease = true,
                PositionTolerance = 0f,                   // gate-only pass: never the position clause
            });
            var gasReturn = ReturnRow(liveTb.Tag, -1);    // [5] return cargo the frame the through completes — from wherever the drone stands (18:13), no side-point leg
            gasReturn.RequireCargo = true;                // the hf wait can pass on T2's 43rd frame — only the drone's own carrying leg may fire (brs_pool388c law)
            book.Add(gasReturn);
            var gasVbMove = MoveRow(vbEntry.HarvestPoint.X, vbEntry.HarvestPoint.Y, -1);
            gasVbMove.Queue = true;          // manifests the frame the deposit completes
            gasVbMove.NoCondition = true;
            book.Add(gasVbMove);             // then go to VB (the geyser's harvest standoff)
            book.Add(new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.BuildExtractor,
                TargetId = liveVb.Tag,
                TargetPointReference = "VB", // the executor's VB branch — plain build, no B3 trick morph/cancel
                RequireResources = true,
                NoCondition = true,          // the build-morph pass category (the pool-build precedent)
                Queue = true,                // chains behind the VB move; the game walks into range and builds
            });
            desc = $"TB={liveTb.Tag} -> side({sideX:F2},{sideY:F2}) -> M42 walk x2-T2({crossPartnerTag}) before-contact -> return-asap -> VB=({vbEntry.HarvestPoint.X:F2},{vbEntry.HarvestPoint.Y:F2}) geyser={liveVb.Tag}";
            return true;
        }

        // --brst4gas phase 2 (owner spec 2026-12-10 03:05 + 03:47): 16-T4G's
        // macro hatchery book — seeded ON the drone's SB carrying edge (the
        // caller gates carrying + at-SB-face). The book is the extractor
        // builder's shape verbatim (t4gas5, the run the owner's "Like the
        // previous Extractor Builder" cites: the walk SMART fired at the
        // pickup edge among the partner, the return fired from wherever the
        // drone stood) with the single partner widened to the crowd
        // ("Mineral Walk around all its fellow workers so they can pass
        // thru" — CrossAnySelfDrone):
        //   [0] MINERAL WALK to M42-E12 (NoCondition SMART), armed by ANY
        //       fellow drone within 2.5u BEFORE contact so the passer phases
        //       thru instead of pathing around;
        //   [1] WAIT the east-of-returners release (owner correction
        //       2026-12-10 06:25): the walk stays live until the drone's
        //       live X clears ALL carrying workers returning from TA — the
        //       contact-crossed release it replaced let the walk go after
        //       the FIRST pass (f1164, ~4u into the walk) instead of east
        //       of the TA return stream;
        //   [2] RETURN cargo from wherever it stands (the extractor
        //       builder's "once it has passed thru it can return cargo");
        //   [3] queued MOVE to the macro hatchery snap + 2.5 SE ("SE" per
        //       the owner 12-07 08:11 0.2-SE precedent: axis offset +2.5/-2.5);
        //   [4] WAIT bank >= 275 ("build a Hatchery at 275 bank");
        //   [5] BUILD_HATCHERY at the snap — the executor resolves the site
        //       live (Point = MacroHatcherySite), never this row's persist.
        // No E-side park leg: measured t4gas6 (the first attempt, a
        // side-move + position-pin variant) parked the drone at the
        // hatchery's east side and stalled there 3725 frames — (a) a plain
        // MOVE stops 0.75u short of its target (parked at (19.25,16.5) vs
        // the (18.50,16.50) pin, outside a 0.5u tolerance), and (b) no
        // worker path ever comes near the east side: all eight main
        // minerals are W/N of the hatchery (TA 17,10.5 … YA 10,16.5), so
        // every return corridor approaches from the far side and the
        // crowd-gated walk could never arm. The walk therefore fires among
        // the workers at the SB flip, exactly where the extractor
        // builder's fired.
        // Null when SB/M42/the snap can't be resolved from THIS game's live
        // data — the caller retries next frame (the TrySeed contract).
        private static bool TryBuildT4GasMhBook(IEnumerable<Unit> stayUnits, ulong workerTag, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var sbEntry = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SB", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var liveSb = sbEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == sbEntry.UnitTag) : null;
            // The release gate's corridor anchor: TA (owner spec 2026-12-10
            // 06:25 "Mineral walk until the worker is east of the workers
            // returning from TA").
            var taEntry = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            // The same live anchor as the gas book: the M42-E12 far mineral
            // (the walk target — the hatchery side point is NOT an anchor in
            // this book, see the comment above).
            var m42Entry = (Globals.CurrentMapData?.ExpansionMineralLabels ?? new Dictionary<string, string>())
                .FirstOrDefault(kvp => string.Equals(kvp.Value, "M42-E12", StringComparison.OrdinalIgnoreCase));
            var m42Parts = m42Entry.Key?.Split(',');
            float m42X = 0, m42Y = 0;
            var m42PosOk = m42Parts != null && m42Parts.Length == 3
                && float.TryParse(m42Parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out m42X)
                && float.TryParse(m42Parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out m42Y);
            var liveM42 = m42PosOk
                ? stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Neutral && u.Tag != 0 && IsMineralFieldType(u.UnitType)
                    && Math.Abs(u.Pos.X - m42X) <= 0.5f && Math.Abs(u.Pos.Y - m42Y) <= 0.5f)
                : null;
            // The macro hatchery snap — the same two-step resolution as the
            // mining manager's ResolveMacroHatcherySite (the latched
            // placement first, the owner-placement table as fallback).
            var placement = Globals.CurrentMapData?.MacroHatcheryPlacements?.ElementAtOrDefault(startIndex);
            Vector2Dto site = null;
            if (placement != null && (placement.X != 0f || placement.Y != 0f))
            {
                site = placement;
            }
            else
            {
                var townhall = Globals.CurrentMapData?.StartingTownHall?.ElementAtOrDefault(startIndex);
                if (townhall != null)
                {
                    var tableCenter = Services.MacroHatcheryPlacementService.MacroHatcheryOwnerPlacements.Get(
                        new Point2D { X = townhall.X, Y = townhall.Y });
                    if (tableCenter != null)
                    {
                        site = new Vector2Dto(tableCenter.X, tableCenter.Y, townhall.Z);
                    }
                }
            }
            if (liveSb == null || taEntry == null || liveM42 == null || site == null || workerTag == 0)
            {
                return false;
            }

            book = new List<WorkerInstruction>();
            var m42Walk = GatherRow(liveM42.Tag, -1); // [0] the mineral walk — NoCondition SMART, fires among the SB workers on the pickup edge
            m42Walk.RequirePartnerWithin = T4GasPartnerTriggerRange; // BEFORE contact — the passer phases thru instead of pathing around
            m42Walk.CrossPartnerTag = 0;            // any-fellow-worker mode (the crowd gates)
            m42Walk.CrossAnySelfDrone = true;       // owner 03:05 "around ALL its fellow workers"
            book.Add(m42Walk);
            book.Add(new WorkerInstruction                // [1] "Mineral walk until the worker is east of the workers returning from TA" (owner 06:25) — the walk stays live while this holds
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = taEntry.UnitTag,
                EastOfReturnersGate = true,
                EastOfReturnersMineralTag = taEntry.UnitTag,
                PositionTolerance = 0f,                   // gate-only pass: never the position clause
            });
            var mhReturn = ReturnRow(liveSb.Tag, -1); // [2] return cargo the frame the through completes — from wherever the drone stands, like the extractor builder
            mhReturn.RequireCargo = true;             // only the drone's own carrying leg may fire
            book.Add(mhReturn);
            var siteMove = MoveRow(site.X + 2.5f, site.Y - 2.5f, -1); // [3] to the snap + 2.5 SE (axis offset, the owner 08:11 0.2-SE precedent)
            siteMove.Queue = true;                    // manifests the frame the deposit completes
            siteMove.NoCondition = true;
            book.Add(siteMove);
            book.Add(new WorkerInstruction                // [4] "build a Hatchery at 275 bank" — the mineral-gated wait (the B3 macro-hatch precedent)
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireMinerals = 275,
            });
            book.Add(new WorkerInstruction                // [5] the terminal morph — the executor resolves the snap live (Point = MacroHatcherySite)
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.BuildHatchery,
                Point = WorkerInstructionPoint.MacroHatcherySite,
                NoCondition = true,
            });
            desc = $"SB={liveSb.Tag} -> M42 walk xANY before-contact -> EAST-OF-TA-RETURNERS release -> return-asap -> snap({site.X:F2},{site.Y:F2})+2.5SE -> 275 bank -> BUILD_HATCHERY";
            return true;
        }

        // --brsmh12 (owner spec 2026-12-10 13:07): the macro hatchery
        // builder's run book — T3's pool-run legs (the t3b burst/deposit/
        // thru/snap shape verbatim) with the POOL geometry re-aimed at the
        // macro hatchery site:
        //   [0] hf wait — passes at the builder's next TA flip (its own
        //       auto-cycle keeps mining until then, so the pickup edge is
        //       exactly the pool run's departure);
        //   [1] the burst — B = G + 4.0u on the TA->G line, G = the
        //       hatchery's deposit-circle (r 2.75) touch point on the
        //       hatchery->site line (the pool's G law, brs_pool4/5/6);
        //       queued + RequireCargo (the pool run fired at its own hf-gated
        //       flip and was always carrying; the gate only guards the edge
        //       case where TA's shared hf counter wraps on the PARTNER's
        //       flip while the builder is empty mid-cycle);
        //   [2] the deposit-circle return at the LIVE hatchery center,
        //       2.75 + --brspoolretd — "Returns Cargo ... the very next
        //       frame" (the pool run's deposit gate verbatim);
        //   [3] the queued thru 0.528 past the site on the G->site line
        //       ("a Move Thru Point to Avoid Deceleration");
        //   [4] the snap to the site, PositionTolerance 0.25 ("last frame
        //       move to" — the pool snap's shape);
        //   [5] WAIT --brsmh12buildbank (default 300, the hatchery cost);
        //   [6] BUILD_HATCHERY — the executor resolves the site live
        //       (Point = MacroHatcherySite, the verified t4gas row shape).
        // Null when TA/the hatchery/the site can't be resolved from THIS
        // game's live data — the caller retries next frame (the TrySeed
        // contract).
        // The macro hatchery snap for this game — the same two-step
        // resolution everywhere (the latched placement first, the
        // owner-placement table as fallback). Null when neither resolves.
        private static Vector2Dto ResolveMh12Site(int startIndex)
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

        private static bool TryBuildMh12Book(IEnumerable<Unit> stayUnits, ulong workerTag, OrderedMineral taEntry, Unit liveHatch, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var liveTa = taEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == taEntry.UnitTag) : null;
            if (liveTa == null || liveHatch == null || liveHatch.Tag == 0 || workerTag == 0)
            {
                return false;
            }
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var site = ResolveMh12Site(startIndex);
            if (site == null)
            {
                return false;
            }
            // G = the deposit-circle (r 2.75) touch point on the
            // hatchery->site line (the pool G law verbatim).
            var gX = (double)(site.X - liveHatch.Pos.X);
            var gY = (double)(site.Y - liveHatch.Pos.Y);
            var gLen = Math.Sqrt(gX * gX + gY * gY);
            if (gLen < 1e-6)
            {
                return false;
            }
            var gcX = (float)(liveHatch.Pos.X + 2.75 * gX / gLen);
            var gcY = (float)(liveHatch.Pos.Y + 2.75 * gY / gLen);
            // The TA->G burst line; B = 4.0u past G (the pool B law —
            // brs_pool7: far enough that the decel into B never starts
            // before the deposit gate crossing).
            var ldX = (double)gcX - liveTa.Pos.X;
            var ldY = (double)gcY - liveTa.Pos.Y;
            var ldLen = Math.Sqrt(ldX * ldX + ldY * ldY);
            if (ldLen < 1e-6)
            {
                return false;
            }
            ldX /= ldLen;
            ldY /= ldLen;
            var burstX = (float)(gcX + 4.0 * ldX);
            var burstY = (float)(gcY + 4.0 * ldY);
            // The thru point: --brsmh12thrudepth (default 3 x 0.528 = 1.584,
            // the owner's 15:15 "3 times the distance at top speed" law)
            // past the site on the G->site line. 0.528 sits inside the
            // engine's braking envelope at full cruise (measured
            // brs_pool13_mh12_bank220_spd: 5 frames of taper on the final
            // approach, ~1.5f lost).
            var tuX = gX / gLen;
            var tuY = gY / gLen;
            var thruX = (float)(site.X + Settings.BlackrockSwTealMh12ThruDepth * tuX);
            var thruY = (float)(site.Y + Settings.BlackrockSwTealMh12ThruDepth * tuY);

            book = new List<WorkerInstruction>
            {
                HarvestFramesWaitRow(taEntry.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames), // [0] the builder's own TA flip
            };
            var burst = MoveRow(burstX, burstY, -1);
            burst.Queue = true;          // manifests at the pickup edge, like the pool run's burst
            burst.NoCondition = true;
            burst.RequireCargo = true;   // only the builder's own departure leg may fire (the partner-flip guard)
            book.Add(burst);                                             // [1] the burst — defeats deceleration off the mineral
            book.Add(DistanceReturnRowAt(taEntry.UnitTag, liveHatch.Pos.X, liveHatch.Pos.Y, 2.75 + Settings.BlackrockSwTealPoolReturnDist)); // [2] deposit-circle gate — the very next frame
            var thru = MoveRow(thruX, thruY, -1);
            thru.Queue = true;
            thru.NoCondition = true;
            book.Add(thru);                                              // [3] the thru — depth per --brsmh12thrudepth
            if (!Settings.BlackrockSwTealMh12Past)
            {
                var snap = MoveRow(site.X, site.Y, -1);
                snap.PositionTolerance = 0.25f;
                book.Add(snap);                                              // [4] snap one frame before arrival
                book.Add(new WorkerInstruction                             // [5] the build bank gate
                {
                    InstructionSet = Set,
                    Command = WorkerInstructionCommand.Wait,
                    RequireMinerals = Settings.BlackrockSwTealMh12BuildBank,
                });
                book.Add(new WorkerInstruction                             // [6] the terminal morph — the executor resolves the snap live
                {
                    InstructionSet = Set,
                    Command = WorkerInstructionCommand.BuildHatchery,
                    Point = WorkerInstructionPoint.MacroHatcherySite,
                    NoCondition = true,
                    // Queue=true (the pool-build cascade law, brs_pool388_bank200):
                    // in the LATE runs the bank wait passes the SAME frame the
                    // snap move completes — an interrupting q=false build issued
                    // mid-cascade collides with the snap's same-frame move
                    // re-issue and the game cancels it (measured brs_pool13_mh12_
                    // bank220/280: BUILD issued, then ability->none, drone idle
                    // at the site, no structure). Queued, the build chains
                    // behind the snap and activates the frame the worker lands.
                    Queue = true,
                });
            }
            // --brspool388past: the book TERMINATES at the thru (the deep
            // 3x depth) — the phase-B driver in OnFrame watches the live
            // position and seeds the MOVE+BUILD overwrite one frame before
            // the site pass (owner spec 15:25). The snap/wait/build rows
            // above are omitted on purpose: they would stall at the deep
            // thru (the brake-to-stop row-completion law, measured
            // brs_pool13_mh12_thru3x).
            desc = $"TA={liveTa.Tag} burst=({burstX:F2},{burstY:F2}) G=({gcX:F2},{gcY:F2}) deposit=2.75+{Settings.BlackrockSwTealPoolReturnDist:F2} thru=({thruX:F2},{thruY:F2}) snap=({site.X:F2},{site.Y:F2}) buildbank={Settings.BlackrockSwTealMh12BuildBank}{(Settings.BlackrockSwTealMh12Past ? " PAST-DRIVER" : "")}";
            return true;
        }

        // --brsmh12b1 (owner spec 2026-12-11 05:58, restated and accepted;
        // 08:28 correction — the owner's points LITERALLY, no substitute
        // geometry): B1 flips on its own mineral (caller latches the
        // carrying pickup edge; the mineral comes from B1's runtime book,
        // not a label — measured brs_mh12_b1: B1 mines 3-SA at (14.00,10.50)
        // and flips f895, the owner's "B1 Flips f900", NOT BA at
        // (10.00,14.50)) ->
        // [0] move to --brsmh12b1aimn units NORTH OFF THE HATCHERY,
        // verbatim "Move to 5u North off the Hatchery" (default 5, the
        // owner's "Target 4 or 5U" sweep) — the aim is hatch+(0,aimn),
        // wherever B1 actually stands ->
        // Y3 mineral-walks to M42 at seed+15 (owner f915) so B1 passes
        // through it -> [2] the move is RE-ISSUED at seed+20 (owner f920)
        // -> [3] the SMART return fires AT THE APEX NEXT TO THE HATCHERY:
        // the gate is the pool deposit-circle law (r 2.75 +
        // --brspoolretdist) around the hatchery center, so it fires
        // wherever the worker's actual route crests the circle — the
        // geometric apex on a clear line, the route's crest around the
        // footprint on a crossing line -> deposit -> [5] the no-drag exit
        // leg aimed 6u north / 3u west of the hatchery -> [6] a gated
        // position hold at the exit aim (the anchor recipe: TargetId=0 +
        // RequireHarvestFrames=0, position-only) -> [7] the queued move-thru
        // on the EXIT-AIM->site line at --brsmh12thrudepth past the site.
        // The book TERMINATES there — the --brsmh12past phase-B driver
        // watches the live position and seeds MOVE one frame before the
        // site pass + the chained build.
        //
        // The thru is computed on the exit-aim->site line (NOT unit
        // site->hatchery like the T1/T2 book): the travel line IS
        // exit-aim->site, and with the thru 1.584 past the site the
        // run-in converges on the site's y — the driver's 0.35 perp
        // corridor holds even if the hold passes up to its 0.8 tolerance
        // off the aim (perp at site ≈ 0.076 x |P.y - site.y|).
        // --brsmh12b1 STEP BUILDING (owner 2026-12-11 08:51 "do 1, Only 1";
        // legs added one verified step at a time, the owner steps through in
        // VS): (1) 09:05 — when B1 flips, a move to hatch+(--brsmh12b1aimn,
        // default 5) north; (2) 09:26 — build-level Y3 SMARTs on YA at
        // ABSOLUTE f912 + f922 (the fire block below, not rows here);
        // (3) 09:35 — the SMART return cargo at ABSOLUTE
        // --brsmh12b1retframe (default 932; NoCondition row: the absolute
        // RequireFrame floor is the only gate — the executor bypasses the
        // position gates for NoCondition rows and the RequireFrame floor
        // holds it until f932 — plus the RequireCargo guard), then a move
        // to hatch+(--brsmh12b1exite, default 3)E / (--brsmh12b1exitn,
        // default 6)N on the deposit-edge release; (4) 09:51 — the
        // move-thru past the MH site (site + --brsmh12thrudepth on the
        // exit-aim->site unit line) at ABSOLUTE --brsmh12b1thrframe
        // (default 955; NoCondition + RequireFrame, NO RequireCargo — the
        // worker is empty after the deposit). The book TERMINATES at the
        // thru; the --brsmh12past phase-B driver snaps MOVE+BUILD one
        // frame before the site pass. (The liveMineral arg stays: the
        // return row targets it and the caller logs it.)
        private static bool TryBuildMh12B1Book(IEnumerable<Unit> stayUnits, ulong workerTag, Unit liveMineral, Unit liveHatch, int seedFrame, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var worker = workerTag != 0 ? stayUnits.FirstOrDefault(u => u != null && u.Tag == workerTag) : null;
            if (worker == null || liveHatch == null || liveHatch.Tag == 0 || liveMineral == null)
            {
                return false;
            }
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var site = ResolveMh12Site(startIndex);
            if (site == null)
            {
                return false;
            }
            var aim1X = liveHatch.Pos.X;
            var aim1Y = liveHatch.Pos.Y + Settings.BlackrockSwTealMh12B1AimNorth; // the owner's "5u North of the Hatchery" (4 — the "4 or 5U" sweep — via --brsmh12b1aimn=4)
            var exitX = liveHatch.Pos.X + Settings.BlackrockSwTealMh12B1ExitEast;   // the owner's "3E 6N of the Hatchery"
            var exitY = liveHatch.Pos.Y + Settings.BlackrockSwTealMh12B1ExitNorth;
            // The thru: site + --brsmh12thrudepth on the exit-aim->site unit
            // line (the established past-driver recipe — the run line the
            // phase-B driver expects to snap on).
            var tEx = (double)site.X - exitX;
            var tEy = (double)site.Y - exitY;
            var tLen = Math.Sqrt(tEx * tEx + tEy * tEy);
            if (tLen < 1e-6)
            {
                return false;
            }
            var thruX = (float)(site.X + Settings.BlackrockSwTealMh12ThruDepth * tEx / tLen);
            var thruY = (float)(site.Y + Settings.BlackrockSwTealMh12ThruDepth * tEy / tLen);
            book = new List<WorkerInstruction>();
            var b1Go = MoveRow(aim1X, aim1Y, -1);
            b1Go.NoCondition = true;       // fire-and-forget (the fix5 law: the book passes it at the seed cascade)
            b1Go.RequireCargo = true;      // only the departure leg may fire (the partner-flip guard)
            book.Add(b1Go);                // [0] step 1 — the flip move to 5u north off the hatchery
            book.Add(new WorkerInstruction // [1] step 2 (owner f932) — the SMART return cargo: NoCondition (position gates bypassed) + the ABSOLUTE RequireFrame floor (holds until f932) + RequireCargo
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.Return,
                TargetId = liveMineral.Tag,
                RequireFrame = Settings.BlackrockSwTealMh12B1ReturnFrame,
                NoCondition = true,
                RequireCargo = true,
            });
            book.Add(new WorkerInstruction // [2] deposit-edge release — no gates: the cargo-handoff edge is the only pass
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                PositionTolerance = 0f,
            });
            var b1Exit = MoveRow(exitX, exitY, -1);
            b1Exit.NoCondition = true;
            book.Add(b1Exit);              // [3] the exit move — 3E / 6N of the hatchery, fired on the deposit edge
            var b1Thru = MoveRow(thruX, thruY, -1);
            b1Thru.NoCondition = true;     // frame-floor row: the ABSOLUTE RequireFrame holds it until f955, position gates bypassed
            b1Thru.RequireFrame = Settings.BlackrockSwTealMh12B1ThruFrame;
            book.Add(b1Thru);              // [4] step 3 (owner f955) — the move-thru past the MH site; BOOK TERMINATES (the --brsmh12past phase-B driver snaps MOVE+BUILD before the site pass)
            desc = $"mineral={liveMineral.Tag} aim1=({aim1X:F2},{aim1Y:F2}) retFrame={Settings.BlackrockSwTealMh12B1ReturnFrame} exit=({exitX:F2},{exitY:F2}) thrFrame={Settings.BlackrockSwTealMh12B1ThruFrame} thru=({thruX:F2},{thruY:F2}) site=({site.X:F2},{site.Y:F2})";
            return true;
        }

        // --brsmh12s3 (owner 2026-12-11 10:23 "S3 When S3 flips on f900
        // give it a move to 8 East of the Hatchery"; 10:41 "Make the move
        // to 1.5u N/ 8u E, return cargo f933"; 11:13/11:19 "get the
        // telemetry from the return and calculate the last leg to the
        // MH ... please put the last leg in the profile"): five rows —
        // (0) the carry move to hatch+(--brsmh12s3east, default 8)E /
        // (--brsmh12s3north, default 1.5)N fired CARRYING on S3's pickup
        // edge; (1) the SMART return cargo at ABSOLUTE
        // --brsmh12s3retframe (default 933; NoCondition + RequireFrame,
        // same construction as the B1 f932 return; the mineral is S3's
        // own, resolved by the caller); (2) the deposit-edge release;
        // (3) the exit move back to the SAME 1.5N/8E aim on the deposit
        // edge — measured on the 11:11 trace the deposit lands f936 at
        // (17.93,14.06) and that aim lies ~on the deposit->site line
        // (slopes 0.579 vs 0.562), so the exit leg IS the calculated
        // last-leg line; (4) the move-thru past the MH site (site +
        // --brsmh12thrudepth on the exit-aim->site unit line) at
        // ABSOLUTE --brsmh12s3thrframe (default 955 = ramp end: 18f
        // standstill ramp from the f936 deposit -> cruise ~f954; site
        // pass ~f1050, B1's 1051). The book TERMINATES at the thru; the
        // --brsmh12past phase-B driver snaps MOVE+BUILD one frame before
        // the site pass.
        private static bool TryBuildMh12S3Book(IEnumerable<Unit> stayUnits, ulong workerTag, ulong mineralTag, Unit liveHatch, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var worker = workerTag != 0 ? stayUnits.FirstOrDefault(u => u != null && u.Tag == workerTag) : null;
            if (worker == null || liveHatch == null || liveHatch.Tag == 0 || mineralTag == 0)
            {
                return false;
            }
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var site = ResolveMh12Site(startIndex);
            if (site == null)
            {
                return false;
            }
            var aimX = liveHatch.Pos.X + Settings.BlackrockSwTealMh12S3East;
            var aimY = liveHatch.Pos.Y + Settings.BlackrockSwTealMh12S3North;
            // The thru: site + --brsmh12thrudepth on the exit-aim->site
            // unit line (the established past-driver recipe).
            var tEx = (double)site.X - aimX;
            var tEy = (double)site.Y - aimY;
            var tLen = Math.Sqrt(tEx * tEx + tEy * tEy);
            if (tLen < 1e-6)
            {
                return false;
            }
            var thruX = (float)(site.X + Settings.BlackrockSwTealMh12ThruDepth * tEx / tLen);
            var thruY = (float)(site.Y + Settings.BlackrockSwTealMh12ThruDepth * tEy / tLen);
            book = new List<WorkerInstruction>();
            var s3Go = MoveRow(aimX, aimY, -1);
            s3Go.NoCondition = true;       // fire-and-forget (the fix5 law: the book passes it at the seed cascade)
            s3Go.RequireCargo = true;      // only the departure leg may fire (the partner-flip guard)
            book.Add(s3Go);                // [0] step 1 — the flip move to 1.5u N / 8u E of the hatchery
            book.Add(new WorkerInstruction // [1] step 2 (owner f933) — the SMART return cargo: NoCondition (position gates bypassed) + the ABSOLUTE RequireFrame floor (holds until f933) + RequireCargo
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.Return,
                TargetId = mineralTag,
                RequireFrame = Settings.BlackrockSwTealMh12S3ReturnFrame,
                NoCondition = true,
                RequireCargo = true,
            });
            book.Add(new WorkerInstruction // [2] deposit-edge release — no gates: the cargo-handoff edge is the only pass
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                PositionTolerance = 0f,
            });
            var s3Exit = MoveRow(aimX, aimY, -1);
            s3Exit.NoCondition = true;
            book.Add(s3Exit);              // [3] the exit move — back out the 1.5N/8E line from the deposit edge, the ramp runs during f936-954
            var s3Thru = MoveRow(thruX, thruY, -1);
            s3Thru.NoCondition = true;     // frame-floor row: the ABSOLUTE RequireFrame holds it until f955, position gates bypassed
            s3Thru.RequireFrame = Settings.BlackrockSwTealMh12S3ThruFrame;
            book.Add(s3Thru);              // [4] the move-thru past the MH site (calculated last leg); BOOK TERMINATES — the --brsmh12past driver snaps MOVE+BUILD before the site pass
            desc = $"mineral={mineralTag} aim=({aimX:F2},{aimY:F2}) retFrame={Settings.BlackrockSwTealMh12S3ReturnFrame} thrFrame={Settings.BlackrockSwTealMh12S3ThruFrame} thru=({thruX:F2},{thruY:F2}) site=({site.X:F2},{site.Y:F2})";
            return true;
        }

        // 14-T4 self-onboard (the 14:18 fix, OnboardTempDrone mirror —
        // OnboardTempDrone is private build-manager machinery and the
        // temp specs are exhausted by 13-T4's hatchling, so the
        // pool-drone is [TEMP DRONE SKIP] and no assigned entry ever
        // exists). The executor walks ASSIGNED workers only
        // (BabySharkMiningManager's book loop iterates
        // _mapData.AssignedWorkers[startIndex] and skips tags without a
        // RuntimeWorkers entry), so the hatchling needs BOTH the team
        // assignment entry (team-based lookups) and the
        // AssignedWorkerDto record (the executor's list, one SA template
        // target — owner 2026-12-11 16:43: 14-T4 starts as an "S" worker,
        // role S4, replacing S3 as the SA pair) — all resolved from THIS
        // game's map/assignment data, never hardcoded. Returns false
        // (with the concrete missing data) instead of inventing a target.
        private static bool TryOnboard14T4(Unit hatchling, int startIndex, List<AssignedWorkerDto> assigned, int frame)
        {
            if (hatchling == null || assigned == null)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={frame} 14-T4 self-onboard FAILED — {(assigned == null ? "no assigned list for this spawn" : "no hatchling unit")}");
                return false;
            }
            var template = assigned
                .SelectMany(worker => worker?.MiningTargets ?? new List<MiningTargetDto>())
                .FirstOrDefault(candidate => string.Equals(candidate?.ResourceLabel, "SA", StringComparison.OrdinalIgnoreCase));
            if (template == null)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={frame} 14-T4 self-onboard FAILED — no SA mining target template in assignments");
                return false;
            }
            var teams = Globals.CurrentMapData?.TeamPatchAssignments?.ElementAtOrDefault(startIndex);
            var team = teams?.FirstOrDefault(candidate => candidate?.Minerals?.Any(mineral =>
                string.Equals(mineral?.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase)) == true);
            if (team == null)
            {
                Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={frame} 14-T4 self-onboard FAILED — no team assignment holds SA");
                return false;
            }
            team.Workers.Add(new WorkerEntryDto
            {
                UnitTag = hatchling.Tag,
                UnitType = hatchling.UnitType,
                Position = new Vector2Dto(hatchling.Pos.X, hatchling.Pos.Y, hatchling.Pos.Z),
                Label = "S4",
                StartLabel = "S4",
                FinalLabel = "S4",
                FirstSeenFrame = frame,
                FirstSeenPosition = new Vector2Dto(hatchling.Pos.X, hatchling.Pos.Y, hatchling.Pos.Z),
                IsCompleted = true,
                OrderAbilityIds = hatchling.Orders?.Select(o => (int)o.AbilityId).ToList() ?? new List<int>(),
            });
            var assignedWorker = new AssignedWorkerDto
            {
                UnitID = hatchling.Tag,
                Role = "S4",
                TownHallUnitID = template.TownHallUnitId,
                CurrentXY = new Vector2Dto(hatchling.Pos.X, hatchling.Pos.Y, hatchling.Pos.Z),
                Mti = 0,
            };
            assignedWorker.MiningTargets.Add(Clone14T4Target(template));
            assigned.Add(assignedWorker);
            Console.WriteLine($"[BLACKROCK-SW-TEAL STAY] frame={frame} 14-T4 self-onboarded tag={hatchling.Tag} role=S4 target=SA unit={template.ResourceUnitId} townhall={template.TownHallUnitId} (temp specs exhausted by 13-T4's hatchling)");
            return true;
        }

        private static MiningTargetDto Clone14T4Target(MiningTargetDto source)
        {
            return new MiningTargetDto
            {
                ResourceLabel = source.ResourceLabel,
                FromResourceLabel = source.FromResourceLabel,
                ToResourceLabel = source.ToResourceLabel,
                ResourceUnitId = source.ResourceUnitId,
                TownHallUnitId = source.TownHallUnitId,
                ResourcePosition = source.ResourcePosition,
                FromHarvestPoint = source.FromHarvestPoint,
                ToHarvestPoint = source.ToHarvestPoint,
                HarvestPoint = source.HarvestPoint,
                SmHarvestPoint = source.SmHarvestPoint,
                ReturnPoint = source.ReturnPoint,
                SmReturnPoint = source.SmReturnPoint,
                IsSpeedMining = source.IsSpeedMining,
                IsABSwitch = source.IsABSwitch,
                IsInitialMineralAssignment = source.IsInitialMineralAssignment,
            };
        }

        // 14-T4 SA pair book (owner spec 2026-12-11 16:43 "14-T4 Should
        // replace S3 as the mining pair on SA ... should probably Start as
        // an 'S' worker" — replaces the 14:06 TB-assignment book): the
        // hatched pool-drone transits mineral-walk transparent to SA (the
        // owner's f788 leg — thru T2, angled around TA), then runs the SA
        // partner speed loop — AppendSpeedLoopTail's exact row shapes for
        // SA (hf43 wait on SA's active harvester = S1's count -> queued
        // flip -> distance return -> queued chain -> partner-trigger
        // gather -> jump) with holdReturnForCargo TRUE (the stay7 law: a
        // walking-in pair's return passes on the partner's count while
        // this worker is still empty — RequireCargo is the engine-measured
        // hold). The parked partner pounces when SA frees and the loop
        // self-organizes into S1/14-T4 alternation, the seat S3 held.
        // MovFrame/SmartFrame (the retired TB legs) are no longer read.
        private static bool TryBuild14T4Book(IEnumerable<Unit> stayUnits, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var saEntry = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "SA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var liveSa = saEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == saEntry.UnitTag) : null;
            var liveHatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
            if (liveSa == null || liveHatch == null || liveHatch.Tag == 0)
            {
                return false;
            }
            var walkRow = GatherRow(liveSa.Tag, -1); // [0] the f788 mineral-walk transit to SA — transparent thru T2, angled around TA
            walkRow.NoCondition = true;
            walkRow.RequireFrame = Settings.BlackrockSwTeal14T4WalkFrame;
            var (saRpX, saRpY) = HatcheryReturnPoint(saEntry.Position, new Vector2Dto(liveHatch.Pos.X, liveHatch.Pos.Y, liveHatch.Pos.Z));
            var saUx = (double)(liveHatch.Pos.X - saEntry.Position.X);
            var saUy = (double)(liveHatch.Pos.Y - saEntry.Position.Y);
            var saLen = Math.Sqrt(saUx * saUx + saUy * saUy);
            if (saLen < 1e-6)
            {
                return false;
            }
            var saDepth = Settings.BlackrockSwTealTaThruChainDepth;
            var saLoopStart = 1; // the hf43 wait
            var saFlip = MoveRow(saRpX, saRpY, -1);
            saFlip.Queue = true;
            saFlip.NoCondition = true;
            var saRet = DistanceReturnRow(saEntry.UnitTag, Settings.BlackrockSwTealReturnDist);
            saRet.RequireCargo = true; // the stay7 walking-in pair hold
            var saChain = MoveRow(
                (float)(saEntry.Position.X + saDepth * saUx / saLen),
                (float)(saEntry.Position.Y + saDepth * saUy / saLen),
                -1);
            saChain.Queue = true;
            saChain.NoCondition = true;
            var saGather = DistanceGatherRow(saEntry.UnitTag, saEntry.Position.X, saEntry.Position.Y, saDepth + Settings.BlackrockSwTealGatherGateTol);
            saGather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames; // partner trigger: SA alternates S1/14-T4
            book = new List<WorkerInstruction>
            {
                walkRow,
                HarvestFramesWaitRow(saEntry.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames),
                saFlip,
                saRet,
                saChain,
                saGather,
                JumpRow(saLoopStart),
            };
            desc = $"sa={liveSa.Tag} walkFrame={Settings.BlackrockSwTeal14T4WalkFrame} rp=({saRpX:F2},{saRpY:F2}) chain=({saChain.LiteralX:F2},{saChain.LiteralY:F2}) — SA partner loop (S3's seat)";
            return true;
        }

        // --brss2ta (owner spec 2026-12-10 17:45): S2's TA transfer book.
        // The caller latches the SB PICKUP EDGE (S2 carrying, ≤2.5u from SB —
        // "S2 flips on SB"); the previous mid-return latch caught S2 EMPTY
        // (its load was already deposited), the SB re-trip never engaged, and
        // the M42 walk fired empty — the RequireCargo return row then held
        // (the brs_pool388c law) for an 878-frame runaway (f903->f1819,
        // brs_pool13_mh12_s2ta_bank220). Measured on the fix1 trace: a raw
        // gather order does NOT force a deposit — S2's buff stayed on from
        // f908 to f2619 while it walked the M42 leg CARRYING (a carrying
        // worker walks to the target mineral holding its cargo; only on
        // arrival, unable to harvest, does the engine re-plan a return).
        // The book is therefore the owner's original shape minus the SB
        // re-trip:
        //   [0] mineral walk to M42 (NoCondition SMART — the 16-T4G walk row),
        //       fired carrying — transparent through the TA return stream;
        //   [1] east-of-TA-returners release (owner 06:25 gate verbatim) —
        //       the walk stays live while it holds;
        //   [2] return-asap RequireCargo — deposits from wherever the walk
        //       released it (the raw-gather walk kept the cargo, so the gate
        //       passes);
        //   [3] plain Wait — no gates: passes on the cargo-handoff edge (the
        //       deposit frame);
        //   [4] stage MOVE — one-shot NoCondition, fires on the deposit-edge
        //       pass; parks S2 EAST of the TA->hatchery corridor (the
        //       deposit-landing side — never crosses T1's return stream,
        //       the fix5 move-death law);
        //   [5] stage-position hold — the anchor recipe (TargetId=0 +
        //       RequireHarvestFrames=0): ONLY the position clause can pass,
        //       so the deposit-frame cascade can not spend the gate before
        //       S2's body is in position (the fix5 cascade law);
        //   [6] TA-free release — HarvestReleaseGate FREE-ONLY: passes ONLY
        //       when TA has no active harvester (T1's flip). The default
        //       gate's 32-frame accumulated clause fires ~33f before the
        //       flip — inside the owner's >15-frames-remaining SMART=wander
        //       ban (2026-12-07 13:43). Measured free window ~35f;
        //   [7] the pounce — q=false SMART ~2u at the free-frame: a raw
        //       gather walks in transparent (the f916 M42-walk law) and
        //       lands ~8-9f into the free window — the fix1-proven parking
        //       arrival (f2700 = flip+8). An occupied-face arrival bounces
        //       to a free mineral (fix3 f1098, fix4 f1165 — both to SB);
        //   [8] the T2-switch first-cycle anchor (taStay block verbatim) —
        //       holds the hfWait until S2 is at TA's stand (the hfWait reads
        //       TA's ACTIVE harvester — a partner mid-harvest — and would
        //       cascade the flip rows during the inbound walk without it);
        //   [9..14] the champion TA speed-mine loop (hf43 -> queued flip move
        //       -> distance return -> queued chain -> distance gather), jump
        //       back to [9].
        // Null when SB/TA/M42/the hatchery can't be resolved from THIS
        // game's live data — the caller retries next frame (the TrySeed
        // contract).
        private static bool TryBuildS2TaBook(IEnumerable<Unit> stayUnits, ulong workerTag, OrderedMineral sbEntry, out List<WorkerInstruction> book, out string desc)
        {
            book = null;
            desc = string.Empty;
            var liveSb = sbEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == sbEntry.UnitTag) : null;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var taEntry = Globals.CurrentMapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .FirstOrDefault(m => m != null && string.Equals(m.FinalLabel, "TA", StringComparison.OrdinalIgnoreCase) && m.UnitTag != 0);
            var liveTa = taEntry != null ? stayUnits.FirstOrDefault(u => u != null && u.Tag == taEntry.UnitTag) : null;
            var liveHatch = stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_HATCHERY);
            // The M42 walk anchor — the same ExpansionMineralLabels lookup as
            // the 16-T4G books (the walk target, resolved live by position).
            var m42Entry = (Globals.CurrentMapData?.ExpansionMineralLabels ?? new Dictionary<string, string>())
                .FirstOrDefault(kvp => string.Equals(kvp.Value, "M42-E12", StringComparison.OrdinalIgnoreCase));
            var m42Parts = m42Entry.Key?.Split(',');
            float m42X = 0, m42Y = 0;
            var m42PosOk = m42Parts != null && m42Parts.Length == 3
                && float.TryParse(m42Parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out m42X)
                && float.TryParse(m42Parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out m42Y);
            var liveM42 = m42PosOk
                ? stayUnits.FirstOrDefault(u => u != null && u.Alliance == Alliance.Neutral && u.Tag != 0 && IsMineralFieldType(u.UnitType)
                    && Math.Abs(u.Pos.X - m42X) <= 0.5f && Math.Abs(u.Pos.Y - m42Y) <= 0.5f)
                : null;
            if (liveSb == null || liveTa == null || liveHatch == null || liveHatch.Tag == 0 || liveM42 == null || workerTag == 0)
            {
                return false;
            }

            var hatchDto = new Vector2Dto(liveHatch.Pos.X, liveHatch.Pos.Y, liveHatch.Pos.Z);
            var (taRpX, taRpY) = HatcheryReturnPoint(taEntry.Position, hatchDto);
            // TA chain point — the taStay loop geometry verbatim (direction
            // TA->hatchery, TaThruChainDepth @ TaThruDeg).
            var taUx = (double)(hatchDto.X - taEntry.Position.X);
            var taUy = (double)(hatchDto.Y - taEntry.Position.Y);
            var taULen = Math.Sqrt(taUx * taUx + taUy * taUy);
            if (taULen < 1e-6)
            {
                return false;
            }
            var taTheta = Settings.BlackrockSwTealTaThruDeg * Math.PI / 180.0;
            var taChainX = (float)(taEntry.Position.X + Settings.BlackrockSwTealTaThruChainDepth * (taUx / taULen * Math.Cos(taTheta) - taUy / taULen * Math.Sin(taTheta)));
            var taChainY = (float)(taEntry.Position.Y + Settings.BlackrockSwTealTaThruChainDepth * (taUx / taULen * Math.Sin(taTheta) + taUy / taULen * Math.Cos(taTheta)));

            book = new List<WorkerInstruction>
            {
                GatherRow(liveM42.Tag, -1), // [0] mineral walk to M42, fired CARRYING on the SB pickup edge — a raw gather order keeps the cargo (the fix1 trace: buff on f908->f2619), so the walk is transparent through the TA return stream while S2 still holds the SB load (the owner's collision-avoidance return leg)
            };
            book.Add(new WorkerInstruction // [1] east-of-TA-returners release (owner 06:25 gate verbatim) — S2 is still carrying when it passes the return stream
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = taEntry.UnitTag,
                EastOfReturnersGate = true,
                EastOfReturnersMineralTag = taEntry.UnitTag,
                PositionTolerance = 0f,
            });
            var s2Ret = ReturnRow(sbEntry.UnitTag, -1); // [2] return-asap from wherever the walk released it — RequireCargo passes because the raw-gather walk never deposited
            s2Ret.RequireCargo = true;
            book.Add(s2Ret);
            book.Add(new WorkerInstruction // [3] deposit-edge release — no gates, so the cargo-handoff edge (CargoReturned) is the only pass and it fires the deposit frame
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                PositionTolerance = 0f,
            });
            // [4] stage MOVE — one-shot NoCondition, fires on the deposit-edge
            // pass; the stage point is EAST of the TA->hatchery corridor (the
            // deposit-landing side) so the walk from the deposit landing never
            // crosses T1's return stream (fix5: the west stage path crossed
            // it, T1 resumed at the face in S2's path, and the move died 1.2u
            // short at f1088 — the book then sat 0.02u outside the anchor
            // tolerance for 4200 frames).
            var s2Stage = MoveRow(
                (float)(taEntry.Position.X + S2TaStageDistance * taUy / taULen),
                (float)(taEntry.Position.Y - S2TaStageDistance * taUx / taULen),
                -1);
            s2Stage.NoCondition = true;
            book.Add(s2Stage);
            book.Add(new WorkerInstruction // [5] stage-position hold — the anchor recipe verbatim: TargetId=0 keeps the harvest-frames clause inert (TargetId != 0 is required for that clause), RequireHarvestFrames=0 makes this a GATED wait so the deposit-frame cargo edge can't leak it, PositionTolerance is the ONLY pass. Fix5 died without this row: the NoCondition MOVE is fire-and-forget, so the book consumed the gate and the pounce ON the deposit frame (TA happened to be free) and the gate's pass was spent before S2's body was in position.
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                LiteralX = s2Stage.LiteralX,
                LiteralY = s2Stage.LiteralY,
                PositionTolerance = 0.35f,
                RequireHarvestFrames = 0, // inert (TargetId=0) — gated-wait status only
            });
            book.Add(new WorkerInstruction // [6] TA-free release — FREE-ONLY: passes ONLY when TA has no active harvester (T1's flip, or T1 mid-return). The default gate's 32-frame accumulated clause would fire ~33f before the flip — inside the owner's >15-frames-remaining SMART=wander ban (2026-12-07 13:43). Fix5 trace: T1 solo harvest ~65f, free window ~35f.
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = taEntry.UnitTag,
                HarvestReleaseGate = true,
                HarvestReleaseFreeOnly = true,
                PositionTolerance = 0f, // gate-only wait: never the position clause, never the cargo-handoff edge (gated waits are excluded from it)
            });
            book.Add(GatherRow(taEntry.UnitTag, -1)); // [7] the pounce — q=false SMART ~2u at the free-frame; a raw gather walks in transparent (the f916 M42-walk law, immune to the corridor collisions that killed the fix5 plain MOVE) and lands ~8-9f into the ~35f free window — the fix1-proven parking arrival (f2700 = flip+8). Occupied-face arrivals bounce to a free mineral (fix3 f1098, fix4 f1165 — both to SB); the fix2 QUEUED long walk died behind the book's own q=false return.
            book.Add(new WorkerInstruction // [8] first-cycle anchor — hold until S2 is at TA's stand
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                LiteralX = (float)(taEntry.Position.X + 0.35 * taUx / taULen),
                LiteralY = (float)(taEntry.Position.Y + 0.35 * taUy / taULen),
                PositionTolerance = 0.6f,
                RequireHarvestFrames = 0, // inert — makes this a GATED wait so the cargo-handoff edge can't leak it
            });
            var s2LoopStart = book.Count;
            book.Add(HarvestFramesWaitRow(taEntry.UnitTag, Settings.BlackrockSwTealFaceHarvestFrames)); // [9] TA loop start
            var s2Flip = MoveRow(taRpX, taRpY, -1);
            s2Flip.Queue = true;
            s2Flip.NoCondition = true;
            book.Add(s2Flip); // [10] queued flip move
            book.Add(DistanceReturnRow(taEntry.UnitTag, Settings.BlackrockSwTealReturnDist)); // [11]
            var s2Chain = MoveRow(taChainX, taChainY, -1);
            s2Chain.Queue = true;
            s2Chain.NoCondition = true;
            book.Add(s2Chain); // [12] queued chain move-thru
            var s2Gather = DistanceGatherRow(taEntry.UnitTag, taEntry.Position.X, taEntry.Position.Y, Settings.BlackrockSwTealTaThruChainDepth + Settings.BlackrockSwTealGatherGateTol); // [13]
            s2Gather.RequireHarvestFrames = Settings.BlackrockSwTealGatherHarvestFrames; // the champion NoDecel partner-walk trigger
            book.Add(s2Gather);
            book.Add(JumpRow(s2LoopStart)); // [14]
            desc = $"M42 walk={liveM42.Tag} (carrying — raw gather keeps the cargo) x-east-of-TA-returners -> return-asap -> deposit-edge -> stage=({s2Stage.LiteralX:F2},{s2Stage.LiteralY:F2}) -> pos-hold -> TA-free gate -> pounce TA={liveTa.Tag} (q=false) -> anchor+loop TArp=({taRpX:F2},{taRpY:F2}) chain=({taChainX:F2},{taChainY:F2}) hf{Settings.BlackrockSwTealFaceHarvestFrames}";
            return true;
        }

        // Geyser unit types, mirrored from ExtractorTrickService.IsGas (the
        // VB live lookup's contract).
        private static bool IsGasGeyserType(uint unitType)
        {
            return unitType == (uint)UnitTypes.NEUTRAL_VESPENEGEYSER
                || unitType == (uint)UnitTypes.NEUTRAL_RICHVESPENEGEYSER
                || unitType == (uint)UnitTypes.NEUTRAL_SPACEPLATFORMGEYSER;
        }

        private void SeedBook(ulong unitTag, List<WorkerInstruction> book, int relativeFrame, string label)
        {
            var state = new RuntimeWorkerState { UnitTag = unitTag };
            state.LoadInstructions(Set, book, relativeFrame);
            Settings.RuntimeWorkers[unitTag] = state;
            Console.WriteLine($"[BLACKROCK-SW-TEAL] book {label}: worker={unitTag} rows={book.Count}");
            for (var i = 0; i < book.Count; i++)
            {
                var r = book[i];
                Console.WriteLine($"[BLACKROCK-SW-TEAL] row {label} [{i}] cmd={r.Command} rf={r.RelativeFrame} tgt={r.TargetId} pt={r.Point} lx={r.LiteralX} ly={r.LiteralY} tol={r.PositionTolerance} nc={r.NoCondition} q={r.Queue} reqFrame={r.RequireFrame} reqCargo={r.RequireCargo}");
            }
        }

        // Same contract as the flip68 builder: point the worker's target list at
        // exactly the minerals its book references, so Harvest-point resolution
        // always finds the row's TargetId.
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

        // Distance-triggered return-cargo row (owner spec 2026-12-01 13:02
        // "determined by distance and not by exact frame"): Point=Return
        // resolves the mineral's dat ReturnPoint; PositionTolerance=D makes
        // the executor's position gate fire the row the frame the worker
        // comes within D of the point. No frame, no condition gates.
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

        // Distance-triggered return-cargo row gated on a LITERAL point (owner
        // spec 2026-12-01 18:49 pool run: the return fires "the frame that it
        // is next to the Hatchery" on the POOL side, not at the mineral's dat
        // ReturnPoint): the literal wins gate resolution (executor law), and
        // the Return action still targets the resolved townhall.
        private static WorkerInstruction DistanceReturnRowAt(ulong mineralTag, float gateX, float gateY, double dist)
        {
            var row = DistanceReturnRow(mineralTag, dist);
            row.LiteralX = gateX;
            row.LiteralY = gateY;
            return row;
        }

        // Distance-gated SMART gather (owner law 2026-12-01 14:23 "every
        // leg that has a move by the worker must be a move that defeats
        // deceleration"): the literal gate point wins point resolution
        // (executor law: literal beats enum), so the position gate fires
        // the row the frame the worker comes within tol of the gate —
        // mid-flight on a through-move — and the SMART (Queue=false)
        // interrupts before any deceleration. The engine then takes one
        // continuous decel into the mining spot.
        private static WorkerInstruction DistanceGatherRow(ulong mineralTag, float gateX, float gateY, double tol)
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

        // Harvest-frame gated Wait (mirrors MagannathaSeFlip68Build
        // .HarvestFramesWait): passes once the TargetId mineral's ACTIVE
        // harvester has accumulated `frames` harvest frames
        // (HarvestFrameTracker.DefaultCycleFrames = 46 = the flip, so 43 =
        // flip-3 — owner spec 2026-12-01 13:48 "When 43 Harvest frames have
        // happened we queue ... to face").
        private static WorkerInstruction HarvestFramesWaitRow(ulong mineralTag, int frames)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                TargetId = mineralTag,
                RequireHarvestFrames = frames,
            };
        }

        // Face-move target: `dist` units from the origin (the mineral's dat
        // HarvestPoint at the flip, its dat ReturnPoint at the hatchery) in
        // the face direction (0 = east, 180 = west). The queued MOVE turns
        // the worker toward the point before the next leg's move takes over.
        private static (float, float) FacePoint(Vector2Dto origin, int deg, double dist)
        {
            var theta = deg * Math.PI / 180.0;
            return ((float)(origin.X + dist * Math.Cos(theta)), (float)(origin.Y + dist * Math.Sin(theta)));
        }

        // Return-cargo row (mirrors MagannathaSeFlip68Build.ReturnRow): the
        // executor turns it into a return-cargo action on the resolved
        // townhall. Queue=false — it must interrupt the flip Move before
        // deceleration, not wait for it.
        private static WorkerInstruction ReturnRow(ulong mineralTag, int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Return,
                Point = WorkerInstructionPoint.None,
                TargetId = mineralTag,
                RelativeFrame = relativeFrame,
                NoCondition = true,
                Queue = false,
            };
        }

        // Unconditional loop-back jump (owner report 2026-12-01 15:00, loop
        // mode): the executor treats a Jump row with RelativeFrame<0 and
        // TargetAbilityId<0 as unconditional — it fires the frame the book
        // walk reaches it, resets CurInstrIdx to the target, and starts the
        // steady cycle over so every flip gets the flip move.
        private static WorkerInstruction JumpRow(int targetIndex)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Jump,
                JumpToInstructionIndex = targetIndex,
            };
        }

        // The 12-type mineral classification, mirrored from the mining
        // manager's telemetry dump and SecondaryMapData (both private —
        // this build is self-contained). The far-walk tag lookup needs it:
        // far minerals carry NO HasMineralContents flag in the raw
        // observation (measured: brs_13morph_farwalk1 pended forever on
        // "liveTag=missing" while the unit sat at (85.0,124.5) in every
        // TELEMETRY76 dump).
        private static bool IsMineralFieldType(uint unitType)
        {
            return unitType == (uint)UnitTypes.NEUTRAL_MINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_MINERALFIELD750
                || unitType == (uint)UnitTypes.NEUTRAL_RICHMINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_RICHMINERALFIELD750
                || unitType == (uint)UnitTypes.NEUTRAL_PURIFIERMINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_PURIFIERMINERALFIELD750
                || unitType == (uint)UnitTypes.NEUTRAL_PURIFIERRICHMINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_PURIFIERRICHMINERALFIELD750
                || unitType == (uint)UnitTypes.NEUTRAL_LABMINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_LABMINERALFIELD750
                || unitType == (uint)UnitTypes.NEUTRAL_BATTLESTATIONMINERALFIELD
                || unitType == (uint)UnitTypes.NEUTRAL_BATTLESTATIONMINERALFIELD750;
        }

        private static WorkerInstruction GatherRow(ulong mineralTag, int relativeFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Gather,
                Point = WorkerInstructionPoint.Harvest,
                TargetId = mineralTag,
                RelativeFrame = relativeFrame,
                // NoCondition: this is a mineral WALK — it must fire on its
                // frame regardless of the gather-send gate (a condition-gated
                // gather onto a mineral never fires as a walk).
                NoCondition = true,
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

        // Absolute frame floor (owner spec 2026-10-22 jitRMFineTune mechanism):
        // the book holds on this Wait until the game reaches the frame, then
        // the terminal attack row fires.
        private static WorkerInstruction FrameWait(int requireFrame)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Wait,
                RequireFrame = requireFrame,
            };
        }

        private static WorkerInstruction AttackRow(ulong hatcheryTag)
        {
            return new WorkerInstruction
            {
                InstructionSet = Set,
                Command = WorkerInstructionCommand.Attack,
                TargetId = hatcheryTag,
                // NoCondition: the terminal suicide row must execute the frame
                // the book walk reaches it — it has no frame/ability/position
                // signature of its own (run 20261116203903 lesson: without this
                // flag it holds at the pass gate forever and no attack fires).
                NoCondition = true,
            };
        }
    }
}
