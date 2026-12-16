using System;
using System.Collections.Generic;

namespace BabySharkBot.Setup
{
    // Centralized settings for BabyShark library (shared by BaseManager, WorkerLabelService, etc.)
    public static class Settings
    {
        public static bool EnableTraining = false;
        public static bool EnableRLInference = false;
        public static bool EnableImitationRecording = false;
        public static string RLModelPath = "RLIntegration/model.pt";
        public static string RLMetadataPath = "RLIntegration/model.metadata.json";
        public static string RLTrainingDataPath = "RLIntegration/data";
        public static string MiningCycleRecordPath = "RLIntegration/data/mining_cycles.jsonl";
        public static string MiningCycleScorePath = "RLIntegration/data/mining_cycle_scores.jsonl";

        // Speed/mining/data schema version (semantic string). Update when heavy-generation or JSON schema changes.
        // 0.11: hatchery footprint radius corrected from 5.5 to 2.75 in stored return points; legacy
        // MainMineralJitCargoPoints / ExpansionMineralJitCargoPoints generation removed.
        // 0.12: measured-SM override now also sets HarvestPoint = measured stand (the 1.0u-circle HP
        // sat inside the footprint collision margin on E/W faces and broke Y1's approach on cache regen).
        // 0.13: HP = ray-to-stand-rectangle intersection (1.375 x 0.875) toward the townhall;
        // HP=SMH cost T1 a frame on the bump approach (0.12 runs: T1 f23/f68/f99 vs tuned f22/f67/f97).
        // 0.14: SB's SMH defaults to the SMR-facing left-point corner (owner directive 2026-11-06
        // "Fix S2"; measured strict win: S2 pickup f69->f65, SB pair 6th pickup by f338).
        // 0.15: jit pair-table return points anchor on the SMH stand instead of the mineral
        // center for the fixed-SMH minerals (owner spec 2026-11-08 11:30: "SMR points should
        // have been calculated off the SMH not the mineral point"; TA/SA keep the mineral
        // point). Bumped so the cached pair rows regenerate with the new anchors.
            public const string SpeedMiningVersion = "0.15";
            // Cache key that also distinguishes flag-dependent generated
            // content: --smhcorner changes the stored SmHarvestPoints, so it
            // gets its own cache file instead of contaminating the baseline.
            public static string SpeedMiningCacheVersion => SmhCornerStand ? SpeedMiningVersion + "-smhcornerW" : SpeedMiningVersion;

            // Debug mode: enables console logging and debug prints. Can be true even in Release builds if needed.
            public static bool DebugMode = true;
            public static bool DebugPrintEveryFrame = true;

            /// <summary>
            /// Flag set by MapDataManager when map data has been loaded (or failed to load) from disk.
            /// Initially false; set to true/false by background thread before game loop starts.
            /// </summary>
            public static bool MapDataLoaded = false;

        /// <summary>
        /// Flag set when the map-data serialization/deserialization thread has completed.
        /// </summary>
        public static bool SerializeDataLoaded = false;

        /// <summary>
        /// Latched immediately before GameConnection startup to identify whether the cached
        /// BaseDtos data had completed successfully before the game connection opened.
        /// </summary>
        public static bool BaseDtosLoadedBeforeGameConnection = false;

        /// <summary>
        /// Flag set once the current spawn location has been processed for the current map.
        /// </summary>
        public static bool SpawnDataLoaded = false;
        public static Dictionary<int, Vector2Dto> CurrentW4PositionsByStart = new Dictionary<int, Vector2Dto>();
        public static int CurrentSpawnIndex = -1;
        public static int WorkerCount = 12; // Default to 12, updated during initialization
        public static string CurrentMapName = string.Empty;
        public static bool IsMagannathaMap => CurrentMapName.Contains("Magannatha", StringComparison.OrdinalIgnoreCase);
        public static bool IsMagannatha12WorkerOverride => IsMagannathaMap;
        // Experiment 2 ("5 by 5 starting teams"): two 6-worker teams (T1-T5 + S2, Y1-Y5 + B2)
        // mining 3 minerals in perpetual rotation on Magannatha. Takes precedence over the
        // experiment-1 (IsMagannatha12WorkerOverride) branches whenever it is active.
        public static bool IsMagannatha5x5Rotation = true;
        public static Vector2Dto CurrentSpawnLocation = new Vector2Dto();
        public static Vector2Dto CurrentSpawnCOM = new Vector2Dto();
        public static bool CurrentBaseHasBeenPlayed = false;
        public static bool CurrentBaseHasBeenPlayed8 = false;
        public static bool CurrentBaseHasBeenPlayed12 = false;

        // Current-frame unit availability populated by ObservationManager before other managers run.
        public static List<ulong> AvailableLarva { get; } = new List<ulong>();
        public static List<ulong> AvailableWorker { get; } = new List<ulong>();
        public static List<ulong> AvailableOverLord { get; } = new List<ulong>();
        public static List<ulong> AvailableQueen { get; } = new List<ulong>();

        public static bool ccaMining = false;
        public static bool SimulatedStartActive = false;
        public static Dictionary<ulong, RuntimeWorkerState> RuntimeWorkers { get; } = new Dictionary<ulong, RuntimeWorkerState>();
        public static Dictionary<string, List<WorkerInstruction>> RuntimeInstructionSets { get; } = new Dictionary<string, List<WorkerInstruction>>(StringComparer.OrdinalIgnoreCase);

        public static void ResetRuntimeWorkers()
        {
            RuntimeWorkers.Clear();
            RuntimeInstructionSets.Clear();
        }
        public static bool BuildOwnsWorkerCommands = false;
        // 2026-11-16 (owner 19:06): "Magannatha SE flip68" build mode. The build
        // class seeds every worker's instruction book itself; the mining manager
        // ONLY runs the book executor (all PatternJIT side-drivers and the old
        // EarlySuicide harness are gated off). The book encodes the full flip68
        // choreography including the suicide attack as plain rows.
        public static bool Flip68BuildMode = false;
        // --flip68nw (owner spec 2026-11-18 09:45): NW-spawn copy of the flip68 build.
        public static bool Flip68NwBuildMode = false;
        // --patterna / --patternanw (owner spec 2026-11-19 04:27): Pattern A
        // copies of the flip68 book (return-cargo move-thru cycle; 2 book
        // workers per A mineral, 1 per B). NW variant implies the SE flag is
        // false and selects the NW subclass.
        public static bool PatternABuildMode = false;
        public static bool PatternANwBuildMode = false;
        // --patternaburst (owner spec 2026-11-23 06:55): Pattern A base with
        // the post-f110 role-3 burst swap — 1-T3/4-S3/11-B3 swap to their
        // team's B mineral after the first cargo return (press + kick),
        // 12-Y3 builds the spawning pool at bank 200 instead of the suicide,
        // no bank-200 suicide anywhere in the build.
        public static bool PatternABurstBuildMode = false;
        // --patternjit / --patternjitnw (owner spec 2026-11-19 04:27): Pattern
        // JIT copies — same return move-thru cycle plus A/B mineral
        // alternation every loop pass.
        public static bool PatternJitBuildMode = false;
        public static bool PatternJitNwBuildMode = false;
        // --patternjitstay (owner spec 2026-11-27 11:08): copy of the f166
        // Pattern JIT champion with every worker staying on its own start
        // mineral — no A/B alternation, no T1 return chain to TB, no first-
        // return bump, no role-3 press/pin; the harvest move-thru (optimum
        // legs) stays. Carries its own mining-test CSV (test number 166).
        public static bool PatternJitStayBuildMode = false;
        // --blackrockswteal (owner spec 2026-11-30, "2027 Season 1 ladder map
        // rotation.MD"): the first Blackrock test — BlackrockSwTealBuild, a
        // self-contained unique build order (W1 mineral-walks BA; W2
        // mineral-walks BB then f6 moves to TA x,y with f15 telemetry; W3
        // presses E1/N1 into the hatchery; W4-W12 park 2u north of W12;
        // everyone suicides our own hatchery at f80 (owner spec
        // 2026-11-30 18:20 — long window for flip learning; was f35, f24).
        // Implies flip68build (book-execution mode).
        public static bool BlackrockSwTealBuildMode = false;
        // --brsopening (owner spec 2026-12-12 02:05/02:19, the SIMPLE BOOK):
        // BlackrockSwTealOpeningBuild — ONE frame-0 command list per build
        // order, no flags. A new test or idea is a NEW build order (a new
        // class), never a new flag on the old one. Implies
        // BlackrockSwTealBuildMode (the manager's book-executor gates, the
        // egg drawing, and the canon role labels all key on it).
        public static bool BlackrockSwTealOpeningMode = false;
        // --brsdrone150 (owner spec 2026-12-12 14:56): a NEW build order,
        // BlackrockSwTealDrone150Build — the T3-pool opening verbatim + a
        // SECOND drone morph at the first frame >= f150 with bank >= 50.
        // Implies BlackrockSwTealOpeningMode.
        public static bool BlackrockSwTealDrone150Mode = false;
        // --brst1pastegg (owner spec 2026-12-12 "F2 thru 6 ... only when T1
        // is past the Egg center with it's center then issue a Move"): a NEW
        // build order, BlackrockSwTealT1PastEggBuild — the champion opening
        // with W3's fixed f3 MOVE replaced by the dynamic past-egg move.
        // Implies BlackrockSwTealOpeningMode.
        public static bool BlackrockSwTealT1PastEggMode = false;
        // --brspooldrone (owner spec 2026-12-12 17:54 "give me a second egg
        // at 50 after the pool starts"): a NEW build order,
        // BlackrockSwTealT1PastEggPoolDroneBuild — the T1PastEgg variant +
        // a second drone morph the first frame the Spawning Pool is
        // observed with bank >= 50. Implies BlackrockSwTealT1PastEggMode.
        public static bool BlackrockSwTealPoolDroneMode = false;
        // --brsopenings3mh (owner specs 2026-12-11 10:23/10:41/11:13/13:02,
        // ported 2026-12-12 21:24 "build it"): a NEW build order,
        // BlackrockSwTealOpeningS3MhBuild — the champion opening + S3 builds
        // the Macro Hatchery once the pool is observed and the bank
        // re-armed to >= 170 (S3's next SA pickup edge takes the MH run
        // book). Implies BlackrockSwTealOpeningMode.
        public static bool BlackrockSwTealOpeningS3MhMode = false;
        // --brsworker1083 (owner spec 2026-12-13 16:28 "around frame 1083 at
        // 50 bank add a worker, morph a new egg"): a NEW build order,
        // BlackrockSwTealOpeningS3MhWorker1083Build — the S3 MH build
        // verbatim + one more drone morph at the first frame >= f1083 with
        // bank >= 50. Implies BlackrockSwTealOpeningS3MhMode.
        public static bool BlackrockSwTealOpeningS3MhWorker1083Mode = false;
        // --brsopenings3mhsteady (owner law 2026-12-13 18:01 "Once the
        // Hatchery Starts the book end"): a NEW build order,
        // BlackrockSwTealOpeningS3MhSteadyBuild — the Worker1083 build
        // verbatim + the frame the Macro Hatchery is observed morphing,
        // every remaining worker's opening book is replaced by its
        // steady-state speed-mining book (never-default at the book end).
        // Implies BlackrockSwTealOpeningS3MhWorker1083Mode.
        public static bool BlackrockSwTealOpeningS3MhSteadyMode = false;
        // --brsopenings3mhsteadyovl (owner spec 2026-12-15 16:38 "at 100
        // bank, around f1286 morph an overlord"): a NEW build order,
        // BlackrockSwTealOpeningS3MhSteadyOvlBuild — the S3MhSteady build
        // verbatim + one overlord morph (TRAIN_OVERLORD at the first frame
        // >= f1286 with bank >= 100 and a live larva, one-shot, the (a5)
        // f1083 worker-morph gate shape). Implies
        // BlackrockSwTealOpeningS3MhSteadyMode.
        public static bool BlackrockSwTealOpeningS3MhSteadyOvlMode = false;
        // --brswalk=XX (owner spec 2026-11-30 15:33): sweep Blackrock SW
        // T1's (W2's) opening mineral-walk target — SA/SB/BB/BA/YB/YA —
        // against T2 hugging the hatchery at 2u east of H1. Default BB.
        public static string BlackrockSwTealWalkMineral = "BB";
        // --brsmove=N (owner spec 2026-11-30 15:56): sweep the frame T1 (W2)
        // breaks off its mineral walk to MOVE to TA x,y — the frame sweep
        // hunts the full 0.176u burst kick off T2's static hatchery hug.
        // Default 6 (original spec frame).
        public static int BlackrockSwTealT1TaMoveFrame = 6;
        // --brst2=N (owner spec 2026-11-30 15:56; seat corrected 18:58 —
        // the corridor worker is T2 = W1): T2 (W1) stacks on the T3 hug
        // point from f0, then at this frame MOVEs to the TB-SA midpoint
        // (15,10) — a corridor that misses TA and bursts off T3. Default 11
        // (middle of the spec'd 10/11/12 sweep).
        public static int BlackrockSwTealT2MoveFrame = 11;
        // --brst2t=T (owner spec 2026-11-30 19:21): slides T2's corridor
        // target from the TB-SA midpoint (T=0) toward TA's center (T=1),
        // probing how close to the mineral/hatchery center line the
        // corridor can pass and still clear TA. Default 0 (midpoint).
        public static double BlackrockSwTealT2CorridorT = 0.0;
        // --brstbstand=R (owner spec 2026-11-30 19:46 "How close, How far
        // away"): TB harvest stand radius for W1's f34 stand row, replacing
        // the fixed 0.75u rim contact. Default 0.75 (measured rim radius).
        public static double BlackrockSwTealTbStandRadius = 0.75;
        // --brstbang=DEG (owner spec 19:46 "where it wants to Harvest"):
        // rotates the TB stand point around TB's center off the TB->hatchery
        // line (same rotation convention as --brsaim). Default 0 = on line.
        public static int BlackrockSwTealTbStandDeg = 0;
        // --brstbsmart=N (owner spec 19:46 "Smart Frame activation"): W1
        // issues a SMART gather on TB at frame N. When set, the f46 MOVE
        // return row is replaced (the natural cargo return is the thing
        // being learned) and W1's suicide hold extends to f160. Default -1
        // (off — flip legs unchanged).
        public static int BlackrockSwTealTbSmartFrame = -1;
        // --brstbsmart2=N (owner report 2026-12-01 08:11 "T2 collects
        // once"): re-issue SMART gather TB at frame N — the engine auto-loop
        // stalls cycle 2 parked short of the rim. Default -1 (off).
        public static int BlackrockSwTealTbSmart2Frame = -1;
        // --brstasmart=N / --brstasmart2=N (owner report 2026-12-01 08:11
        // "T1 never harvests"): W2 SMART gather on TA at frame N, replacing
        // the TA flip legs; optional cycle-2 re-issue. Default -1 (off).
        public static int BlackrockSwTealTaSmartFrame = -1;
        public static int BlackrockSwTealTaSmart2Frame = -1;
        // --brstasmartflip=N (owner spec 2026-12-01 12:45 "T1 Flips on
        // frame 67 and is not being given a Move command"): in TA
        // speed-mining mode, MOVE to the 0.528-inside-hatchery return
        // point at frame N (the measured flip). Default -1 (off).
        public static int BlackrockSwTealTaSmartFlipFrame = -1;
        // --brstasmartreturn=N: return-cargo row after the flip Move
        // ("smart return before deceleration"). Bounded below by the flip
        // Move's arrival (~f97 from f67) per the executor skip law.
        // Default -1 (off).
        public static int BlackrockSwTealTaSmartReturnFrame = -1;
        // --brsretdist=D (owner spec 2026-12-01 13:02 "determined by
        // distance and not by exact frame"): distance-triggered smart
        // return for both T1 (TA) and T2 (TB) — the Return row fires the
        // frame the worker comes within D of the resolved return point.
        // Default -1 (off — frame-based rows apply).
        public static double BlackrockSwTealReturnDist = -1.0;
        // --brstbsmartflip=N (owner spec 13:02 "T2 needs to be given a move
        // command to return cargo"): T2's flip MOVE to the TB return point
        // at frame N in speed-mining mode. Default -1 (off).
        public static int BlackrockSwTealTbSmartFlipFrame = -1;
        // --brstbchain (owner spec 2026-12-01 13:02 "they need their move
        // through back to the minerals"): after the distance Return, queue
        // a move-thru leg back to TB + a queued gather behind the
        // return-cargo order. Depth of the move-thru aim from TB center:
        public static bool BlackrockSwTealTbChain = false;
        public static double BlackrockSwTealTbThruChainDepth = 0.6;
        // --brstachain (owner spec 2026-12-01 13:24 "now we work on the
        // gather leg ... a move thru to the mineral and a Smart Harvest"):
        // the same queued move-thru + re-gather chain as TB, for T1's TA.
        // The chain point rides the TA thru angle (BlackrockSwTealTaThruDeg,
        // default -30 — the on-line aim wedges in the measured -20..+10
        // dead band). Depth of the move-thru aim from TA center — default
        // 0.75 = rim depth, the sweep champion (0.222 wedges INTO the
        // footprint, +57f; 0.45/0.6 cost +3f; 0.75 hits auto parity).
        // NOTE the asymmetry: TB's on-line chain must stay at 0.6 — at rim
        // depth 0.75 the MOVE target sits inside TB's collision boundary
        // and never completes (+23f stall before the gather times in).
        public static bool BlackrockSwTealTaChain = false;
        public static double BlackrockSwTealTaThruChainDepth = 0.75;
        // --brstbface=DEG / --brstaface=DEG (owner spec 2026-12-01 13:48):
        // queued facing commands around the flip and the cargo return.
        // At --brsfacehf=N harvest frames (default 43 = flip-3 of the 46f
        // cycle) a Wait row passes and QUEUES a face move behind the
        // gather, then the flip move QUEUED behind the face (no frame
        // gate — supersedes --brstasmartflip/--brstbsmartflip timing);
        // and behind the Smart Return a queued face + the chain move-thru.
        // DEG: 0 = east, 180 = west (owner: TB miner faces East, TA miner
        // faces West). -1 = off. Face target = the mineral's dat
        // HarvestPoint (flip side) / ReturnPoint (hatchery side) offset by
        // --brsfacedist=U (default 0.5) in the face direction.
        public static int BlackrockSwTealTbFaceDeg = -1;
        public static int BlackrockSwTealTaFaceDeg = -1;
        public static int BlackrockSwTealFaceHarvestFrames = 43;
        // Face target distance (owner spec 13:48 probe). MUST be >= ~1.0:
        // at 0.5u the target sits inside the mineral's stand circle and the
        // straight path brushes the rim — T2's east face ground on TB for
        // 211 frames (brs_face1.log). 1.0u puts the target outside the rim.
        public static double BlackrockSwTealFaceDist = 1.0;
        // --brsnodecel (owner law 2026-12-01 14:23): "every leg that has a
        // move by the worker must be a move that defeats deceleration" —
        // the corridor move and both chain move-thrus keep their proven
        // targets but NEVER arrive: each following gather is distance-gated
        // on the MINERAL CENTER at D = the leg's natural gate distance
        // (corridor-point distance / chain depth) + --brsgatetol margin, so
        // the SMART interrupts mid-flight and the engine takes one
        // continuous decel into the mining spot. (First attempt aimed the
        // moves THROUGH the points — the through-line missed the gate
        // point by 1.4u and the leg collapsed into self-heals; center-
        // gated circles fire on ANY approach line. brs_nodecel1.log.)
        public static bool BlackrockSwTealNoDecel = false;
        public static double BlackrockSwTealGatherGateTol = 0.4;
        // --brst1walkgate=U (owner spec 2026-12-07 16:37 "T1 needs to mineral
        // Walk thru T3 to avoid collision"): T1's LOOP gather distance-gate
        // tolerance REPLACEMENT — the SMART then fires while T1 is still U
        // past the chain depth out, so T1 is an 1183 mineral-WALKER
        // (collision-free, HUG LAW) through T3's solid pin body instead of
        // grinding into it on the solid queued chain move. Needed because the
        // pin body (TA + 0.35u on the hatchery ray, radius 0.375) overlaps
        // T1's -30deg chain line (0.375u lateral) for ~0.1-1.4u from TA
        // center, and the default gate (chainDepth 0.75 + 0.4 = 1.15) starts
        // the walk INSIDE that contact zone. 1.05 -> gate 1.8, clearing it.
        // Only meaningful when TA is FREE (T3 pinning) — while T3 mines, the
        // partner-hf43 trigger holds the gather as today. Default -1 = use
        // BlackrockSwTealGatherGateTol (unchanged behavior).
        public static double BlackrockSwTealT1WalkGate = -1.0;
        // --brsloop (owner report 2026-12-01 15:00 "T1 has flip and is not
        // being given a move command, T2 flips a few frames later and also
        // is not being given a move command" — the one-shot book is
        // consumed after cycle 1, so cycles 2+ run on the engine's
        // auto-loop): the miners' steady cycle becomes a Jump loop —
        // hf43 Wait -> flip move QUEUED behind the gather -> distance
        // Return -> queued move-thru -> center-gated gather -> jump back.
        // Every flip gets the move command and no loop row carries an
        // absolute frame. The miners take no suicide rows (their book
        // never ends); W3 + the park squad still attack at the suicide
        // frame and end the game.
        public static bool BlackrockSwTealLoop = false;
        // --brst2rotate (owner spec 2026-12-07 20:17/20:28): around f195 one
        // worker per team rotates in one mineral toward the center — T2 TB->SA,
        // S3 SA->SB, B1 BA->BB, Y2 YB->BA (TB/YB go dark; two workers per
        // mineral). T2's TB loop unrolls to exactly two cycles: the ~f195
        // deposit falls through into the SA tail instead of chaining back
        // to TB — queued park move (decel-defeating, owner law 2026-12-01
        // 14:23) -> release-gated wait (the engine's free-OR-hf>=32 anti-wander
        // gate, owner 2026-12-02 11:26) -> SMART slide-in at S1's flip -> SA
        // partner loop (brsloop champion shape). Requires --brsloop; the
        // egg-burst branches are not part of the rotation path (rolled back
        // 2026-12-06). Default off = byte-identical TB loop.
        public static bool BlackrockSwTealT2Rotate = false;
        // --brsrotate (owner spec 2026-12-07 20:17/20:28, "please complete"
        // 22:02): the labeltest seat's three rotation tails completing the
        // ~f195 shift — S3 SA->SB, B1 BA->BB, Y2 YB->BA (T2's TB->SA rides
        // --brst2rotate). Same shape as T2's tail: booked anchor cycle(s) on
        // the current mineral, then a queued park move -> release-gated wait
        // (free OR hf>=32, owner 2026-12-02 11:26) -> SMART -> champion
        // partner loop on the new mineral. Default off = the labeltest books
        // end exactly where they ended before.
        public static bool BlackrockSwTealRotate = false;
        // --brst3 (owner spec 2026-12-01 16:58 "Bring in T3"): T3 keeps the
        // f0 hatchery hug (both bursts ride it), moves onto TA at f17
        // ("f17 it can be moved without effecting either Burst"), PARKS on
        // the rim with the grind move — no gather order, because an 1183
        // waiter standing >~15 frames gets re-pathed to a random mineral —
        // waits for just before T1's flip (hf43), mineral-walks in, then
        // runs T1's steady loop on TA. Requires T1's loop legs (t1Loop).
        public static bool BlackrockSwTealT3 = false;
        // --brst3move=N: T3's move-onto-TA frame in partner mode. Default
        // 17 (owner spec 16:58: "f17 it can be moved without effecting
        // either Burst" — T1 burst f7, T2 corridor f15).
        public static int BlackrockSwTealT3MoveFrame = 17;
        // --brst3walk (owner spec 2026-12-03 15:52 "Have T3 Mineral Walk to
        // TA then Test F1 to 6 Move to TA Move thru"): the pool340 W3
        // book's f0 hatchery hug becomes a f0 MINERAL WALK to TA
        // (harvest-state, transparent — the hug's MOVE burst T3 off the
        // morphing larva and broke the Teal bump), and the move-THRU onto
        // TA rides --brst3move (swept f1-f6).
        public static bool BlackrockSwTealT3Walk = false;
        // --brspool (owner spec 2026-12-01 18:49): Spawning Pool telemetry
        // exercise — T1 peels off at its cycle-2 flip (carrying cargo) and
        // runs a burst move-thru past the hatchery, a distance Smart Return
        // the frame it is next to the hatchery (east-side deposit, no
        // decel), then a move-thru 0.528 past the pool point with a final
        // snap move to the pool one frame before arrival ("the shortest leg
        // to the Spawning pool"). T3 HUGS TA parked (collisionable — owner
        // 19:01: "T3 can not be mineral Walking on frame 172, it needs to
        // Hug the mineral for T1 to Burst off"), releases on T1's flip
        // (free-only gate), re-gathers after the burst body clears, and
        // takes TA over permanently on T1's loop legs. Telemetry only — no
        // BUILD_SPAWNINGPOOL row. Requires flip + TA smart + distance
        // return + TA chain legs.
        public static bool BlackrockSwTealPool = false;
        // --brspoolclear=U: burst-target clearance — the flip move aims this
        // many units past the hatchery box EXIT point on the hatchery->pool
        // line ("close to the Hatchery but not close enough to cause
        // dragging around the Hatchery, and not so far that the return
        // causes move redirection"). Default 1.0.
        public static double BlackrockSwTealPoolClear = 1.0;
        // --brspoolretd=D: the pool-run Smart Return fires when the worker
        // comes within 2.75+D of the hatchery CENTER — the deposit circle —
        // so the deposit lands "the very next frame" (owner spec 2026-12-02
        // 02:47). Default 0.25 (gate at 3.0 from center, ~1.4f before the
        // dock at cruise).
        public static double BlackrockSwTealPoolReturnDist = 0.25;
        // --brst3gatherdelay=N: frames after T1's flip releases the pin gate
        // before T3's SMART gather fires — the burst body must clear the
        // mineral first. Default 13.
        public static int BlackrockSwTealT3GatherDelay = 13;
        // --brspool3 (owner spec 2026-12-02 04:36: "lets test mining another
        // set with T3 as the Pool Builder. T1 will pin and burst so the pair
        // collects one more time and we get the next available Pool
        // timing"): the --brspool pool run with the roles swapped — T3
        // mines its second set on the TA->G burst line (the swing chain),
        // bursts off T1's orange-point pin at its cycle-2 flip, and runs
        // the pool leg; T1 collects its second set on the loop champion
        // legs, pins at the orange point, then solo-loops TA. Shares the
        // --brspool geometry and the deposit-circle return.
        public static bool BlackrockSwTealPoolT3 = false;
        // --brst3pooldelay=N: T3's cycle-2 swing chain fires this many
        // frames after its cycle-1 distance return fires, so T3's cycle-2
        // flip lands AFTER T1's pin parks (T1 deposits its second set
        // ~26-30f before the pin walk completes). Default 40.
        public static int BlackrockSwTealPoolT3ChainDelay = 40;
        // --brspool340 (owner spec 2026-12-02 10:57 "And also a Pool 340
        // With one more set for the next pool setting"): the pool ladder's
        // next rung after Pool 292 — T1 builds at its THIRD flip (two
        // loop-champion cycles, then the swing chain puts set 3 on the
        // burst line, then the pool8 pool legs). T3 mines two sets
        // (partnered legs), then at its set-2 flip walks the pin WITH
        // CARGO (a deposit-first pin walk lands ~25f after T1's third
        // manifest — the pin must be parked before it), holds until T1's
        // set-3 hf43, banks the cargo after the kick window, and
        // solo-loops TA. The pair banks 5 sets (T1x3 + T3x2) — one more
        // than Pool 292's 4.
        public static bool BlackrockSwTealPool340 = false;
        // --brspool340pinret=N: frames after T1's set-3 hf43 (the pin
        // release) before T3's return-cargo fires. hf43->flip ~9f and the
        // kick lands ~flip+8-9, so 25 ~= kick+7 — the pin body must not go
        // harvest-state (1184) before the kick (the brs_pool9 law).
        // Default 25.
        public static int BlackrockSwTealPool340PinReturnDelay = 25;
        // --brspool388 (owner spec 2026-12-08 07:19 "Change the Pool Builder
        // to T3 and miner one more Mineral"): the ladder rung after 340 with
        // the builder swapped — T3 mines THREE sets (set 1 + set 2 champion
        // legs, set 3 swing on the TA->G burst line) and runs the pool at
        // its THIRD flip; T1 mines its sets 2-3 on champion legs, deposits
        // set 3, and walks the EMPTY pin (owner canon 2026-12-07 19:08) to
        // the orange point for T3's set-3 burst. The pair banks 6 sets
        // (T3x3 + T1x3) vs 340's 5 — the pair collects one more time.
        public static bool BlackrockSwTealPool388 = false;
        // --brspool388holdfloor=N: frame floor BEFORE the T1 pin's hf43 hold
        // — the pinner (T1) leads the builder (T3) by ~50f, so a raw hf43
        // wait reads T3's set-2 count (and T1's own count) long before T3's
        // set-3 exists; the floor blocks every earlier pass (measured
        // brs_pool388: passes at f225/f280, target f308). Default 300.
        public static int BlackrockSwTealPool388HoldFloor = 300;
        // --brspool388pingather=N: frames after the hold passes before T1's
        // pounce re-gather fires — must land at kick+10 (the burst body has
        // cleared; a harvest-state pin is transparent). Measured brs_pool388:
        // hold f308, kick ~f358, so 60 ~= kick+10 (the 340 rung's +28 fits
        // ITS 9f hf43->flip gap; T3's set-3 gap measured 42f). Default 60.
        public static int BlackrockSwTealPool388PinGatherDelay = 60;
        // --brspool388pindepth=X (measured 2026-12-08, brs_pool388d): the T1
        // pin move's stand depth from TA center along the TA->pool burst
        // line, in game units. Default 0.35 = the orange point poolO
        // (interior grind target — the move early-completes ~0.42u short at
        // TA's rim, T1 parks f335, 15 frames AFTER T3's f320 flip, and the
        // kick only grazes: departure leg 0.175 vs 0.138 u/f, pool arrival
        // f384 vs f390). 0.792 = the reachable rim-stand depth: the move
        // completes without the blocked-cell decel, T1 parks ~f315 BEFORE
        // the flip, contact at 0.15u on the line.
        public static float BlackrockSwTealPool388PinDepth = 0.35f;
        // --brspool388pinearly (owner spec 2026-12-08 19:01 "test the best
        // boost to T3": T1 skips its set-3 champion cycle — deposits set 2,
        // then walks the EMPTY pin (canon 2026-12-07 19:08) so the body is
        // parked on the burst line BEFORE T3's set-3 flip instead of ~45f
        // after it (stay12 measured: T1 still carrying at T3's f319 flip,
        // parks ~f365, burst leg runs at plain cruise 0.164-0.175 u/f with
        // nothing to clip). The pin depth sweep rides
        // --brspool388pindepth (0.792 rim-stand parks ~f250; deeper values
        // clear T3's 0.89u mining spot by 0.75u+).
        public static bool BlackrockSwTealPool388PinEarly = false;
        // --brspool388t1build (owner spec 2026-12-09 10:42 "Let T1 and T3
        // mine one more time and let the other be the builder"): the stay
        // builder SWAP — T3 no longer peels at its flip 3; the TA pair
        // mines one more set each, T1 runs the pool8 pool legs at its flip
        // 4 (queued burst on the TA->pool line, deposit-circle return, thru,
        // snap, the bank-200 Wait, the queued build) and T3 takes the
        // champion legs through set 4 then loops TA indefinitely. No pin
        // (T3 is mid-set when T1 departs — nobody parks the burst).
        public static bool BlackrockSwTealPool388T1Build = false;
        // --brspool388t3late (owner spec 2026-12-09 13:10 "lets try that one
        // set later with T3 as the builder"): the flip-3 T3 builder book runs
        // ONE more champion cycle — T3 mines set 4 and builds the pool at its
        // FLIP 4 instead. T1 never walks the empty pin (nobody to burst off
        // it — T3 departs a full set later); T1 loops TA on the champion
        // legs forever. Only meaningful with --brspool388stay (the real
        // build) and pairs with --brs13t4keep for the kept-egg bank curve.
        public static bool BlackrockSwTealPool388T3Late = false;
        // --brsstaydronefirst (owner spec 2026-12-09 13:20 "The first Morph
        // after the pool should be a drone at 50, followed by an Overlord
        // then another drone"): reorders the post-pool ladder. The pool's
        // first morph is a DRONE at bank 50 (in the keep-egg world this
        // replaces the skipped 13-T4 beat — the manual morph is labeled T4
        // and rallied to TB by the existing drone-#2 latch), THEN the
        // overlord at bank 100, THEN desired drones raised to 15 so the
        // build manager morphs one more drone at the next 50. Requires
        // --brs13t4keep (without it the existing bank-50 13-T4 beat already
        // is the drone-first morph).
        public static bool BlackrockSwTealStayDroneFirst = false;
        // --brst4gas (owner spec 2026-12-09 13:49, VS frame ~800): the
        // drone-first drone (morph at the pool's first bank-50, hatch ~f787
        // measured brs_pool388_dronefirst2) is booked the moment it hatches:
        // SMART TB (mine TB once), hf43 hold, one distance-gated cargo return
        // (RequireCargo — the row must survive the wait passing on T2's 43rd
        // harvest frame, not the drone's), then a move to the VB geyser's
        // HarvestPoint and a plain BUILD_EXTRACTOR on the live VB geyser
        // (the executor's VB branch — no B3 trick morph/cancel). Requires
        // --brsstaydronefirst + --brs13t4keep.
        public static bool BlackrockSwTealT4Gas = false;
        // --brsmhprobe (owner spec 2026-12-10 09:33, "The Map Editor has the
        // location of 53.5 X and 49.5 Y ... Put the hatchery there"): the
        // macro-hatchery build row becomes a SITE PROBE — .5-grid cells
        // within 6u of the RAW owner-table point, nearest-first, build order
        // issued at each until the game engages one (drone order becomes
        // 1152 within 12f). The static grid cannot predict game rejection
        // near geysers (measured: (39.5,40.0) passes AreaBuildable +
        // clearance and is still rejected) — the game is the only arbiter.
        public static bool MacroHatcherySiteProbe = false;
        // --brsmh12 (owner spec 2026-12-10 13:07 "Pool13-MH12 ... Lets Change
        // the build so that it builds sooner"): once the pool starts, NO
        // overlord and NO drones (the stay ladder's morph beats are gated
        // off). The two remaining Teal workers on TA (the T1/T2 labeltest
        // role labels) become the macro hatchery builders — "T1 or T2 will do what T3 did to build
        // the Pool except this is a new building": the first one found
        // mining TA once the bank passes --brsmh12bank shoots to the side of
        // the hatchery like the pool builder, returns cargo, and runs the
        // pool-builder legs (burst -> deposit-circle return -> thru 0.528
        // past the site -> last-frame snap) at the macro hatchery site.
        // Requires --brspool388 --brspool388stay --brspool388t3late (T3
        // builds the pool; T1/T2 are the two TA miners after T2's switch).
        public static bool BlackrockSwTealMh12 = false;
        // --brsmh12bank=N (owner spec 13:07 "First try 100 bank a Teal worker
        // shoots to the side of the Hatchery"): the departure gate — the
        // seeding block waits for this bank before overwriting the builder's
        // champion loop with the macro hatchery run. The early/late read at
        // the dock decides one more or one less mining cycle (raise/lower
        // this gate).
        public static int BlackrockSwTealMh12Bank = 100;
        // --brsmh12buildbank=N: the mineral gate at the macro hatchery site
        // before BUILD_HATCHERY fires (default 300, the hatchery cost).
        public static int BlackrockSwTealMh12BuildBank = 300;
        // --brsmh12thrudepth=X (owner spec 2026-12-10 15:15 "the Thru should
        // be 3 times the distance at top speed — 0.528 works at the hatchery
        // because the higher speed is not reached"): the move-thru point's
        // depth past the macro hatchery site on the G->site line, in units.
        // MEASURED (brs_pool13_mh12_thru3x): 1.584 is a REGRESSION — the
        // executor completes a move row only when the worker brakes to a
        // stop WITHIN tolerance of the row's point (there is no "one frame
        // before arrival" advance). At 0.528 the braking envelope (≈1.1u at
        // full cruise) carries the worker to within the thru's tolerance and
        // the snap fires (~5f taper into the site, ~1.5f lost). At 1.584
        // the worker stops 0.7u short of the thru, the row never completes,
        // the snap never fires, and the book stalls at the thru (no build).
        // Default restored to the verified 0.528.
        public static float BlackrockSwTealMh12ThruDepth = 0.528f;
        // --brsmh12past (owner spec 2026-12-10 15:25 "Use the one where it
        // went way past it ... One frame before issue a move to the
        // coordinate, then a build next frame"): the run book TERMINATES at
        // the deep thru (--brsmh12thrudepth, the 3x = 1.584 past-shape) so
        // the builder passes the site at full cruise (measured
        // brs_pool13_mh12_thru3x: 0.176 held straight through the site); a
        // per-frame driver then watches the builder's live position, and the
        // frame it is ONE FRAME OF TRAVEL from the site (dist <= spd) it
        // overwrites the book with MOVE to the site + the bank-gated queued
        // BUILD — the move fires one frame before the pass, the build chains
        // the next frame. Sidesteps the executor's brake-to-stop row
        // completion (the 1.584 stall law) entirely.
        public static bool BlackrockSwTealMh12Past = false;
        // --brsmh12b1 (owner spec 2026-12-11 05:58): the B1 macro-hatchery
        // BUILDER CHAMPION test. Only Teal's TA workers (T1/T2) were ever
        // timed: T2 arrives too early, T1 too late — the ideal builder
        // returns cargo between them. Y3 arrives as early as T2 (not a
        // candidate). The candidates are S3 and B1; B1 is tested first.
        // STEP-BY-STEP BUILDING (owner 2026-12-11 08:51 "do 1, Only 1...
        // let ME step thru it"): the book grows one verified leg at a time.
        // Current legs: (1) B1 latched CARRYING on its BA pickup edge
        // at/after --brsmh12b1from gets a move to 5u north off the
        // hatchery; (2, owner 09:26) build-level Y3 SMARTs on YA at
        // ABSOLUTE f912 + f922 park Y3 as an 1183 waiter; (3, owner 09:35)
        // the SMART return cargo at ABSOLUTE f932 (NoCondition +
        // RequireFrame — frame floor, position gates bypassed, RequireCargo
        // guard), then a move to 3E / 6N of the hatchery on the deposit
        // edge. THE LABEL IS THE SCREEN LABEL: GetTag("B1") = W7 (7-B1) —
        // the labeltest final-label registration and the display map agree
        // (TeamLabelRegistrationHelper, owner 09:05). Requires
        // --brsmh12 --brsmh12past.
        public static bool BlackrockSwTealMh12B1 = false;
        // --brsmh12b1from=N (owner spec: "B1 Flips f900"): the absolute frame
        // floor for the B1 latch. Without it the bank gate alone could latch
        // an earlier BA pickup edge (bank crosses the gate well before f900);
        // the floor guarantees the first carrying edge at/after N is the one
        // caught. The book's frame offsets are the owner's ABSOLUTE frames.
        public static int BlackrockSwTealMh12B1From = 890;
        // --brsmh12b1aimn=X (owner spec 2026-12-11 05:58 "Target 4 or 5U
        // North of the Hatchery for a return line"; 08:28 correction — the
        // point is LITERAL): the aim is hatch+(0,X) — "Move to 5u North off
        // the Hatchery" — wherever B1 actually stands. Sweep 5 vs 4 per the
        // owner's "4 or 5U".
        public static float BlackrockSwTealMh12B1AimNorth = 5f;
        // --brsmh12b1retframe=N (owner spec 2026-12-11 09:35 "f932 return
        // Cargo"): the ABSOLUTE frame the B1 SMART return cargo is issued
        // on (NoCondition row — the frame floor is the only gate, the
        // RequireCargo guard holds it while carrying).
        public static int BlackrockSwTealMh12B1ReturnFrame = 932;
        // --brsmh12b1exite=X / --brsmh12b1exitn=Y (owner spec 2026-12-11
        // 09:35 "then issue a move to 3E 6N of the Hatchery"): the exit
        // aim is hatch+(X,Y), fired on the deposit edge after the f932
        // return.
        public static float BlackrockSwTealMh12B1ExitEast = 3f;
        public static float BlackrockSwTealMh12B1ExitNorth = 6f;
        // --brsmh12b1thrframe=N (owner spec 2026-12-11 09:51 "f955 now
        // move thru the Macro Hatchery"): the ABSOLUTE frame the move-thru
        // past the MH site is issued — site + --brsmh12thrudepth on the
        // exit-aim->site unit line (NoCondition + RequireFrame, same
        // frame-floor construction as the f932 return; NO RequireCargo —
        // the worker is empty after the deposit). The book terminates
        // here; the --brsmh12past phase-B driver snaps MOVE+BUILD one
        // frame before the site pass.
        public static int BlackrockSwTealMh12B1ThruFrame = 955;
        // --brsmh12s3 (owner spec 2026-12-11 10:23 "Roll back that so we
        // can test 8-S3 ... S3 When S3 flips on f900 give it a move to 8
        // East of the Hatchery"): the S3 builder-champion test, the step-1
        // mirror of the rolled-back B1 test. Latch S3 (the SCREEN label
        // 8-S3 = W8 — the labeltest registration and the display map
        // agree) CARRYING on its own-mineral pickup edge at/after
        // --brsmh12s3from; the book is ONE row — the move to
        // hatch+(--brsmh12s3east, default 8) East. With this flag on (and
        // --brsmh12b1 off) B1 and Y3 keep their pre-B1-test labeltest
        // assignments (no latch, no build-level SMARTs). Requires
        // --brsmh12 (the outer bank/pool gate) like the B1 test.
        public static bool BlackrockSwTealMh12S3 = false;
        // --brsmh12s3from=N (owner spec: "S3 flips on f900"): the absolute
        // frame floor for the S3 latch — the first carrying pickup edge
        // at/after N is the one caught.
        public static int BlackrockSwTealMh12S3From = 890;
        // --brsmh12s3east=X / --brsmh12s3north=Y (owner spec 2026-12-11
        // 10:23 "8 East of the Hatchery", 10:41 "Make the move to 1.5u N/
        // 8u E"): the step-1 aim is hatch+(X,Y) — 8 East, 1.5 North.
        public static float BlackrockSwTealMh12S3East = 8f;
        public static float BlackrockSwTealMh12S3North = 1.5f;
        // --brsmh12s3retframe=N (owner spec 2026-12-11 10:41 "return
        // cargo f933"): the ABSOLUTE frame the S3 SMART return cargo is
        // issued on — same NoCondition + RequireFrame construction as
        // the B1 f932 return.
        public static int BlackrockSwTealMh12S3ReturnFrame = 933;
        // --brsmh12s3thrframe=N (owner spec 2026-12-11 11:13/11:19 "get
        // the telemetry from the return and calculate the last leg to the
        // MH ... please put the last leg in the profile"): the ABSOLUTE
        // frame the move-thru past the MH site is issued. Measured on
        // the 11:11 trace: deposit f936 at (17.93,14.06) -> site (32.5,
        // 22.5) is 16.84u = 96f at cruise 0.176 + 18f standstill ramp ->
        // site pass ~f1050 (B1's 1051). The exit aim reuses the step-1
        // 1.5N/8E point — it lies ~on the deposit->site line (slopes
        // 0.579 vs 0.562) — and the thru is site + --brsmh12thrudepth on
        // the exit-aim->site unit line, the established past-driver
        // recipe. The book TERMINATES at the thru; the --brsmh12past
        // phase-B driver snaps MOVE+BUILD one frame before the site pass
        // (the S3 latch sets _stayMh12BuilderTag like the B1 latch).
        public static int BlackrockSwTealMh12S3ThruFrame = 955;
        // --brsmh12pooldrone (owner spec 2026-12-11 13:02 "As soon as the
        // Pool Starts Morph a drone because we have 55 after S3 starts MH
        // so we would have 5 with a drone on the way"; RE-GATED 13:08): the
        // MH12 profile suppresses ALL post-pool morphs (the beats below
        // carry an explicit !Mh12 term), so the bank just sits at 55 after
        // the MH spend. This beat commits 50 to a drone. FIRST GATE was
        // _stayPoolObserved — it BROKE the build (13:06:47 run): the spend
        // dropped bank under the --brsmh12bank (220) seed gate at S3's f893
        // pickup edge, the latch fired ~f1007, and the book's ABSOLUTE
        // f933/f955 floors had already passed (S3 stuck at the aim carrying
        // at f1090, MH never built). NOW gated on _stayMh12Seeded: the
        // champion latch timing is untouched and the drone fires the very
        // next frame (~f894, bank ~270), still ~400 frames before the MH.
        // Champion arithmetic: income f388->f1051 ~355, minus this 50 = 305
        // >= 300 at the build — MH frames unchanged, bank lands at ~5 with
        // the drone on the way.
        public static bool BlackrockSwTealMh12PoolDrone = false;
        // --brsmh12pooldroneearly (owner 2026-12-11 13:29 "put that in a
        // profile" — the rejected 13:08 alternative, stepped for
        // comparison): switches the pool-drone beat's gate BACK to
        // _stayPoolObserved (the drone fires at the first bank>=50 after
        // the pool spend, ~f490) — safe ONLY because the profile ALSO
        // lowers --brsmh12bank to 170: the 50 spend leaves ~220 at S3's
        // f893 SA pickup edge, still clearing the gate (220 >= 170 with
        // margin), so the latch keeps the champion edge and the book's
        // absolute f933/f955 floors stay live. Without the bank-170
        // pairing this gate is the 13:06:47 break (law 23). Same payoff
        // as the seeded gate: bank lands at ~5 with the drone on the way.
        public static bool BlackrockSwTealMh12PoolDroneEarly = false;
        // --brs14t4walkframe=N / --brs14t4movframe=N / --brs14t4smartframe=N
        // (owner spec 2026-12-11 14:06 "First try f788 Mineral Walk to SA
        // then move to TB harvest point f806. Smart on TB f830"; REDIRECTED
        // 16:43 "14-T4 Should replace S3 as the mining pair on SA"): only
        // WalkFrame is read now — the f788 mineral-walk transit into SA.
        // MovFrame/SmartFrame (the retired TB legs) stay wired for
        // reference but the SA pair book (TryBuild14T4Book) does not read
        // them. f788 presumes the early profile (pool388 is
        // frame-triggered: the egg hatches ~f780).
        public static int BlackrockSwTeal14T4WalkFrame = 788;
        public static int BlackrockSwTeal14T4MovFrame = 806;
        public static int BlackrockSwTeal14T4SmartFrame = 830;
        // --brss2ta (owner spec 2026-12-10 17:45 "have S2 replace the worker
        // on Teal ... we want the shortest two legs returning cargo and
        // moving to TA without colliding with other workers. It can avoid
        // collision on the return leg by mineral walking to M42, and avoid
        // collision on the harvest leg by mineral walking to TA. Once the
        // Hatchery starts, add a drone at 50 followed by an Overlord. after
        // the Overlord started we want drones until the pool starts and
        // Zerglings after."): seeded alongside the MH12 builder book — S2's
        // champion SB loop is overwritten with [finish the current SB
        // approach -> hf-wait to its SB flip -> mineral walk to M42 ->
        // east-of-TA-returners release -> deposit from wherever it stands ->
        // queued mineral walk to TA -> the T2-switch TA anchor + champion
        // TA speed-mine loop]. Requires --brsmh12.
        public static bool BlackrockSwTealS2Ta = false;
        // --brssapindepth=X (owner spec 2026-12-09 06:27, the SA-line
        // stand-window sweep): the 8-S3 labeltest pin grind's stand depth
        // from SA center along the SA->hatchery line. Default 0.35 = the
        // orange-point champion (brs_pool8/10 verified). The sweep measures
        // the closest/furthest ON-LINE pin stands and whether the wider SA
        // corridor lets the clip slingshot the departing S1 (the TA corridor
        // test 2026-12-09: every depth blocked, no boost).
        public static float BlackrockSwTealSaPinDepth = 0.35f;
        // --brspool388stay (owner spec 2026-12-08 13:32 "Lets try a T3 Pool
        // without the Rotate to the Inside minerals, the Workers stay on
        // their original minerals, except T2 on the harvest after 200 bank
        // will replace the Pool builder on TA. T2 will do an TB/TA Switch
        // on Pool Started. T3 will build the pool on Arrival. ... Once pool
        // has started and bank reaches 50 create a drone 13-T4, that Drone
        // will work TB. After that drone starts Morphing we want an
        // overlord."): layers on --brspool388: T2's loop tail becomes a
        // bank-200-gated TB/TA switch onto TA (the SA-rotate tail's shape
        // with TA's geometry), T3's book gains a real BuildSpawningPool row
        // after the pool-site snap, and OnFrame morphs the 13-T4 drone
        // (rallied to TB) once the pool is observed + bank >= 50, then an
        // overlord at bank >= 100. Requires running WITHOUT the rotate
        // flags (--brst2rotate/--brsrotate) so every other worker stays on
        // its original mineral.
        public static bool BlackrockSwTealPool388Stay = false;
        // --brs13pool (owner spec 2026-12-02 13:22 "Lets make a copy of this
        // with '13 Pool' We will add W4 and W5 in now"): pulls W4 and W5 out
        // of the suicide squad onto SA as a second mining pair (canon seats
        // corrected same spec: "W4 should be S1 and W5 should be S3"). W4
        // (S1) mines SA FIRST with T1's whole champion book (f0 mineral walk
        // -> f7 move to SA's x,y -> f18 SMART -> the hf43 loop: queued flip
        // move to the 0.528-inside return point -> distance return -> queued
        // -30deg chain move-thru -> gated gather -> Jump). W5 (S3) "will
        // start like W3 and hug the Hatchery" — f0 MOVE STRAIGHT to the
        // hatchery CENTER (owner: "It might be that W5 needs to move
        // straight to the Hatchery to hug it"), then f17 park-grind onto SA
        // ("position on W4", NO gather order — the wander law), waits for a
        // turn (hf43 wait -> gated mineral-walk gather, send-ready at
        // free/hf>=32), then runs W3's partner loop on SA.
        public static bool BlackrockSwTeal13Pool = false;
        // --brsw4walk=XX (owner spec 2026-12-02 13:22: "W4 has the option of
        // mineral walking to BA,YB, or YA for the best angle. My guess is YA
        // will be the best if we can get W5 to Hug the hatchery"): W4's f0
        // mineral-walk target. Default YA.
        public static string BlackrockSwTealW4WalkMineral = "YA";
        // --brsw4farwalk=LABEL (owner spec 2026-12-02 16:01 "Start S1 on a
        // mineral Walk to M42-E12 ... we should be able to grab an ID off
        // that mineral to Mineral Walk S1 for 5 frames then change to a
        // move thru SA on frame 6"): --brs13morph variant only — S1's f0
        // walk target becomes a FAR mineral, resolved by its InitialMapData
        // label (mapData.ExpansionMineralLabels, e.g. M42-E12 = the E12
        // patch at (85.00,124.50)) and then to the LIVE tag from the raw
        // observation by position. Far-mineral tags are per-game ephemeral
        // (measured at (85.0,124.5): 8991801345 in blackrock_seedprobe1 vs
        // 8984920065 in brs_13morph2), so the tag is NEVER hardcoded — the
        // raw observation carries every map mineral from f0 (TELEMETRY76's
        // 124-mineral dumps), just with DisplayType != Visible, which is
        // why InitialMapData's Visible-only discovery never recorded them.
        // 2026-12-02 16:39: "an ID of NE TA which you could also use" —
        // any label resolves the same way. Empty = off (the --brsw4walk
        // main-mineral walk is used).
        public static string BlackrockSwTealW4FarWalkLabel = "";
        // --brsw4samove=N (owner spec 2026-12-02 16:01 "Mineral Walk S1 for
        // 5 frames then change to a move thru SA on frame 6"): the far-walk
        // variant's SA move-thru frame. Kept separate from --brsmove so W2
        // keeps its own swept frame. Default 6.
        public static int BlackrockSwTealW4SaMoveFrame = 6;
        // --brs13t4 (owner spec 2026-12-03 04:53): the 13-T4 variant on top
        // of --brs13morph. The morphed most-west larva is labeled 13-T4.
        // (1) W4 keeps the morph move-thru opener toward SA but its cycle-1
        // flip leg is replaced: hf43 wait -> queued move-THRU onto the egg's
        // position (collision-enabled leg -> the bump off the Morph) ->
        // distance return -> chain -> gated gather -> normal SA loop.
        // (2) W5 takes over the far walk: f0 mineral walk to the
        // --brsw4farwalk mineral (M42-E12), then at --brsw5burst a
        // collision-enabled MOVE to BB back through the egg, then a queued
        // gather on BB. (3) W7: f0 mineral walk to SA (transit only), at
        // --brsw7park a MOVE park on SA's center (no gather — the wander
        // law), then the proven non-morph W5-partner book on SA. (4) When
        // W4 first flips, RALLY_MORPHING_UNIT is issued on the egg with TA
        // as the target so the hatched drone rallies to TA.
        public static bool BlackrockSwTeal13T4 = false;
        // --brst4rallyprobe=TA|SMR (owner spec 2026-12-03 19:42): one-shot
        // rally on the 13-T4 egg right after it is observed — TA = mineral
        // rally, SMR = point rally at TA's SmReturn point. Null = off.
        public static string BlackrockSwTeal13T4RallyProbe = null;
        // --brstbegg=D (owner spec 2026-12-03 20:30: "Mineral walk to SB,BB
        // or BA or a mineral on the other side of the Map to place us on
        // the Morph, Return Cargo, then Mineral walk for 3 frames to TB,
        // then a burst move"): T2's loop return leg becomes a post-deposit
        // queued mineral walk to TB, a distance-gated burst MOVE (gate D)
        // that solidifies the worker ON the 13-T4 egg for the collision
        // kick, and a wide-gated move-thru re-acceleration. -1 = off.
        public static double BlackrockSwTealTbEggBurst = -1.0;
        // --brstbeggwalk=LABEL (owner spec 2026-12-03 20:30: "Mineral Walk to
        // SB,BB or BA or a mineral on the other side of the Map to place us
        // on the Morph"): the post-deposit walk's target mineral — its LINE
        // decides where the walker crosses the egg (from the TB-side
        // deposit: TA's line passes 0.36 from the egg center, TB's 0.45).
        // Null = TB.
        public static string BlackrockSwTealTbEggBurstWalk = null;
        // --brstbeggeast=E (owner spec 2026-12-03 20:30: "We may be able to
        // return East or West of the Morph"): shifts T2's loop flip-move
        // return aim AND the distance-return gate E units east in egg-burst
        // mode, so the deposit lands east of the 13-T4 egg and the
        // post-deposit walk crosses the egg's center. 0 = off.
        public static double BlackrockSwTealTbEggBurstEast = 0.0;
        // --brstbegggate=G (owner spec 2026-12-03 20:30): how far past
        // the 13-T4 egg center toward TB the burst move's GATE point sits.
        // Radial eject pushes AWAY from the egg (c2 telemetry: NW contact
        // flung W, NE contact flung E), so the move must fire only after
        // the transparent walker crosses to the egg's SOUTH half — the
        // south-offset gate circle makes entry-side proximity not count.
        public static double BlackrockSwTealTbEggBurstGate { get; set; }
        // --brstbeggne (owner spec 2026-12-04 02:09 "take a path SW of
        // contact, Mineral Walk NE towards the ramp, return cargo, then
        // Mineral SW to SB or BB, then a move to TB"): NE-walk variant of
        // the egg-burst return. The inbound flip move stays SW of the egg;
        // an egg-gated gather on the far (--brsw4farwalk) mineral makes the
        // cargo-carrying worker TRANSPARENT on the last frames before
        // contact, it glides NE past the egg with no clip, the SMART
        // return fires at NePoint so the deposit lands NE of the egg, and
        // the post-deposit SB/BB walk crosses the egg near dead-center.
        public static bool BlackrockSwTealTbEggBurstNe { get; set; }
        public static double BlackrockSwTealTbEggBurstNeGate { get; set; }
        public static double BlackrockSwTealTbEggBurstNePointX { get; set; }
        public static double BlackrockSwTealTbEggBurstNePointY { get; set; }
        public static double BlackrockSwTealTbEggBurstNePointDist { get; set; }
        // --brs13t4cancel (owner spec 2026-12-03 14:58 "Test a Cancel on
        // the Morph, Killing the central Larva and returning the 50 bank,
        // then Morph a second Drone to see which Larva it selects all on
        // frame 0"): layers on --brs13t4 — the f0 morph is immediately
        // followed the same frame by CANCEL_BUILDINPROGRESS on the egg
        // (the 50-mineral refund is the bank trace) and a second
        // TRAIN_DRONE issued to the HATCHERY so the GAME picks the larva.
        // The surviving egg becomes 13-T4.
        public static bool BlackrockSwTeal13T4Cancel = false;
        // --brs13t4cancelat=N (owner spec 2026-12-04 07:21 "If we Cancel the
        // Egg on frame 4,5, or 6 does the burst remain ... Determine Frame N
        // and Cancel the Egg"): targeted CANCEL_LAST on the observed 13-T4
        // egg N frames after the f0 morph (no remorph — the naked cancel:
        // the bank trace + whether any scheduled burst survives). -1 = off.
        public static int BlackrockSwTeal13T4CancelAt = -1;
        // --brs13t4cycle (same spec: "start a new Morph that selects the
        // East Egg, Cancel that, and Morph the West Egg to Boost"): layered
        // on --brs13t4cancelat — after the frame-N cancel, remorph once the
        // refund lands (the game's pick; measured: the EAST larva,
        // brs_13t4_cancel7), cancel that egg the frame it is observed,
        // remorph again on the second refund (predicted: the WEST larva),
        // and KEEP that egg as the boost — 13-T4 re-records to it.
        public static bool BlackrockSwTeal13T4Cycle = false;
        // --brs13t4keep (owner spec 2026-12-09 10:42 "Keep the egg at f15,
        // or 16 do not cancel"): the f0 morph egg is KEPT — the cancelat
        // firing is suppressed regardless of --brs13t4cancelat, the egg
        // hatches into the 13-T4 drone (~f400, BEFORE the pool), and the
        // stay beats adapt: the post-pool 13-T4 TRAIN_DRONE beat is skipped
        // (the kept egg IS the 13th drone) and the f0 block's W4-flip
        // rally-to-TA is suppressed (the stay block's rally-to-TB governs
        // the kept egg).
        public static bool BlackrockSwTeal13T4Keep = false;
        // --brsrace (owner spec 2026-12-04 07:21 "5-S3 Races T2 by moving
        // East and then Mineral Walking to our outside mineral until it is
        // in boost position for TB, Current T2 starts with a move thru to
        // TB to see who wins the race"): race variant. W2 (T2) drops the BA
        // walk + corridor opener for an f0 move-thru 0.528 inside TB (the
        // distance-gated gather still interrupts mid-flight); W5 (S3) opens
        // with a short MOVE East, mineral-walks the far mineral (transparent
        // speed battery — the walk line passes ~0.15u S of the West egg),
        // and at --brsraceburst fires a collision-enabled MOVE to TB CENTER
        // (solidifies on the West egg — the radial eject is the boost),
        // then a queued gather on TB. Requires --brs13t4 (+far walk).
        public static bool BlackrockSwTealRace = false;
        // --brsracewalk=N: the frame W5's East move hands off to the far
        // mineral walk. Default 2.
        public static int BlackrockSwTealRaceWalkFrame = 2;
        // --brsraceburst=N: the frame W5's burst MOVE to TB fires. The walk
        // reaches the West-egg boost position at f15-16 (measured
        // brs_13t4_cycle1: contact 0.143u at f15, kick f16-17). Default 16.
        public static int BlackrockSwTealRaceBurstFrame = 16;
        // --brss1egg (owner spec 2026-12-04 10:31 "moving S1 slightly closer
        // to SA than the Egg when it gets created should burst it in SA's
        // general direction. I think Giving it a Move thru on SA and A new
        // egg on frame N should work"): S1 (W4) drops the YA-walk champion
        // opener and HOLDS its f0 cell (or --brss1eggp) — already ~0.25u
        // SA-side of the larva that becomes the cycle's West egg (the larva
        // crawls to ~(15.68,13.72) by the N=7 morph; S1's cell (15.5,13.5)
        // sits on the SA side of it). The frame the West egg appears
        // (cancelat N + 4, measured brs_13t4_cycle1) a collision-enabled
        // move-THRU 0.528 inside SA's rim fires — the egg-creation overlap
        // is the burst probe; a mid-flight distance-gated SMART closes on
        // SA. Requires --brs13t4cycle + --brs13t4cancelat=N. Default off.
        public static bool BlackrockSwTealS1Egg = false;
        // --brss1eggp=x,y: S1's hold point while it waits for the egg.
        // Unset (-1) = hold the f0 cell.
        public static float BlackrockSwTealS1EggX = -1f;
        public static float BlackrockSwTealS1EggY = -1f;
        // --brss1egggate=D: the distance gate on S1's mid-flight SMART to
        // SA. Measured brs_s1egg1: the push-exit line grinds SA's NE rim at
        // ~1.16u from center (the 0.528+tol champion gate never fires — S1
        // parked 1.16u off SA with no orders, the wander violation). 1.3
        // fires on first rim contact (~f25, still mid-flight at 0.154).
        public static double BlackrockSwTealS1EggGate = 1.3;
        // --brss3t2 (owner spec 2026-12-04 10:31 "We want to find if 5-S3
        // can be a better T2 champion. After we have Frame N Move it W SW
        // of the Egg and Mineral Walk to M42-E12 enough frames to position
        // for a Burst move to TB"): S3 (W5) as the T2 challenger — f0 MOVE
        // to a point W-SW of the West egg so the far-mineral walk line
        // passes THROUGH the egg (transparent), the walk carries S3 NE
        // past the egg, then a collision-enabled MOVE to TB CENTER back
        // through the egg (the radial eject is the boost), queued gather
        // on TB closes the leg. Requires --brs13t4 (+far walk). Default off.
        public static bool BlackrockSwTealS3T2 = false;
        // --brss3t2p=x,y: the f0 move point W-SW of the West egg. Default
        // (15.15,12.87) — 1.0u S-SW of the measured N=7 West egg
        // (15.68,13.72) on the egg->M42-E12 line, so the walk passes
        // through the egg.
        public static float BlackrockSwTealS3T2X = 15.15f;
        public static float BlackrockSwTealS3T2Y = 12.87f;
        // --brss3t2walk=N: the frame the f0 move hands off to the far walk.
        // The f0 move covers ~0.9u from S3's start — ~10 frames on S1's
        // accel profile. Default 10.
        public static int BlackrockSwTealS3T2WalkFrame = 10;
        // --brss3t2burst=N: the frame the burst MOVE to TB fires. The walk
        // needs ~12 frames from the handoff to clear the egg NE (~1.4u).
        // Default 22. Tune by probe.
        public static int BlackrockSwTealS3T2BurstFrame = 22;
        // --brss2sb (owner spec 2026-12-04 14:15 "Create a Book for 6-S2 to
        // Speed Mine SB It is the only worker that goes straight to a
        // mineral on any Build"): W6 leaves the suicide squad — f0 move-THRU
        // 0.528 inside SB's rim on the straight start->SB line (NO mineral
        // walk — S2 goes straight), a mid-flight distance-gated SMART, then
        // the champion flip loop transplanted to SB (hf43 wait -> queued
        // flip move to the 0.528-inside-hatchery return point on the SB
        // line -> distance return -> queued chain move-thru -> distance
        // gather -> Jump). SB is SOLO: the loop gather is distance-only
        // (no partner harvest-frame trigger exists).
        public static bool BlackrockSwTealS2Sb = false;
        // --brss2thrudepth=D / --brss2thrudeg=DEG (owner spec 2026-12-04
        // 17:00 "Work on the Move Thru Point for SB"; 18:25 "dont run
        // another test until you have fixed SB"): S2's f0 opener
        // move-thru target — depth D from SB's center, rotated DEG off
        // the SB->hatchery line (same convention as --brstbthrud).
        // Default 0.222 @ 0 reproduces the MineralMoveThruPoint canon
        // exactly (the measured bow-to-N-side behavior); 0.75 @ 0 aims
        // at the rim contact ON the line (the NE face the owner wants)
        // — the mid-flight distance-gated SMART interrupts before
        // arrival, so move completion is not required.
        public static double BlackrockSwTealS2ThruDepth = 0.222;
        public static double BlackrockSwTealS2ThruDeg = 0;
        // --brst2walk=LABEL (owner spec 2026-12-04 17:00 "Change the Mineral
        // Walk of T2 to BB"): T2's f0 mineral-walk target by main-line label.
        // Default BA preserves the champion corridor opener.
        public static string BlackrockSwTealT2WalkMineral = "BA";
        // --brst2burst=N (owner spec 2026-12-04 17:00 "The Egg Burst to TB on
        // frame 9"): replaces T2's corridor move with a frame-N collision
        // MOVE to TB center — the transparent BB walk solidifies overlapping
        // the 13-T4 egg and the radial eject is the burst. Default -1 = off
        // (the corridor opener stays).
        public static int BlackrockSwTealT2BurstFrame = -1;
        // --brsw5hug (owner spec 2026-12-04 13:16 "Show me one with the
        // original egg kept and 5-S3 hugging the Hatchery and 4-S1 mineral
        // Walk"): force W5's hatchery-hug partner book even when
        // --brs13morph is on (the morph normally keeps W5 on the suicide
        // squad / the 13t4 far-walk — "Start S3 on suicide squad until we
        // have data"). With no cancel/cycle flags the original 13-T4 egg
        // is KEPT and hatches naturally. Default off.
        public static bool BlackrockSwTealW5Hug = false;
        // --brsw5burst=N (owner spec 2026-12-03 04:53 "Mineral Walk W5 to
        // M42-E12 until it is almost on top of the Morph then Burst it to
        // BB"): the frame W5's far walk is replaced by the collision-enabled
        // MOVE to BB. W5 starts at (14.5,13.5); the egg sits at
        // ~(15.354,13.659) — by S1's accel profile it is just east of the
        // egg ~f15. Tune by probe. Default 15.
        public static int BlackrockSwTealW5BurstFrame = 15;
        // --brsw5park=N (owner report 2026-12-05 21:56 "Fix S3 back to
        // what it is Supposed to be"): frame W5's hatchery hug becomes
        // the SA park. Bug: the W5 partner book reused T3MoveFrame,
        // which the champion args set to 3 for W1-T3 — the park fired f3
        // and killed the hug after one frame. W5 gets its OWN frame.
        // Default 17 (the pre-13t4 canon).
        public static int BlackrockSwTealW5ParkFrame = 17;
        // --brsw7park=N (owner spec 2026-12-03 04:53 "Mineral Walk W7 to SA
        // when it is near SA it need to position on W4 and wait to
        // Harvest"): the frame W7's SA transit walk is replaced by the MOVE
        // park on SA's center. Must fire BEFORE W7 can engage SA (W4 mines
        // first; W7 from (13.5,14.5) would engage ~f26-30). Default 17.
        public static int BlackrockSwTealW7ParkFrame = 17;
        // --brsw5race=N (owner spec 2026-12-05 22:08 "Then on the Hug
        // Burst Frame S3 and B2 race to BB"): frame W5's hatchery hug
        // RELEASES — instead of the SA park + partner loop, a MOVE to
        // the race test point 1u E / 0.75u N of BB center. -1 = off
        // (the hug book stays). Common test point with W7.
        public static int BlackrockSwTealW5RaceFrame = -1;
        // --brs7race=N (same spec): frame W7's NE hug releases —
        // instead of the SA park + partner loop, a MOVE to the race
        // test point 1u E / 0.75u N of BB center. -1 = off.
        public static int BlackrockSwTealB7RaceFrame = -1;
        // --brsw5stage=X,Y (owner spec 2026-12-05 22:08 race leg): the
        // staging point for W5's staged release. The center hug grinds
        // W5 into the hatchery's SW corner pocket — a west move from
        // there mis-paths (brs_hugrace2: SC2 routed the leg out the SE
        // side and dropped it 4u short). Leg 1 exits due SOUTH to this
        // clear point; leg 2 fires the test-point move only from here.
        // Default (13.5,12.5): measured (brs_hugrace7) the release
        // point and the -1.5 hug park must be >0.3u apart or the staging
        // gate pre-fires and both race commands issue the same frame.
        public static double BlackrockSwTealW5StageX = 13.5;
        public static double BlackrockSwTealW5StageY = 12.5;
        // --brsw5hugx/--brsw5hugy (owner spec 2026-12-05 22:08 race
        // profile): W5's hug target = hatchery center + offset. Measured
        // (brs_hugrace2/5): the center default grinds W5 into the SW
        // corner POCKET — embedded against two rims, any later order
        // mis-paths or drops (SC2 stuck-resolution slides it east and
        // cancels the order). A SOUTH offset parks W5 on the south rim
        // instead (clear exit, and on S1's SA line). Default 0,0 =
        // center (the non-race canon).
        public static float BlackrockSwTealW5HugX = 0.0f;
        public static float BlackrockSwTealW5HugY = 0.0f;
        // --brsb1bb (owner spec 2026-12-04 14:15 "8-B1 Mineral Walks to SA or
        // TA then a hug Boost to B1" + 21:34 "Lets get BB1 and B2 working"):
        // B1 (W8) leaves the suicide squad — f0 mineral walk to --brsb1walk
        // (default SA), at --brsb1burst a collision-enabled MOVE to BB CENTER
        // (the hug boost/solidify probe), a queued gather on BB, then the
        // champion flip loop transplanted to BB (hf43 wait -> queued flip
        // move to the 0.528-inside-hatchery return point on the BB line ->
        // distance return -> queued -30deg chain move-thru -> gated gather ->
        // Jump). BB pairs with W5's 13t4 burst book — the W5/W7 race decides
        // the permanent champion later.
        public static bool BlackrockSwTealB1Bb = false;
        public static string BlackrockSwTealB1WalkMineral = "SA";
        public static int BlackrockSwTealB1BurstFrame = 15;
        public static float BlackrockSwTealB2HugY = 0.0f;
        public static float BlackrockSwTealB2HugX = 0.0f;
        public static bool BlackrockSwTealB2Race = false;
        // --brsw7sa: keep W7's original 13T4 SA-partner book (owner spec
        // 2026-12-03 04:53). Default off — with no active B2 role W7 returns
        // to the suicide squad (owner spec 2026-12-06 07:41 "Put B2 and B1
        // back on Suicide Squad until I the owner have verified each and
        // every step").
        public static bool BlackrockSwTealW7SaPartner = false;
        // --brslabeltest (owner spec 2026-12-06 08:12): display-only label
        // swap for one profile test — W4 shows B2, W5 shows S1, W7 shows B1,
        // W8 shows S3. Books/roles unchanged; only the screen label map.
        public static bool BlackrockSwTealLabelTest = false;
        public static bool BlackrockSwTealFarProbe = false;
        public static int BlackrockSwTealW7BumpFrame = 13;
        // --brs13morph (owner spec 2026-12-02 15:07): the morph-bump
        // experiment on top of --brs13pool. (1) S1's opener becomes a
        // MOVE-THRU: "First give S1 a move thru so that it reaches SA asap"
        // — f7 move to 0.528 PAST SA on the measured f7 approach line
        // (brs_13pool2: W4 at (15.262,13.629) at f7), then the
        // distance-gated SMART on SA's center at D = 0.528 + --brsgatetol
        // fires mid-flight — no deceleration leg. (2) "Start S3 on suicide
        // squad until we have data" — W5 returns to the squad. (3) "Morph
        // the Most West Larva into a drone to see if that causes a Bump to
        // S1" — the most-west larva (the one "sitting on or near S1's
        // starting position") gets TRAIN_DRONE on frame 0; the egg's
        // collision (or transparency) against S1's opening leg is the
        // measurement. 2026-12-03 09:27: "issue the Morph command by Unit
        // ID, not be some selector"; 11:08: "Morph the correct Larva. The
        // one under S1" — the build morphs the LIVE larva nearest S1's
        // (W4's) f0 cell, resolved from this game's own map data and the
        // raw observation, issued to that larva's tag (no x-sort, no
        // hardcoded tag).
        public static bool BlackrockSwTeal13PoolMorph = false;
        // --brspool3pingather=N (brs_pool9 law): frames after the pin-release
        // hf43 wait passes before T1's re-gather fires. The pin body must
        // NOT be harvest-state (1183/1184) at T3's burst-move manifest — a
        // harvest-state body is collision-free and the burst passes through
        // it (brs_pool9: re-gather f231, manifest f235 -> no kick, 17f
        // accel ramp; brs_pool8's pin was orders=[] at the kick and
        // re-gathered only at kick+6). hf43->flip measured ~9f and the kick
        // lands ~manifest+1-8, so 28 ~= flip+19. Default 28.
        public static int BlackrockSwTealPoolT3PinGatherDelay = 28;
        // --brsgatherhf=N (owner spec 2026-12-01 18:09 "T3 is flipping so
        // T1 needs to mineral Walk to TA around f111"): a loop gather row
        // also fires when the target mineral's ACTIVE harvester (the
        // partner) reaches N harvest frames — the approach turns into a
        // mineral walk just before the partner's flip, before the
        // returner's departure crosses it. Default 43 (46f cycle, flip-3
        // — matches the hf43 flip-move trigger).
        public static int BlackrockSwTealGatherHarvestFrames = 43;
        // --brssuicide=N: absolute game frame every book holds to before
        // attacking. Default 762 (owner spec 2026-12-01 12:35: "fix the
        // suicide to frame 762, about 30 game seconds" — supersedes the
        // 07:52 "bank 200" contract).
        public static int BlackrockSwTealSuicideFrame = 762;
        // --brstbthru=D (owner spec 19:46 "what Move Thru point works
        // best"): append a TB move-thru probe MOVE at depth D from TB's
        // center on the hatchery side, fired at --brstbthruframe (default
        // f100, after the f46 return leg lands ~f77). Default -1 (off).
        public static double BlackrockSwTealTbThruDepth = -1.0;
        public static int BlackrockSwTealTbThruFrame = 100;
        // --brstbthruang=DEG (owner go-ahead 2026-11-30 22:55): rotates the
        // TB move-thru probe target around TB's center off the hatchery
        // line (same convention as --brsaim), sweeping the second-approach
        // angle. Default 0 = on the line.
        public static int BlackrockSwTealTbThruDeg = 0;
        // --brsathru=D / --brsathruang=DEG / --brsathruframe=N (owner go
        // 2026-11-30 23:23 "go for TA"): TA second-approach move-thru probe
        // for W2, mirroring the TB knobs. When set, W2's suicide hold
        // extends to f160 so the probe completes inside the telemetry
        // window. Default -1 (off — fixed 0.222-depth on-line probe at f60).
        public static double BlackrockSwTealTaThruDepth = -1.0;
        // Default -30 = measured champion (2026-11-30 sweep): TA's dead
        // band is -20..+10deg (on-line wedges on the hatchery rim); -30
        // clears with 5deg+ margin and ties the fastest 28f leg.
        public static int BlackrockSwTealTaThruDeg = -30;
        public static int BlackrockSwTealTaThruFrame = 60;
        // --brsflip (owner spec 2026-11-30 18:20 "learn the fastest flip
        // for TA and TB"): append flip legs to W2 (TA return + 0.528-inside
        // move-thru probe) and W4 (TB stand + return).
        public static bool BlackrockSwTealFlip = false;
        // --brsaim=DEG (owner spec 2026-11-30 18:04): round-footprint
        // approach learning — rotate T1's TA-move aim point around TA's
        // center by DEG degrees off the hatchery-center->TA-center line,
        // at the measured 0.75u rim-stand radius (brsx35 runs). Null =
        // aim at TA's exact center (original spec). "Aim off center for
        // the initial leg for the next leg to be optimal."
        public static int? BlackrockSwTealT1AimDeg = null;
        // --patternasplit (owner spec 2026-11-25 05:30): split-formation
        // Pattern A — the inside six walk straight to their nearest mineral
        // and speed-mine on the 6-S2 model, W3 becomes SA's second miner
        // after its W2 part, and the yellow wing rotates (W10 bumps W11 to
        // YA then is BA's second miner; W11 is the YA first miner via the
        // SB mineral walk). SE only; implies flip68build.
        public static bool PatternASplitBuildMode = false;
        // --patternaretinside (owner experiment 2026-11-19 09:58): Pattern A
        // with the return move-thru point inside the hatchery at worker
        // radius - 0.05 instead of 0.05 off the footprint.
        public static bool PatternARetInsideBuildMode = false;
        // --patternalead2 (owner experiment 2026-11-19 10:43): Pattern A with
        // the SMART return two frames short of the return point (onset-2).
        public static bool PatternARetLead2BuildMode = false;
        // --patternastand1/--patternastand2/--patternahalf1/--patternahalf2
        // (owner experiment 2026-11-19 11:11): return move-thru at the
        // closest legal stand (3.125) or halfway (2.9625), SMART lead -1/-2.
        public static bool PatternARetStand1BuildMode = false;
        public static bool PatternARetStand2BuildMode = false;
        public static bool PatternARetHalf1BuildMode = false;
        public static bool PatternARetHalf2BuildMode = false;
        // --patternaharvest/--patternaharvestfar1/--patternaharvestfar2
        // (owner spec 2026-11-19 12:30): Pattern A with the move-thru on
        // the cycle harvest leg (SMART-ray point 1.05 / 1.15 / 1.25).
        public static bool PatternAHarvestThruBuildMode = false;
        public static bool PatternAHarvestFar1BuildMode = false;
        public static bool PatternAHarvestFar2BuildMode = false;
        // --patternaharvestaim (owner spec 2026-11-19 15:06): Pattern A
        // harvest move-thru + SMART-frame drift steering (aim offset per
        // mineral: SB 0.2 SW of the SMH line, TA/TB 0.15 E, others on-ray).
        public static bool PatternAHarvestAimBuildMode = false;
        // --patternaharvestclosest (owner spec 2026-11-19 15:16): harvest
        // move-thru aimed down the mineral-center -> hatchery ray so the
        // stand lands on the shortest-walk line for both legs.
        public static bool PatternAHarvestClosestBuildMode = false;
        // --patternaharvestwest (owner spec 2026-11-19 15:24): east-column
        // minerals (SB, BB, BA, YA, YB) aim the harvest move-thru DUE WEST
        // at the west vertex — the closest part of the mineral to the
        // hatchery — so the stand lands on the shortest-walk point.
        public static bool PatternAHarvestWestBuildMode = false;
        // --patternaharvestwestsmart (owner spec 2026-11-19 15:33): east
        // column harvests with a literal POINT-SMART at the west-vertex
        // stand (unit SMART re-aims at center x,y and slides off the
        // closest point); return onset recalculated from the stand.
        public static bool PatternAHarvestWestSmartBuildMode = false;
        // --stairstep (owner spec 2026-11-19 19:25): park 11, 6-S2 mines
        // SB/BB/BA/YB from three stopped stand points each; measure the
        // resolved stand's hatchery distance per mine.
        public static bool StairStepBuildMode = false;
        // Master switch selecting the active opening build in BabySharkBot. True = the
        // 12-pool race (TwelvePoolBuild: no drone morphing past 12, pool at 200 minerals);
        // false = the BuildIne mining-test build.
        public static bool UseTwelvePoolBuild = true;
        // Master switch for the worker-collision pass-through service inside
        // BabySharkMiningManager. When true, a non-carrying worker about to bump a
        // carrying worker is SMART-walked through its own mineral and the worker's
        // instruction list resumes at the suspended row once the pair is clear.
        public static bool WorkerCollisionAvoidance = true;
        // Autorun test harness (owner request 2026-10-17 22:41): when the bank
        // reaches 200 minerals, suppress every other command, cancel the
        // spawning pool if it exists, and order all workers to attack our own
        // hatchery so the game ends immediately — the opponent otherwise takes
        // ~7 minutes to end the game, which blocks the frame-at-200
        // optimization loop. Enabled only via the --suicide-end command line
        // flag; never active in ladder or normal runs.
        public static bool EarlySuicideTestEnd = false;
        // Bump test harness (owner spec 2026-10-18; frame-schedule choreography
        // 2026-10-20 "South New Worker Order", REPLACES the retired 2026-10-19
        // distance-trigger chase):
        // BumpTestMode 0 (default) = the frame-schedule choreography: T4/T5 walk
        // SA and Y4/Y5 walk SB for frames 0-5 — Y4/Y5 until 0.4u clear of every
        // role-1/2/3 worker — then all four follow T1/Y1's live position every
        // frame 6-18, mineral-walk SB at frame 19, and stage on their own B
        // mineral at frame 25 (Y-side chaser B2->Y5 per the 2026-10-21 W12/W10
        // switch worker order).
        // 1 = no-help baseline (T4/T5/Y4/Y5 mineral-walk at frame 0).
        // 2/3 = aliases of 0 (modes 0/2/3 behave identically; owner directive
        // 2026-10-20 19:03: the choreography is the default opening, no flag).
        // BumpAngle is the retired stand-point rotation knob (now inert).
        public static int BumpTestMode = 0;
        public static float BumpAngleDegrees = 0f;
        // T1 arrival test battery (owner spec 2026-10-24 18:16): --t1test=N (0-9)
        // selects startup-book variants for T1/T4/T5 that measure T1's time to the
        // TA SM Harvest position. Variant = N / 2: 0 = T4/T5 mineral-walk clear of
        // T1, no bumping; 1 = control (current chase-bump book); 2 = T4/T5 move to
        // SA then follow T1 from frame 6; 3 = T1 via the SM-line halfway Star +
        // T4/T5 mineral-walk to SA then follow at star arrival; 4 = same with
        // T4/T5 moving to SA instead of mineral walking. Spawn: even N = NW
        // (seed 1), odd N = SE (seed 2). -1 = disabled (normal books).
        public static int T1TestNumber = -1;
        // T4 mineral-walk duration before the TB bump move (owner test suite
        // 2026-10-27 15:24): --t4walk=N frames of SA mineral-walk, then the
        // move to TB that crosses T1's SMH line. -1 = built-in default (6).
        public static int T4WalkFrames = -1;
        // --t4angle=D (owner test suite 2026-10-28 08:14): T4 STARTS with a
        // plain MOVE (not a mineral walk) along its latched start -> SA-mineral
        // heading rotated by D degrees (+ = counterclockwise in map coords,
        // 0 = the old mineral-walk heading), switching to the TB bump move at
        // frame 8. int.MinValue = disabled (normal mineral-walk book).
        public static int T4AngleDegrees = int.MinValue;
        // --gatelead=N (owner test suite 2026-10-28 08:51): fire T1's SMH Smart
        // N frames BEFORE SMH arrival (threshold = 0.2u + N x 0.15u cruise) so
        // the order-latency overlaps the last stretch of travel instead of
        // starting at the stand. 0 = on-arrival (champion N=8 control).
        public static int SmhSmartGateLeadFrames = 0;
        // --t1trace: per-frame T1 position/ability/carrying dump, relative
        // frames 5-80 (diagnoses the Smart -> pickup walk-in).
        public static bool T1PositionTrace = false;
        // --wpos (owner spec 2026-11-23 11:06 "if the telemetry shows
        // deceleration then it needs investigation"): per-frame position/
        // ability/carrying dump for EVERY labeled worker across the whole
        // run — the leg-speed audit feeding the move-thru + latest-SMART
        // maximization. Telemetry only; never gates a command.
        public static bool WorkerPositionTrace = false;
        // --retlead=N (owner sweep 2026-11-23 12:51 "cobra kai sweep the
        // leg"): 3-T2's cycle pre-issues its return move-thru QUEUED N harvest
        // frames before the pickup edge (cycle=46), killing the measured
        // 8-frame post-flip stand. Sweep value under test; 0 = the standard
        // flip-frame move. RESULT: broken at every N — the queued move strands
        // the queued SMART Return (dangling return); superseded by retsmartdelay.
        public static int ReturnMoveLeadFrames = 0;
        // --retsmartdelay=M (owner sweep 2026-11-23): 3-T2's cycle issues the
        // return MOVE ALONE on the flip frame and the SMART Return QUEUED M
        // frames later — tests whether the 8-frame post-pickup window is a
        // same-action overwrite (MOVE manifests instantly) or a true pickup
        // lock. 0 = same-frame issue (the standard cycle).
        public static int ReturnSmartDelayFrames = 0;
        // --t1angle=D (owner test 2026-11-04 20:31): rotate T1's start-line
        // (BumpWalkIntersectF10) direction by D degrees around T1's latched
        // start (+ = counterclockwise in map coords, same convention as
        // --t4angle). 0 = the diagram line (start thru the meet point).
        public static float T1StartAngleDeg = 0f;
        // --meetframe=N (owner test 2026-11-04 20:31): the relative frame T1
        // and T4 switch to the BumpSmhThruPoint move. -1 = built-in default
        // (11; f10 and f11 both seat T1 at f22 on SE, f9 seats f23).
        public static int BumpMeetFrame = -1;
        // --smrthru=U (owner question 2026-11-05 15:27: "how much Move thru
        // distance do we need... 0.3u past the target point or greater or
        // less?"): overrides the SMR thru distance (built-in 2.0u). Sweep to
        // find the minimum that still overrides the cargo-return
        // deceleration crawl at the hatchery rim. -1 = built-in default.
        public static float SmrThruUnitsOverride = -1f;
        // --staymin (owner spec 2026-11-05 15:47): steady-state mining harness —
        // every worker repeats ONLY its first (startup) mineral forever on the
        // {X,X} self-pair SMH/SMR points (T1:TA, T2/T4:TB, T3:SA, S2/T5:SB,
        // B2/Y5:BB, Y3:BA, Y2/Y4:YB, Y1:YA); the 5x5 rotation chapters, T1's
        // TB/TA detour, the swing books and B2's pool build are all skipped so
        // every worker runs an identical repeating cycle for leg-timing and
        // turn-around queueing tests. Pair with --suicide-end --suicide-200.
        public static bool StayMineralLoop = false;
        // --s3burst=N (owner spec 2026-11-28 11:43): sweep override for the
        // stay-f166 S3 burst move start frame; -1 = computed (the S1
        // crossing). SA's first harvest ran 5 frames behind the other A
        // minerals under the computed f6.
        public static int S3BurstMoveFrameOverride = -1;
        // --s3walkba (owner spec 2026-11-28 12:05): S3's opening mineral walk
        // targets BA instead of BB — a different starting angle for the
        // burst turn onto SA.
        public static bool S3WalkToBa = false;
        // --s3smarttol=X (owner spec 2026-11-28 11:43 follow-up): S3's
        // arrival-gated SMART SA position tolerance. 0.75 waits for the
        // burst move to decelerate to the face; a larger tolerance fires the
        // SMART mid-approach at cruise (the move-thru lesson: Smart before
        // the decel phase).
        public static float S3SmartArrivalTolerance = 0.75f;
        // --stepwindow=N (owner spec 2026-11-14 06:30): override the
        // Debugger.Break() frame window so a step-thru can run past the
        // hard-coded branch caps (e.g. 215 under the old suicide-end probe runs).
        public static int StepBreakWindowOverride = -1;
        // --stepfrom=N (owner spec 2026-12-10 02:33 "start breaking on f900
        // and have no stop break frame"): break EVERY frame from N onward —
        // no stop frame. When set, the f0..stepwindow opening window is
        // suppressed (the from-frame owns the whole break schedule).
        public static int StepBreakFromFrame = -1;
        // --jitlog (owner spec 2026-11-14 14:36): JIT collision-avoidance
        // tracking, log-only — per-worker gather engagement (flip ETA =
        // gather + 46), outbound ETAs vs occupancy, and predicted crossing
        // frames for returner×outbound and returner×returner pairs.
        public static bool JitCollisionLog = false;
        // --jitact (owner go 2026-11-14 16:39): JIT action layer, rule 1 —
        // on a mineral flip, if the predicted post-flip idle window (next
        // assigned worker's ETA minus the flip frame) exceeds
        // JitIdleThreshold frames, redirect the closest OUTBOUND worker whose
        // book targets the other mineral, provided the other mineral keeps a
        // seated miner and its own predicted idle stays under the threshold.
        // Implies JitCollisionLog (tracking state feeds the rule).
        public static bool JitActionLayer = false;
        // --jitidle=N: post-flip idle window threshold (frames) for --jitact.
        public static int JitIdleThreshold = 25;
        // Pattern B (owner spec 2026-11-07 05:47): under --staymin the four
        // second miners (T4/T5/Y5/Y4) switch permanently to the team A
        // mineral after their first B-mineral flip. ON by default under
        // --staymin; --nopatternb gives the pure stay-mineral control.
        public static bool PatternBMineralSwitch = true;
        // Pattern A (owner spec 2026-11-07 05:47/08:16, "mine the same way
        // Sharky does"): under --staymin the four extra workers skip their B
        // mineral entirely and take turns on an A mineral from the start —
        // T5 stages TA (T1), T4 stages SA (T3), Y4 stages BA (Y3), Y5 stages
        // YA (Y1). Bump choreography unchanged. --patterna enables; mutually
        // exclusive with Pattern B (no B-mineral first set to switch from).
        public static bool PatternAStart = false;
        // Pattern C (owner spec 2026-11-07 19:52): "mostly B pattern, but send
        // Y5 to SA" with per-trip rotation. Start: TA:T1, TB:T2+T4, SA:T3+Y5,
        // SB:S2+T5, BB:B2 (late arrival), BA:Y3, YB:Y2+Y4, YA:Y1 — then
        // "the first miners on SA, SB, and BB all rotate right": T3 alternates
        // SA/SB, S2 alternates SB/BB, B2 alternates BB/BA from trip 2 on.
        // "TA/TB and YA/YB start with a B pattern so the workers repeat the
        // same mineral twice and the second worker from TB and YB starts the
        // rotations": T4 = TB,TB then TA/TB alternating; Y4 = YB,YB then
        // YA/YB alternating. Pinned: T1=TA, T2=TB, Y5=SA, T5=SB, Y3=BA,
        // Y1=YA, Y2=YB. Result: every pair (TA/TB, SA/SB, BA/BB, YA/YB) ends
        // up with 3 workers. --patternc enables; implies no Pattern B switch.
        public static bool PatternCRotation = false;
        // --patternd (owner spec 2026-11-08 08:55, "a variation of Pattern A"):
        // return-swap rotation — the FAST workers rotate onto the slow B
        // minerals from trip 2 so no worker runs three slow trips:
        //   T1: TA,TB,TA,TB...   T2: TB,TA,TB,TA...   T5: pinned TA
        //   Y1: YA,YB,YA,YB...   Y2: YB,YA,YB,YA...   Y5: pinned YA
        //   S2: SB,BB,SB,BB...   B2: BB,SB,BB,SB...   T4: SB then BB,SB...
        //   T3: pinned SA (solo — T4 no longer parks at SA's SMH)
        //   Y3/Y4: pinned BA. T4's bump choreography is unchanged (walk rows
        //   are role-keyed); only its post-bump stage/harvest mineral moves
        //   SA -> SB. The crossing bump (T1 mineral-walks thru T2's return
        //   path) is a later stage — this flag is the schedule only.
        public static bool PatternDReturnSwap = false;
        // --smhcorner (owner spec 2026-11-06 14:30): "S2 should be returning
        // cargo much faster but takes a detour to the center of the mineral
        // instead of the left point which is a shorter walk in both
        // directions." Mineral fields have a 2x1 footprint (measured stand
        // offsets: 1.25u on east/west faces, 0.83u on north/south faces), so
        // for a diagonal hatchery approach the CLOSEST stand point is the
        // footprint CORNER, not the face midpoint the measured SMH captures.
        // When enabled, each mineral's SmHarvestPoint is recomputed as the
        // closest point of the stand rectangle to the SmReturnPoint.
        public static bool SmhCornerStand = false;
        // T2 return-leg frame sweep (owner spec 2026-11-22 11:04): when
        // T2ReturnFrame >= 0, the Flip68 JIT build overrides 2-T1's row 5
        // with a NON-QUEUED SMART Return at that absolute frame and extends
        // the row-4 JIT move-thru point by T2MoveExt units toward the
        // hatchery. Defaults reproduce the champion book exactly.
        public static int T2ReturnFrame = -1;
        public static float T2MoveExt = 0f;
        // T1 queued-return test (owner spec 2026-11-22 19:48): when true, the
        // Flip68 T1 chain books a REACHABLE straight-line stand point (3.125)
        // at the flip frame and a QUEUED SMART Return behind it — the return
        // chains at move completion with no mid-cruise brake (champion shape)
        // on the straight-line TB leg.
        public static bool T1QueuedReturn = false;
        // T1 stand-offset sweep (owner spec 2026-11-22 20:22): when > 0, the
        // queued-return stand point uses this radius instead of
        // ReturnThruStandOffset (3.125). 2.875 = rim contact, the closest
        // legal stand.
        public static float T1StandOffset = -1f;
        // T2 line test (owner spec 2026-11-22 22:04): when > 0, 3-T2's
        // post-flip rows become MOVE to a return-circle point + QUEUED SMART
        // Return + QUEUED SMART TA. 1 = JIT TA/TB return bearing, 2 = TB's
        // speed-mining SmReturnPoint bearing, 3 = midpoint of both (all
        // projected to ReturnThruStandOffset). 0 = normal SMART Return.
        public static int T2LineMode = 0;
        // Pass-2 levers for the T2 line test (owner spec 2026-11-22 22:04
        // "make more passes ... improving the Frame that the Smart Return,
        // different point and move thru distance and Smart Frames"):
        // T2LineRetFrame >= 0 makes the SMART Return NON-QUEUED at that
        // absolute frame; T2LineDeep moves the point to radius
        // ReturnThruStandOffset-0.528 (requires a non-queued return frame).
        public static int T2LineRetFrame = -1;
        public static bool T2LineDeep = false;
        // T2 circle-point radius sweep (owner pass 3, mirroring the T1 2.95
        // discovery): when > 0, replaces ReturnThruStandOffset for the T2 line
        // point (queued shape — smaller radius = earlier move completion =
        // earlier chained deposit).
        public static float T2LineRadius = -1f;
        // T1 mineral-walk exit sweep (owner spec 2026-11-22 23:10): when >= 0,
        // the MOVE re-issue that ends 2-T1's corridor mineral walk fires at this
        // ABSOLUTE frame instead of 108 — ending the walk sooner makes T1 solid
        // again near the deepest overlap with 3-T2 so the two may push each
        // other (T2 W/N toward its stand, T1 E/N toward TB). Only meaningful
        // with T2LineMode > 0 (the walk rows are booked only there).
        public static int T1WalkEnd = -1;
        // Resolved once per run by the mining manager (role "T1" -> unit tag);
        // the telemetry service matches this tag because T1's WorkerEntryDto
        // Label arrives empty.
        public static ulong T1TraceUnitTag = 0;
        // Early-suicide trigger (owner spec 2026-10-28 08:14): --suicide-end
        // now fires when the named role has RETURNED ITS FIRST CARGO (the
        // optimization metric is time-to-first-return), instead of the
        // 200-mineral bank. --suicide-200 selects the old bank trigger;
        // --suicide-role=NAME moves the role (default T1; later Y1).
        public static bool EarlySuicideOnRoleReturn = true;
        public static string EarlySuicideRole = "T1";
        // Bump choreography guide overlay (owner spec 2026-10-26 05:45): --bumpviz
        // draws persistent per-frame debug geometry for both start locations —
        // hatchery footprint circles (+0.4u), mineral harvest-distance circles in
        // mineral colors (+0.4u), the TA SM Return -> SM Harvest line, frame-0
        // worker cross hatches, and telemetry circles (T1/T4/T5 distances from
        // their start at milestone frames). Ground-height lines/circles so nothing
        // floats; re-sent every frame so the overlay persists.
        public static bool BumpChoreographyViz = false;
        // --hbands (owner request 2026-11-12 09:01): draw 3 circles around the
        // hatchery — shortest, middle, and longest radius to the 8 §77
        // engine-verified harvest stands — plus a marker at each stand.
        public static bool BumpVizHarvestBands = false;
        // --naturaltest (owner spec 2026-10-28 14:13, "Test 1"): passive
        // observation build. ALL worker mining commands are suppressed (the
        // build manager seeds no instruction sets, so the mining manager has
        // nothing to execute) and the engine's natural auto-mining picks the
        // harvest/return stand points. Production only: drone to 13, overlord
        // at 100 bank, drone to 14, overlord at the next 100, then drones to
        // 32. No suicide, no buildings. Telemetry recording continues
        // unchanged (worker_commands_*.jsonl WorkerObservation records carry
        // per-frame positions/orders, now with the raw order target tag).
        public static bool NaturalObservationMode = false;

        // --f0test (owner spec 2026-10-31 16:15): first-20-frames telemetry test.
        // T1 rolls 2u-past the TA SMH (no assist), Y1 rolls 2u-past the YA
        // harvest point; T4+T5 mineral-walk to SA, B2+Y4 mineral-walk to BA;
        // T2/T3/S2/Y2/Y3/Y5 suicide at frame 0; the six telemetry workers
        // suicide when both T1 and Y1 reached their minerals or at frame 19.
        // F0TelemetryService owns ALL worker commands; start-centered circles
        // at the frame 9/11/13 telemetry radii + T1/Y1 SMH lines + T5/B2 red
        // mineral-walk lines are drawn every frame (both starts).
        public static bool F0TelemetryMode = false;
        // --f0gate=X (2026-11-03): F0Test roller SMART handoff radius in game
        // units (the roller's SmartRangeRadius). SE-start battery (pickup =
        // first cargo buff, the honest time-to-mining metric):
        //   gate 0.45+bump f68/67 | 0.45 no-bump f68/68 | 0.90 f68/68 |
        //   1.20 f69/69 | 1.50 f75/72 | 2.10 f75/72 | 2.50 f74/72 (pure engine)
        //   E1 via-angle pin attempts (-24deg/-35deg): f69/f68 — no gain.
        // Conclusions: the 1183 "arrival" gains at wide gates were phantom
        // (order assignment, not seating); physical seating ~f20 + fixed
        // ~48-frame gather dominate; the f13 bump is worth 0-2 pickup frames.
        // Default 0.45 = the production champion value.
        public static float F0SmartGateRadius = 0.45f;
        // --f0nobump (2026-11-03): F0Test control — T4/B2 hold against the
        // wall instead of crossing the rollers' corridors (no bump).
        public static bool F0NoBump = false;
        // --f0t1via=deg,dist,untilFrame / --f0y1via=... (2026-11-03 E-series):
        // roller via-point — roll at (bearing-to-anchor + deg) for dist units
        // until untilFrame, then home on the true anchor. deg=0 disables.
        public static double F0T1ViaDeltaDeg = 0.0;
        public static double F0T1ViaDist = 1.2;
        public static int F0T1ViaUntilFrame = 8;
        public static double F0Y1ViaDeltaDeg = 0.0;
        public static double F0Y1ViaDist = 1.2;
        public static int F0Y1ViaUntilFrame = 8;
        // --f0return=move (2026-11-03): return-leg assist — on the cargo-pickup
        // frame the roller gets a MOVE 2u toward the hatchery, and one frame
        // later a SMART on the hatchery (engine return re-issue). Default off
        // (engine handles the return on its own).
        public static bool F0ReturnAssist = false;
        // --f0switch=N (2026-11-03): bump-switch test — T1 rolls toward T4's
        // f13 mineral-walk position (the collision point, start + 0.872u
        // toward the SA center) until frame N, when T1, T4 and T5 each get a
        // direct MOVE onto the TA SMH anchor (replacing T4's f13-18 follow).
        // -1 = off.
        public static int F0SwitchFrame = -1;
        // --f0switchctl (2026-11-03): with --f0switch=N, replaces T4/T5 with
        // hold-at-wall books (T1's roller behavior unchanged) so the
        // variant-minus-control T1 trajectory difference isolates the bump
        // displacement vector.
        public static bool F0SwitchControl = false;

        // --smsweep (owner spec 2026-10-29 08:39): SM-harvest-point angular
        // sweep measurement. Two workers per far mineral (SB, BB, BA, YB, YA)
        // leapfrog Smart commands from approach points 1.87u out, sweeping the
        // approach angle +5 deg until the stand point's distance to hatchery
        // circle 1 (2.91u) worsens, back down in 2 deg steps to the best, then
        // 1 deg fill. The SmSweepService owns ALL worker commands in this mode;
        // books, collision detours, return interrupts and temp-drone onboarding
        // are suppressed exactly like NaturalObservationMode.
        public static bool SmSweepMode = false;

        // --smstage (owner spec 2026-10-29 12:11): verify/tipping/staging test
        // built on the --smsweep results. For each far mineral (SB, BB, BA, YB,
        // YA): (1) verify the measured ideal stand point — Smart from the 1.87u
        // approach at the sweep's best angle, worker must stand on the point and
        // actually harvest (mineral contents drop); (2) tipping scan — approach
        // at best+k deg (1 deg steps, interleaved +/-) until the stand misses
        // the ideal point by > 0.15u, giving the greatest +/- angle that still
        // hits; (3) staging area — place the worker at the ideal stand + r u
        // toward the hatchery (r = 0.30..0.60, plus flanks), Stop, and watch
        // whether it holds without wandering; from promising spots a Smart must
        // still hit the ideal point. SmStageService owns ALL worker commands.
        public static bool SmStageMode = false;
        // Optional subset filter (e.g. --smminerals=SB,BB); empty = all five.
        public static string SmStageMinerals = string.Empty;

        // --smhandoff (owner spec 2026-10-29 16:37): staging with 2 workers per
        // far mineral and harvest frames. Worker A harvests (MOVE to the 1.87u
        // approach at the sweep best angle, then SMART); worker B holds at the
        // staging spot (ideal stand + SmHandoffRadius u toward the hatchery,
        // bearing 0) until A has ACCUMULATED 32 harvest frames (stationary +
        // gather 1183 — same convention as HarvestFrameTracker), then B
        // receives a SMART on the mineral. Measures the handoff: B stand vs
        // ideal, the wait-to-harvest seam (mineral idle frames), and mutual
        // drift/interference between the staged holder and the active
        // harvester. SmHandoffService owns ALL worker commands.
        public static bool SmHandoffMode = false;
        // Optional subset filter (e.g. --smminerals=SB,BB); empty = all five.
        public static string SmHandoffMinerals = string.Empty;
        // Staging radius from the ideal stand toward the hatchery (default 0.40).
        public static double SmHandoffRadius = 0.40;
        // --smbearing= (owner spec 2026-10-29 18:09 follow-up): stage B at this
        // offset (degrees) from the mineral's sweep best-angle corridor instead
        // of dead on the hatchery line (0 = original behavior). The sign is
        // auto-chosen per mineral — whichever side puts more distance between
        // B's spot and A's 1.87u approach point. Motivation: at bearing 0 the
        // staging spot sits on A's walk-in corridor (best angles are 2-16 deg),
        // which shoved B (hold drifts up to 1.37u) and stalled A (SB NW gap 16).
        public static double SmHandoffBearing = 0.0;
        // Spawn guard REMOVED 2026-10-20 (owner directive "Turn NW Start back
        // on"): NW games no longer exit; the flag and its only consumer are gone.
        // 13-B3 extractor trick (owner spec 2026-10-15): set by the mining manager's
        // trick driver, read by TwelvePoolBuild's drone morph gating. MorphBegun = the
        // trick larva's TRAIN_DRONE order was observed (supply 14/14); Done = the
        // extractor cancel was issued (either path) so temp morphing may resume.
        public static bool B3ExtractorTrickMorphBegun = false;
        public static bool B3ExtractorTrickDone = false;
        public static bool B3ExtractorTrickOverlordQueued = false;
        // B3 Macro Hatchery test (owner spec 2026-10-16 18:35): set by the mining
        // manager's milestone watcher the frame the hatchery build resolves
        // (SUCCESS = hatchery under construction observed at the site; FAILURE =
        // none appeared within the verify window). While true every manager
        // strips its unit commands (debug draws still pass) so the owner can
        // inspect the frozen scene — the SC2 protocol has no true pause.
        public static bool MacroHatcheryTestFrozen = false;
        public static int StartFrame = 0;
        public static bool CreateWorkerFrameZero = true;

        public static int GetRelativeFrame(int currentFrame)
        {
            return currentFrame - StartFrame;
        }
        /// <summary>
        /// Set to true once the BabySharkMiningManager has been created and registered with the bot.
        /// Used as a lightweight indicator that the mining manager is (or should be) running.
        /// </summary>
        public static bool MiningManagerStarted = false;
        public static bool M1Bump = false;
        public static bool M8Bump = false;
        public static bool T1Bump = true;
        public static bool S1Bump = true;
        public static bool B1Bump = true;
        public static bool Y1Bump = true;
        public static bool[] M1IsFar = new bool[0];
        public static bool[] M8IsFar = new bool[0];

            /// <summary>
            /// Enable debug drawing to SC2 client (labels, points, lines, etc.).
            /// Automatically set to true in DEBUG builds via conditional compilation.
            /// Defaults to false for Release builds and headless ladder games.
            /// IMPORTANT: Drawing calls will crash headless/ladder environments. Never enable in production.
            /// </summary>
#if DEBUG
        public static bool EnableDebugDrawing = true;
#else
        public static bool EnableDebugDrawing = false;
#endif
    }
    public static class Globals
    {
        public static int helloWorld = 0;
        public static int isThisOnTheScreen = 0;
        public static string currentMap = "";
        public static string currentMapCurrentVersion = "";
        public static int CurrentStartIndex = -1;
        public static Dictionary<int, Vector2Dto> CurrentW4PositionsByStart = new Dictionary<int, Vector2Dto>();
        public static MawBaseLocationData CurrentMapData = null;
        public static ObservationSnapshotDto CurrentObservation = new();
        public static string currentMapVespineBase = "";
        public static string currentMapVespineFullMap = "";
        public static string currentMapMineralsBase = "";
        public static string currentMapMineralsFullMap = "";
        public static string currentMapCoordinates = "";
        public static string currentMapStartLocation = "";
        public static string currentMapMiningBase = "";
        public static string currentMapMiningFullMap = "";
        // Expected number of possible start locations for this map (2 or 3)
        
    }
}