using SC2APIProtocol;
using Sharky;
using Sharky.DefaultBot;
using Sharky.MicroTasks.Zerg;
using BabySharkBot.Setup;
using BabySharkBot.Managers;
using MemoryPack;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using AI = BabySharkBot;

namespace BabySharkBot
{
    class Program
    {
        static void Main(string[] args)
        {
            ConsecrationofMyStarCraftIIBotProject.Invoke();
            Console.WriteLine("Starting BabySharkBot");
            Console.WriteLine($"[BUILD ID] ROOT-20260813-SPAWN-FIX assembly={typeof(Program).Assembly.Location} base={AppContext.BaseDirectory}");
            ConfigureRlModes(args);

            Console.WriteLine($"BabySharkBot: 5x5 rotation experiment {(Settings.IsMagannatha5x5Rotation ? "ENABLED" : "disabled")}");

            var maps = new[]
            {
                //"AbyssalReefAIE.SC2Map",
                //"AcropolisAIE.SC2Map",
                //"AutomatonAIE.SC2Map",
                "EphemeronAIE.SC2Map",
                "IncorporealAIE_v4.SC2Map",
                //"InterloperAIE.SC2Map",
                //"LastFantasyAIE.SC2Map",
                "LeyLinesAIE_v3.SC2Map",
               "MagannathaAIE_v2.SC2Map",
                "PersephoneAIE_v4.SC2Map",
                "PylonAIE_v4.SC2Map",
               "ThunderbirdAIE.SC2Map",
                "TorchesAIE_v4.SC2Map",
                "UltraloveAIE_v2.SC2Map"
            };

            var random = new Random();
            //var randomMap = maps[random.Next(maps.Length)];

            //var randomMap = "Habitation Station.SC2Map";
            //var randomMap = "Cloud Kingdom.SC2Map";
            //var randomMap = "InterloperAIE.SC2Map";
            //var randomMap = "W8_InterloperAIE.SC2Map";
            //var randomMap = "TorchesAIE_v4.SC2Map";
            //var randomMap = "LastFantasyAIE.SC2Map";
            //var randomMap = "MagannathaAIE_v2.SC2Map";

            //2027 Season 1 ladder map rotation
            var randomMap = "BlackrockAIE.SC2Map";
            //var randomMap = "LockdownAIE.SC2Map";
            //var randomMap = "OldRepublicAIE.SC2Map";
            //var randomMap = "RainfallAIE.SC2Map";
            //var randomMap = "RubyRockAIE.SC2Map";
            //var randomMap = "TourmalineAIE.SC2Map";
            //var randomMap = "WinterMadnessAIE.SC2Map";


            // --dump-dat (owner request 2026-10-23): deserialize the persisted
            // map data and write it as JSON so tooling can inspect/adjust the
            // stored coordinates without a game running.
            if (args.Any(a => string.Equals(a, "--dump-dat", StringComparison.OrdinalIgnoreCase)))
            {
                DumpMapDataToJson(randomMap);
                return;
            }
            // --apply-dat=<adjustments.json> (owner request 2026-10-23): shift the
            // stored harvest coordinates for named minerals to the measured
            // worker stop positions, preserving the existing HarvestPoint ->
            // SmHarvestPoint offset. Backs up the dat first.
            var applyArg = args.FirstOrDefault(a => a.StartsWith("--apply-dat=", StringComparison.OrdinalIgnoreCase));
            if (applyArg != null)
            {
                ApplyDatAdjustments(randomMap, applyArg.Substring("--apply-dat=".Length));
                return;
            }
            //var randomMap = "AbyssalReefAIE.SC2Map";
            //var randomMap = "AcropolisAIE.SC2Map";
            //var randomMap = "AutomatonAIE.SC2Map";
            //var randomMap = "EphemeronAIE.SC2Map";
            //var randomMap = "IncorporealAIE_v4.SC2Map";
            //var randomMap = "LeyLinesAIE_v3.SC2Map";
            //var randomMap = "PersephoneAIE_v4.SC2Map";
            //var randomMap = "PylonAIE_v4.SC2Map";
            //var randomMap = "ThunderbirdAIE.SC2Map";
            //var randomMap = "UltraloveAIE_v2.SC2Map";

            const string botName = "Saint Padre Pio";

            // Harness-only flags (--suicide-end/--seed=N/--bump-test=...) must not
            // reroute dat naming into ladder parsing: LadderArgs.MapName comes out
            // empty for them, which silently switched the bot onto the recompute
            // path and wrote unknown_map.dat. Only real ladder args may override.
            var hasLadderArgsEarly = args.Any(a => !IsHarnessArg(a));
            var mapNameForData = randomMap;
            if (hasLadderArgsEarly)
            {
                var ladderArgs = new LadderArgs(args);
                mapNameForData = ladderArgs.MapName;
            }

            Settings.CurrentMapName = mapNameForData ?? string.Empty;
            Settings.SerializeDataLoaded = false;
            Settings.MapDataLoaded = false;

            // --naturaltest (owner spec 2026-10-28 14:13, "Test 1"): passive
            // observation — no worker mining commands at all; the engine's
            // natural auto-mining picks the stand points. Parsed HERE, before
            // the build selection below, so the NaturalObservation build is
            // actually the one that runs (the earlier parse sat after the
            // selection and the flag was still false there — the SE natural
            // run silently played BasicZerglingRush).
            Settings.NaturalObservationMode = args.Any(a => string.Equals(a, "--naturaltest", StringComparison.OrdinalIgnoreCase));
            if (Settings.NaturalObservationMode)
            {
                Console.WriteLine("NATURALTEST ENABLED — zero worker mining commands; natural engine mining observed; production schedule only");
            }

            // --flip68build (owner spec 2026-11-16 19:06): the build class writes
            // every worker's instruction book (flip68 choreography + suicide
            // rows); the mining manager runs ONLY the book executor. Parsed
            // HERE, before the build selection, for the same reason as
            // --naturaltest above.
            Settings.Flip68BuildMode = args.Any(a => string.Equals(a, "--flip68build", StringComparison.OrdinalIgnoreCase));
            if (Settings.Flip68BuildMode)
            {
                Console.WriteLine("FLIP68BUILD ENABLED — build owns worker instruction books; mining manager executes books only");
            }
            // --flip68nw (owner spec 2026-11-18 09:45): selects the NW-spawn
            // copy; implies --flip68build.
            if (args.Any(a => string.Equals(a, "--flip68nw", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.Flip68NwBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("FLIP68NW ENABLED - MagannathaNwFlip68Build selected (implies flip68build)");
            }
            // --patternasplit (owner spec 2026-11-25 05:30): split-formation
            // Pattern A (SE) — the inside six walk straight to their nearest
            // mineral and speed-mine on the 6-S2 model; W3 is SA's second
            // miner after its W2 part; the yellow wing rotates (W10 bumps
            // W11 to YA then is BA's second miner, W11 is the YA first
            // miner). Implies --flip68build.
            if (args.Any(a => string.Equals(a, "--patternasplit", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternASplitBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNSPLIT ENABLED - MagannathaSePatternASplitBuild selected (implies flip68build)");
            }
            // --patterna / --patternanw / --patternjit / --patternjitnw (owner
            // spec 2026-11-19 04:27): the Pattern A / Pattern JIT copies of the
            // flip68 book. All four imply --flip68build (book-execution mode);
            // the NW variants select the NW subclasses.
            if (args.Any(a => string.Equals(a, "--patterna", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternABuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNA ENABLED - MagannathaSePatternABuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternanw", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternANwBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNANW ENABLED - MagannathaNwPatternABuild selected (implies flip68build)");
            }
            // --patternaburst (owner spec 2026-11-23 06:55): the Pattern A
            // burst-swap copy — role 3 swaps to the team B mineral after the
            // first cargo return, 12-Y3 builds the pool at bank 200, no
            // suicide. Implies --flip68build.
            if (args.Any(a => string.Equals(a, "--patternaburst", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternABurstBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNABURST ENABLED - MagannathaSePatternABurstBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternjit", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternJitBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNJIT ENABLED - MagannathaSePatternJitBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternjitnw", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternJitNwBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNJITNW ENABLED - MagannathaNwPatternJitBuild selected (implies flip68build)");
            }
            // --patternjitstay (owner spec 2026-11-27 11:08): copy of the f166
            // champion with all workers staying on their own start minerals.
            if (args.Any(a => string.Equals(a, "--patternjitstay", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternJitStayBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNJITSTAY ENABLED - MagannathaSePatternJitStayBuild selected (implies flip68build)");
            }
            // --s3burst=N (owner spec 2026-11-28 11:43): sweep the stay-f166
            // S3 burst move start frame (SA's first harvest ran 5 frames
            // behind the other A minerals under the computed f6).
            var s3BurstArg = args.FirstOrDefault(a => a.StartsWith("--s3burst=", StringComparison.OrdinalIgnoreCase));
            if (s3BurstArg != null
                && int.TryParse(s3BurstArg.Substring("--s3burst=".Length), out var parsedS3Burst)
                && parsedS3Burst >= 1
                && parsedS3Burst <= 30)
            {
                Settings.S3BurstMoveFrameOverride = parsedS3Burst;
                Console.WriteLine($"S3BURST ENABLED — S3 burst move start frame override {parsedS3Burst}");
            }
            // --s3walkba (owner spec 2026-11-28 12:05): try a mineral walk to
            // BA for the starting angle.
            if (args.Any(a => string.Equals(a, "--s3walkba", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.S3WalkToBa = true;
                Console.WriteLine("S3WALKBA ENABLED — S3 opening mineral walk targets BA");
            }
            // --s3smarttol=X (owner spec 2026-11-28 11:43 follow-up): fire
            // S3's SMART SA mid-approach instead of after the burst move's
            // decel (the residual ~5 frames behind the other A minerals).
            var s3SmartTolArg = args.FirstOrDefault(a => a.StartsWith("--s3smarttol=", StringComparison.OrdinalIgnoreCase));
            if (s3SmartTolArg != null
                && float.TryParse(s3SmartTolArg.Substring("--s3smarttol=".Length), out var parsedS3SmartTol)
                && parsedS3SmartTol >= 0.25f
                && parsedS3SmartTol <= 2.0f)
            {
                Settings.S3SmartArrivalTolerance = parsedS3SmartTol;
                Console.WriteLine($"S3SMARTTOL ENABLED — S3 SMART SA arrival tolerance {parsedS3SmartTol}");
            }
            if (args.Any(a => string.Equals(a, "--patternaretinside", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetInsideBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNARETINSIDE ENABLED - MagannathaSePatternARetInsideBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternalead2", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetLead2BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNALEAD2 ENABLED - MagannathaSePatternARetLead2Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternastand1", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetStand1BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNASTAND1 ENABLED - MagannathaSePatternARetStand1Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternastand2", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetStand2BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNASTAND2 ENABLED - MagannathaSePatternARetStand2Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternahalf1", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetHalf1BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHALF1 ENABLED - MagannathaSePatternARetHalf1Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternahalf2", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternARetHalf2BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHALF2 ENABLED - MagannathaSePatternARetHalf2Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvest", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestThruBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVEST ENABLED - MagannathaSePatternAHarvestThruBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestfar1", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestFar1BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTFAR1 ENABLED - MagannathaSePatternAHarvestFar1Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestfar2", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestFar2BuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTFAR2 ENABLED - MagannathaSePatternAHarvestFar2Build selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestaim", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestAimBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTAIM ENABLED - MagannathaSePatternAHarvestAimBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestclosest", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestClosestBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTCLOSEST ENABLED - MagannathaSePatternAHarvestClosestBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestwest", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestWestBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTWEST ENABLED - MagannathaSePatternAHarvestWestBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--patternaharvestwestsmart", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAHarvestWestSmartBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("PATTERNAHARVESTWESTSMART ENABLED - MagannathaSePatternAHarvestWestSmartBuild selected (implies flip68build)");
            }
            if (args.Any(a => string.Equals(a, "--stairstep", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.StairStepBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("STAIRSTEP ENABLED - MagannathaSeStairStepBuild selected (implies flip68build)");
            }
            // --blackrockswteal (owner spec 2026-11-30, "2027 Season 1 ladder
            // map rotation.MD"): the first Blackrock build — SW spawn, Teal
            // measurement test. Implies --flip68build (book-execution mode).
            if (args.Any(a => string.Equals(a, "--blackrockswteal", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL ENABLED - BlackrockSwTealBuild selected (implies flip68build)");
            }
            // --brsopening (owner spec 2026-12-12 02:05/02:19, the SIMPLE
            // BOOK): the opening build order as ONE frame-0 command list —
            // the 42-flag pile replaced by inline constants in the build
            // class. Implies --blackrockswteal (manager gates + canon role
            // labels) + --flip68build.
            if (args.Any(a => string.Equals(a, "--brsopening", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL OPENING ENABLED - BlackrockSwTealOpeningBuild selected (implies blackrockswteal + flip68build)");
            }
            // --brsdrone150 (owner spec 2026-12-12 14:56 — the T1-pool
            // variant was "way too early"): copy the T3 version + a SECOND
            // drone morph at the first frame >= f150 with bank >= 50. A NEW
            // build order class (BlackrockSwTealDrone150Build), not a flag
            // on the opening build. Implies --brsopening (its manager
            // gates/labels key on OpeningMode) + --blackrockswteal +
            // --flip68build.
            if (args.Any(a => string.Equals(a, "--brsdrone150", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealDrone150Mode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL DRONE150 ENABLED - BlackrockSwTealDrone150Build selected (implies brsopening + blackrockswteal + flip68build)");
            }
            // --brst1pastegg (owner spec 2026-12-12 "F2 thru 6 Check T1's
            // Position ... only when T1 is past the Egg center with it's
            // center Then issue a Move"): the champion opening with W3's
            // fixed f3 MOVE replaced by the dynamic past-egg move. A NEW
            // build order class (BlackrockSwTealT1PastEggBuild), not a flag
            // on the opening build. Implies --brsopening (its manager
            // gates/labels key on OpeningMode) + --blackrockswteal +
            // --flip68build.
            if (args.Any(a => string.Equals(a, "--brst1pastegg", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealT1PastEggMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL T1PASTEGG ENABLED - BlackrockSwTealT1PastEggBuild selected (implies brsopening + blackrockswteal + flip68build)");
            }
            // --brspooldrone (owner spec 2026-12-12 17:54 "give me a second
            // egg at 50 after the pool starts"): the T1PastEgg variant + a
            // second drone morph the first frame the Spawning Pool is
            // observed with bank >= 50. A NEW build order class
            // (BlackrockSwTealT1PastEggPoolDroneBuild), not a flag on the
            // old one. Implies --brst1pastegg + --brsopening +
            // --blackrockswteal + --flip68build.
            if (args.Any(a => string.Equals(a, "--brspooldrone", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPoolDroneMode = true;
                Settings.BlackrockSwTealT1PastEggMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL POOLDRONE ENABLED - BlackrockSwTealT1PastEggPoolDroneBuild selected (implies brst1pastegg + brsopening + blackrockswteal + flip68build)");
            }
            // --brsopenings3mh (owner specs 2026-12-11 10:23/10:41/11:13/
            // 13:02, ported 2026-12-12 21:24 "build it"): the champion
            // opening + S3 builds the Macro Hatchery — once the pool is
            // observed and the bank re-armed to >= 170, S3's next SA
            // pickup edge takes the MH run book (carry move to hatch+
            // 8E/1.5N -> return +33 -> exit -> thru past the site +55 ->
            // run-in MOVE -> 300 bank -> queued BUILD_HATCHERY at the
            // verified snap) + the pool-start second drone (owner 13:02).
            // A NEW build order class (BlackrockSwTealOpeningS3MhBuild), not
            // a flag on the old one. Implies --brsopening +
            // --blackrockswteal + --flip68build.
            if (args.Any(a => string.Equals(a, "--brsopenings3mh", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealOpeningS3MhMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL OPENING S3 MH ENABLED - BlackrockSwTealOpeningS3MhBuild selected (implies brsopening + blackrockswteal + flip68build)");
            }
            // --brsworker1083 (owner spec 2026-12-13 16:28 "around frame
            // 1083 at 50 bank add a worker, morph a new egg" — owner
            // screenshot: f1083, bank 50, supply 12/14): the S3 MH build
            // verbatim + one more drone morph at the first frame >= f1083
            // with bank >= 50. A NEW build order class
            // (BlackrockSwTealOpeningS3MhWorker1083Build), not a flag on
            // the old one. Implies --brsopenings3mh + --brsopening +
            // --blackrockswteal + --flip68build.
            if (args.Any(a => string.Equals(a, "--brsworker1083", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealOpeningS3MhWorker1083Mode = true;
                Settings.BlackrockSwTealOpeningS3MhMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL OPENING S3 MH WORKER 1083 ENABLED - BlackrockSwTealOpeningS3MhWorker1083Build selected (implies brsopenings3mh + brsopening + blackrockswteal + flip68build)");
            }
            // --brsopenings3mhsteady (owner law 2026-12-13 18:01 "Once the
            // Hatchery Starts the book end"): the Worker1083 build verbatim
            // + the MH-start steady-state rebook — the frame a self
            // ZERG_HATCHERY with BuildProgress < 1 is observed (the Macro
            // Hatchery morphing), every remaining worker's opening book is
            // REPLACED by its steady-state speed-mining book (the pounce +
            // the exact champion loop for its seat) so no worker ever sits
            // under default engine control after the opening book ends.
            // A NEW build order class (BlackrockSwTealOpeningS3MhSteadyBuild),
            // not a flag on the old one. Implies --brsworker1083 +
            // --brsopenings3mh + --brsopening + --blackrockswteal +
            // --flip68build.
            if (args.Any(a => string.Equals(a, "--brsopenings3mhsteady", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealOpeningS3MhSteadyMode = true;
                Settings.BlackrockSwTealOpeningS3MhWorker1083Mode = true;
                Settings.BlackrockSwTealOpeningS3MhMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL OPENING S3 MH STEADY ENABLED - BlackrockSwTealOpeningS3MhSteadyBuild selected (implies brsworker1083 + brsopenings3mh + brsopening + blackrockswteal + flip68build)");
            }
            // --brsopenings3mhsteadyovl (owner spec 2026-12-15 16:38 "at 100
            // bank, around f1286 morph an overlord"): the S3MhSteady build
            // verbatim + one overlord morph — TRAIN_OVERLORD at the first
            // frame >= f1286 with bank >= 100 and a live larva, one-shot.
            // A NEW build order class (BlackrockSwTealOpeningS3MhSteadyOvlBuild),
            // not a flag on the old one. Implies --brsopenings3mhsteady +
            // --brsworker1083 + --brsopenings3mh + --brsopening +
            // --blackrockswteal + --flip68build.
            if (args.Any(a => string.Equals(a, "--brsopenings3mhsteadyovl", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealOpeningS3MhSteadyOvlMode = true;
                Settings.BlackrockSwTealOpeningS3MhSteadyMode = true;
                Settings.BlackrockSwTealOpeningS3MhWorker1083Mode = true;
                Settings.BlackrockSwTealOpeningS3MhMode = true;
                Settings.BlackrockSwTealOpeningMode = true;
                Settings.BlackrockSwTealBuildMode = true;
                Settings.Flip68BuildMode = true;
                Console.WriteLine("BLACKROCKSWTEAL OPENING S3 MH STEADY OVL ENABLED - BlackrockSwTealOpeningS3MhSteadyOvlBuild selected (implies brsopenings3mhsteady + brsworker1083 + brsopenings3mh + brsopening + blackrockswteal + flip68build)");
            }
            // mineral-walk mineral (SA/SB/BB/BA/YB/YA) against T2's hatchery
            // hug at 2u east of H1. TA added 2026-12-03 19:06 (owner report:
            // after the re-role, T1=W3 must arrive TA at f15 like the T3
            // champion opener — walk straight at TA, move-thru f3).
            var brsWalkArg = args.FirstOrDefault(a => a.StartsWith("--brswalk=", StringComparison.OrdinalIgnoreCase));
            if (brsWalkArg != null)
            {
                var walkLabel = brsWalkArg.Substring("--brswalk=".Length).Trim().ToUpperInvariant();
                if (walkLabel == "SA" || walkLabel == "SB" || walkLabel == "BB" || walkLabel == "BA" || walkLabel == "YB" || walkLabel == "YA" || walkLabel == "TA")
                {
                    Settings.BlackrockSwTealWalkMineral = walkLabel;
                    Console.WriteLine($"BRSWALK ENABLED — T1 mineral walk targets {walkLabel}");
                }
            }
            // --brsmove=N (owner spec 2026-11-30 15:56): sweep the frame T1
            // breaks off its walk to MOVE to TA x,y — hunting the full burst
            // kick off T2's static hatchery hug.
            var brsMoveArg = args.FirstOrDefault(a => a.StartsWith("--brsmove=", StringComparison.OrdinalIgnoreCase));
            if (brsMoveArg != null && int.TryParse(brsMoveArg.Substring("--brsmove=".Length), out var brsMoveFrame) && brsMoveFrame >= 0)
            {
                Settings.BlackrockSwTealT1TaMoveFrame = brsMoveFrame;
                Console.WriteLine($"BRSMOVE ENABLED — T1 TA-move frame {brsMoveFrame}");
            }
            // --brst2=N (owner spec 2026-11-30 15:56; seat corrected 18:58 —
            // the corridor worker is T2 = W1): sweep the frame T2 (W1)
            // leaves the T3 hug stack to MOVE to the TB-SA midpoint corridor.
            var brsT2Arg = args.FirstOrDefault(a => a.StartsWith("--brst2=", StringComparison.OrdinalIgnoreCase));
            if (brsT2Arg != null && int.TryParse(brsT2Arg.Substring("--brst2=".Length), out var brsT2Frame) && brsT2Frame >= 0)
            {
                Settings.BlackrockSwTealT2MoveFrame = brsT2Frame;
                Console.WriteLine($"BRST2 ENABLED — T2 TB-SA midpoint move frame {brsT2Frame}");
            }
            // --brst2walk=LABEL (owner spec 2026-12-04 17:00 "Change the
            // Mineral Walk of T2 to BB"): T2's f0 mineral-walk target.
            var brsT2WalkArg = args.FirstOrDefault(a => a.StartsWith("--brst2walk=", StringComparison.OrdinalIgnoreCase));
            if (brsT2WalkArg != null)
            {
                Settings.BlackrockSwTealT2WalkMineral = brsT2WalkArg.Substring("--brst2walk=".Length).Trim().ToUpperInvariant();
                Console.WriteLine($"BRST2WALK ENABLED — T2 f0 mineral walk to {Settings.BlackrockSwTealT2WalkMineral}");
            }
            // --brst2burst=N (owner spec 2026-12-04 17:00 "The Egg Burst to TB
            // on frame 9"): frame-N collision MOVE to TB center off the 13-T4
            // egg replaces the corridor move.
            var brsT2BurstArg = args.FirstOrDefault(a => a.StartsWith("--brst2burst=", StringComparison.OrdinalIgnoreCase));
            if (brsT2BurstArg != null && int.TryParse(brsT2BurstArg.Substring("--brst2burst=".Length), out var brsT2BurstFrame) && brsT2BurstFrame >= 0)
            {
                Settings.BlackrockSwTealT2BurstFrame = brsT2BurstFrame;
                Console.WriteLine($"BRST2BURST ENABLED — T2 egg-burst MOVE to TB at f{brsT2BurstFrame}");
            }
            // --brst2t=T (owner spec 2026-11-30 19:21): slide T2's corridor
            // target from the TB-SA midpoint (0) toward TA's center (1).
            var brsT2TArg = args.FirstOrDefault(a => a.StartsWith("--brst2t=", StringComparison.OrdinalIgnoreCase));
            if (brsT2TArg != null && double.TryParse(brsT2TArg.Substring("--brst2t=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsT2T) && brsT2T >= 0)
            {
                Settings.BlackrockSwTealT2CorridorT = brsT2T;
                Console.WriteLine($"BRST2T ENABLED — T2 corridor slide toward TA {brsT2T}");
            }
            // --brstbstand=R / --brstbang=DEG / --brstbsmart=N /
            // --brstbthru=D / --brstbthruframe=N (owner spec 2026-11-30
            // 19:46): TB harvest stand radius+angle, smart-activation
            // frame, and move-thru probe depth+frame for W1's TB legs.
            var brsTbStandArg = args.FirstOrDefault(a => a.StartsWith("--brstbstand=", StringComparison.OrdinalIgnoreCase));
            if (brsTbStandArg != null && double.TryParse(brsTbStandArg.Substring("--brstbstand=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbStand) && brsTbStand >= 0)
            {
                Settings.BlackrockSwTealTbStandRadius = brsTbStand;
                Console.WriteLine($"BRSTBSTAND ENABLED — TB stand radius {brsTbStand}");
            }
            var brsTbAngArg = args.FirstOrDefault(a => a.StartsWith("--brstbang=", StringComparison.OrdinalIgnoreCase));
            if (brsTbAngArg != null && int.TryParse(brsTbAngArg.Substring("--brstbang=".Length), out var brsTbAng))
            {
                Settings.BlackrockSwTealTbStandDeg = brsTbAng;
                Console.WriteLine($"BRSTBANG ENABLED — TB stand angle {brsTbAng}deg");
            }
            var brsTbSmartArg = args.FirstOrDefault(a => a.StartsWith("--brstbsmart=", StringComparison.OrdinalIgnoreCase));
            if (brsTbSmartArg != null && int.TryParse(brsTbSmartArg.Substring("--brstbsmart=".Length), out var brsTbSmart) && brsTbSmart >= 0)
            {
                Settings.BlackrockSwTealTbSmartFrame = brsTbSmart;
                Console.WriteLine($"BRSTBSMART ENABLED — TB smart activation frame {brsTbSmart}");
            }
            // --brstbsmart2=N / --brstasmart=N / --brstasmart2=N (owner
            // report 2026-12-01 08:11): cycle-2 smart re-issue (TB) and
            // T1 TA speed-mining smart rows.
            var brsTbSmart2Arg = args.FirstOrDefault(a => a.StartsWith("--brstbsmart2=", StringComparison.OrdinalIgnoreCase));
            if (brsTbSmart2Arg != null && int.TryParse(brsTbSmart2Arg.Substring("--brstbsmart2=".Length), out var brsTbSmart2) && brsTbSmart2 >= 0)
            {
                Settings.BlackrockSwTealTbSmart2Frame = brsTbSmart2;
                Console.WriteLine($"BRSTBSMART2 ENABLED — TB smart re-issue frame {brsTbSmart2}");
            }
            var brsTaSmartArg = args.FirstOrDefault(a => a.StartsWith("--brstasmart=", StringComparison.OrdinalIgnoreCase));
            if (brsTaSmartArg != null && int.TryParse(brsTaSmartArg.Substring("--brstasmart=".Length), out var brsTaSmart) && brsTaSmart >= 0)
            {
                Settings.BlackrockSwTealTaSmartFrame = brsTaSmart;
                Console.WriteLine($"BRSTASMART ENABLED — TA smart activation frame {brsTaSmart}");
            }
            var brsTaSmart2Arg = args.FirstOrDefault(a => a.StartsWith("--brstasmart2=", StringComparison.OrdinalIgnoreCase));
            if (brsTaSmart2Arg != null && int.TryParse(brsTaSmart2Arg.Substring("--brstasmart2=".Length), out var brsTaSmart2) && brsTaSmart2 >= 0)
            {
                Settings.BlackrockSwTealTaSmart2Frame = brsTaSmart2;
                Console.WriteLine($"BRSTASMART2 ENABLED — TA smart re-issue frame {brsTaSmart2}");
            }
            // --brstasmartflip=N (owner spec 2026-12-01 12:45): return-MOVE
            // at T1's flip frame in TA speed-mining mode.
            var brsTaSmartFlipArg = args.FirstOrDefault(a => a.StartsWith("--brstasmartflip=", StringComparison.OrdinalIgnoreCase));
            if (brsTaSmartFlipArg != null && int.TryParse(brsTaSmartFlipArg.Substring("--brstasmartflip=".Length), out var brsTaSmartFlip) && brsTaSmartFlip >= 0)
            {
                Settings.BlackrockSwTealTaSmartFlipFrame = brsTaSmartFlip;
                Console.WriteLine($"BRSTASMARTFLIP ENABLED — TA flip return-MOVE frame {brsTaSmartFlip}");
            }
            // --brstasmartreturn=N: return-cargo after the flip Move.
            var brsTaSmartReturnArg = args.FirstOrDefault(a => a.StartsWith("--brstasmartreturn=", StringComparison.OrdinalIgnoreCase));
            if (brsTaSmartReturnArg != null && int.TryParse(brsTaSmartReturnArg.Substring("--brstasmartreturn=".Length), out var brsTaSmartReturn) && brsTaSmartReturn >= 0)
            {
                Settings.BlackrockSwTealTaSmartReturnFrame = brsTaSmartReturn;
                Console.WriteLine($"BRSTASMARTRETURN ENABLED — TA smart return frame {brsTaSmartReturn}");
            }
            // --brsretdist=D / --brstbsmartflip=N (owner spec 2026-12-01
            // 13:02): distance-triggered smart return (both miners) and
            // T2's flip return-MOVE frame.
            var brsRetDistArg = args.FirstOrDefault(a => a.StartsWith("--brsretdist=", StringComparison.OrdinalIgnoreCase));
            if (brsRetDistArg != null && double.TryParse(brsRetDistArg.Substring("--brsretdist=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsRetDist) && brsRetDist > 0)
            {
                Settings.BlackrockSwTealReturnDist = brsRetDist;
                Console.WriteLine($"BRSRETDIST ENABLED — distance-triggered smart return at {brsRetDist}u");
            }
            var brsTbSmartFlipArg = args.FirstOrDefault(a => a.StartsWith("--brstbsmartflip=", StringComparison.OrdinalIgnoreCase));
            if (brsTbSmartFlipArg != null && int.TryParse(brsTbSmartFlipArg.Substring("--brstbsmartflip=".Length), out var brsTbSmartFlip) && brsTbSmartFlip >= 0)
            {
                Settings.BlackrockSwTealTbSmartFlipFrame = brsTbSmartFlip;
                Console.WriteLine($"BRSTBSMARTFLIP ENABLED — TB flip return-MOVE frame {brsTbSmartFlip}");
            }
            // --brstbchain (owner spec 2026-12-01 13:02): queued move-thru +
            // re-gather chain behind the distance Return.
            if (args.Any(a => string.Equals(a, "--brstbchain", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealTbChain = true;
                Console.WriteLine("BRSTBCHAIN ENABLED — queued TB move-thru + re-gather behind the return");
            }
            // --brstachain / --brstachaindepth=D (owner spec 2026-12-01
            // 13:24 "now we work on the gather leg ... a move thru to the
            // mineral and a Smart Harvest"): the same queued chain behind
            // T1's TA distance Return.
            if (args.Any(a => string.Equals(a, "--brstachain", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealTaChain = true;
                Console.WriteLine("BRSTACHAIN ENABLED — queued TA move-thru + re-gather behind the return");
            }
            var brsTaChainDepthArg = args.FirstOrDefault(a => a.StartsWith("--brstachaindepth=", StringComparison.OrdinalIgnoreCase));
            if (brsTaChainDepthArg != null && double.TryParse(brsTaChainDepthArg.Substring("--brstachaindepth=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTaChainDepth) && brsTaChainDepth > 0)
            {
                Settings.BlackrockSwTealTaThruChainDepth = brsTaChainDepth;
                Console.WriteLine($"BRSTACHAINDEPTH ENABLED — TA chain move-thru depth {brsTaChainDepth}");
            }
            // --brstbchaindepth=D (2026-12-01 13:24 sweep): TB chain depth
            // override, same law as the TA depth knob.
            var brsTbChainDepthArg = args.FirstOrDefault(a => a.StartsWith("--brstbchaindepth=", StringComparison.OrdinalIgnoreCase));
            if (brsTbChainDepthArg != null && double.TryParse(brsTbChainDepthArg.Substring("--brstbchaindepth=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbChainDepth) && brsTbChainDepth > 0)
            {
                Settings.BlackrockSwTealTbThruChainDepth = brsTbChainDepth;
                Console.WriteLine($"BRSTBCHAINDEPTH ENABLED — TB chain move-thru depth {brsTbChainDepth}");
            }
            // --brstbface=DEG / --brstaface=DEG / --brsfacehf=N /
            // --brsfacedist=U (owner spec 2026-12-01 13:48): queued facing
            // commands around the flip and the cargo return — "TB miner to
            // face East ... a TA miner would face West".
            var brsTbFaceArg = args.FirstOrDefault(a => a.StartsWith("--brstbface=", StringComparison.OrdinalIgnoreCase));
            if (brsTbFaceArg != null && int.TryParse(brsTbFaceArg.Substring("--brstbface=".Length), out var brsTbFace) && brsTbFace >= 0)
            {
                Settings.BlackrockSwTealTbFaceDeg = brsTbFace;
                Console.WriteLine($"BRSTBFACE ENABLED — TB queued facing {brsTbFace}deg");
            }
            var brsTaFaceArg = args.FirstOrDefault(a => a.StartsWith("--brstaface=", StringComparison.OrdinalIgnoreCase));
            if (brsTaFaceArg != null && int.TryParse(brsTaFaceArg.Substring("--brstaface=".Length), out var brsTaFace) && brsTaFace >= 0)
            {
                Settings.BlackrockSwTealTaFaceDeg = brsTaFace;
                Console.WriteLine($"BRSTAFACE ENABLED — TA queued facing {brsTaFace}deg");
            }
            var brsFaceHfArg = args.FirstOrDefault(a => a.StartsWith("--brsfacehf=", StringComparison.OrdinalIgnoreCase));
            if (brsFaceHfArg != null && int.TryParse(brsFaceHfArg.Substring("--brsfacehf=".Length), out var brsFaceHf) && brsFaceHf > 0)
            {
                Settings.BlackrockSwTealFaceHarvestFrames = brsFaceHf;
                Console.WriteLine($"BRSFACEHF ENABLED — face queued at {brsFaceHf} harvest frames");
            }
            var brsFaceDistArg = args.FirstOrDefault(a => a.StartsWith("--brsfacedist=", StringComparison.OrdinalIgnoreCase));
            if (brsFaceDistArg != null && double.TryParse(brsFaceDistArg.Substring("--brsfacedist=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsFaceDist) && brsFaceDist > 0)
            {
                Settings.BlackrockSwTealFaceDist = brsFaceDist;
                Console.WriteLine($"BRSFACEDIST ENABLED — face move distance {brsFaceDist}u");
            }
            // --brsnodecel / --brsgatetol=U (owner law 2026-12-01 14:23):
            // "every leg that has a move by the worker must be a move that
            // defeats deceleration".
            if (args.Any(a => string.Equals(a, "--brsnodecel", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealNoDecel = true;
                Console.WriteLine("BRSNODECEL ENABLED — through-moves + distance-gated gathers on the corridor and chain legs");
            }
            var brsGateTolArg = args.FirstOrDefault(a => a.StartsWith("--brsgatetol=", StringComparison.OrdinalIgnoreCase));
            if (brsGateTolArg != null && double.TryParse(brsGateTolArg.Substring("--brsgatetol=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsGateTol) && brsGateTol > 0)
            {
                Settings.BlackrockSwTealGatherGateTol = brsGateTol;
                Console.WriteLine($"BRSGATETOL ENABLED — gather distance-gate tolerance {brsGateTol}u");
            }
            // --brst1walkgate=D (owner spec 2026-12-07 16:37 "T1 needs to
            // mineral Walk thru T3 to avoid collision"): T1's loop gather
            // gate tolerance — the SMART fires farther out so T1 walks
            // (collision-free) through T3's solid pin instead of grinding
            // into it on the solid chain move.
            var brsT1WalkGateArg = args.FirstOrDefault(a => a.StartsWith("--brst1walkgate=", StringComparison.OrdinalIgnoreCase));
            if (brsT1WalkGateArg != null && double.TryParse(brsT1WalkGateArg.Substring("--brst1walkgate=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsT1WalkGate) && brsT1WalkGate > 0)
            {
                Settings.BlackrockSwTealT1WalkGate = brsT1WalkGate;
                Console.WriteLine($"BRST1WALKGATE ENABLED — T1 loop gather gate tolerance {brsT1WalkGate}u (walk through the pin)");
            }
            // --brsloop (owner spec 2026-12-01 15:00): the one-shot book is
            // consumed after cycle 1, so later flips got no flip move. Loop the
            // steady cycle so every flip gets the flip move + nodecel return +
            // chain + gather legs. Miners no longer need the suicide/attack
            // rows; W3 + the park squad still end the game at f762.
            if (args.Any(a => string.Equals(a, "--brsloop", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealLoop = true;
                Console.WriteLine("BRSLOOP ENABLED — steady cycle loops via Jump so every flip gets the flip move");
            }
            // --brst2rotate (owner spec 2026-12-07 20:17): T2's TB loop runs two
            // cycles then rotates in one mineral to SA (see Settings).
            // --brsrotate (owner spec 2026-12-07 22:02 "please complete"):
            // the labeltest seat's S3/B1/Y2 rotation tails (see Settings).
            if (args.Any(a => string.Equals(a, "--brsrotate", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealRotate = true;
                Console.WriteLine("BRSROTATE ENABLED - S3 SA->SB, B1 BA->BB, Y2 YB->BA rotation tails");
            }
            if (args.Any(a => string.Equals(a, "--brst2rotate", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealT2Rotate = true;
                Console.WriteLine("BRST2ROTATE ENABLED — T2 exits TB after two cycles and rotates to SA");
            }
            // --brst3 (owner spec 2026-12-01 16:58 "Bring in T3"): T3 partners
            // T1 on TA — hug f0 (bursts untouched), f17 move onto TA, park on
            // the rim, hf43 mineral walk in just before T1's flip, then T1's
            // steady loop.
            if (args.Any(a => string.Equals(a, "--brst3", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealT3 = true;
                Console.WriteLine("BRST3 ENABLED — T3 partners T1 on TA: f17 position, hf43 entry, shared steady loop");
            }
            // --brst3move=N (owner measurement 2026-12-01, brs_t3_1): override
            // T3's f17 move-onto-TA frame.
            var brsT3MoveArg = args.FirstOrDefault(a => a.StartsWith("--brst3move=", StringComparison.OrdinalIgnoreCase));
            if (brsT3MoveArg != null && int.TryParse(brsT3MoveArg.Substring("--brst3move=".Length), out var brsT3Move) && brsT3Move >= 0)
            {
                Settings.BlackrockSwTealT3MoveFrame = brsT3Move;
                Console.WriteLine($"BRST3MOVE ENABLED — T3 move-onto-TA frame {brsT3Move}");
            }
            // --brspool (owner spec 2026-12-01 18:49): Spawning Pool telemetry
            // exercise — T1 bursts off T3's TA pin at the cycle-2 flip and runs
            // the pool leg (burst move-thru past the hatchery -> distance Smart
            // Return -> move-thru 0.528 past the pool -> snap move); T3 hugs TA
            // parked, then takes TA over on T1's loop legs.
            if (args.Any(a => string.Equals(a, "--brspool", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool = true;
                Console.WriteLine("BRSPOOL ENABLED — T1 cycle-2 pool-run telemetry, T3 pins TA for the burst");
            }
            // --brspoolclear=U: burst-target clearance past the hatchery box
            // exit on the hatchery->pool line.
            var brsPoolClearArg = args.FirstOrDefault(a => a.StartsWith("--brspoolclear=", StringComparison.OrdinalIgnoreCase));
            if (brsPoolClearArg != null && double.TryParse(brsPoolClearArg.Substring("--brspoolclear=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsPoolClear) && brsPoolClear >= 0)
            {
                Settings.BlackrockSwTealPoolClear = brsPoolClear;
                Console.WriteLine($"BRSPOOLCLEAR ENABLED — burst target {brsPoolClear}u past the hatchery exit");
            }
            // --brspoolretd=D: distance from the literal pool-side rim gate G
            // at which the pool-run Smart Return fires ("the very next frame").
            var brsPoolRetdArg = args.FirstOrDefault(a => a.StartsWith("--brspoolretd=", StringComparison.OrdinalIgnoreCase));
            if (brsPoolRetdArg != null && double.TryParse(brsPoolRetdArg.Substring("--brspoolretd=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsPoolRetd) && brsPoolRetd >= 0)
            {
                Settings.BlackrockSwTealPoolReturnDist = brsPoolRetd;
                Console.WriteLine($"BRSPOOLRETD ENABLED — pool-run smart return fires within {brsPoolRetd}u of the rim gate");
            }
            // --brst3gatherdelay=N: frames after T1's flip releases the pin
            // gate before T3's gather fires (burst body must clear first).
            var brsT3GatherDelayArg = args.FirstOrDefault(a => a.StartsWith("--brst3gatherdelay=", StringComparison.OrdinalIgnoreCase));
            if (brsT3GatherDelayArg != null && int.TryParse(brsT3GatherDelayArg.Substring("--brst3gatherdelay=".Length), out var brsT3GatherDelay) && brsT3GatherDelay >= 0)
            {
                Settings.BlackrockSwTealT3GatherDelay = brsT3GatherDelay;
                Console.WriteLine($"BRST3GATHERDELAY ENABLED — T3 re-gather {brsT3GatherDelay}f after T1's flip releases the pin");
            }
            // --brspool3 (owner spec 2026-12-02 04:36): the --brspool pool
            // run with the roles swapped — T3 builds the pool, T1 pins.
            if (args.Any(a => string.Equals(a, "--brspool3", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPoolT3 = true;
                Console.WriteLine("BRSPOOL3 ENABLED — T3 cycle-2 pool-run telemetry, T1 pins TA for the burst");
            }
            // --brst3pooldelay=N: frames after T3's cycle-1 return fires
            // before its cycle-2 swing chain fires (the flip must land after
            // T1's pin parks).
            var brsT3PoolDelayArg = args.FirstOrDefault(a => a.StartsWith("--brst3pooldelay=", StringComparison.OrdinalIgnoreCase));
            if (brsT3PoolDelayArg != null && int.TryParse(brsT3PoolDelayArg.Substring("--brst3pooldelay=".Length), out var brsT3PoolDelay) && brsT3PoolDelay >= 0)
            {
                Settings.BlackrockSwTealPoolT3ChainDelay = brsT3PoolDelay;
                Console.WriteLine($"BRST3POOLDELAY ENABLED — T3 swing chain {brsT3PoolDelay}f after its cycle-1 return");
            }
            // --brspool3pingather=N: frames after T1's pin-release hf43 wait
            // passes before T1's re-gather fires — must land AFTER the burst
            // kick window (a harvest-state pin body is collision-free).
            var brsPool3PinGatherArg = args.FirstOrDefault(a => a.StartsWith("--brspool3pingather=", StringComparison.OrdinalIgnoreCase));
            if (brsPool3PinGatherArg != null && int.TryParse(brsPool3PinGatherArg.Substring("--brspool3pingather=".Length), out var brsPool3PinGather) && brsPool3PinGather >= 0)
            {
                Settings.BlackrockSwTealPoolT3PinGatherDelay = brsPool3PinGather;
                Console.WriteLine($"BRSPOOL3PINGATHER ENABLED — T1 pin re-gather {brsPool3PinGather}f after the release wait");
            }
            // --brspool340 (owner spec 2026-12-02 10:57): the pool ladder's
            // next rung — T1 builds at its third flip, T3 pins with cargo.
            if (args.Any(a => string.Equals(a, "--brspool340", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool340 = true;
                Console.WriteLine("BRSPOOL340 ENABLED — T1 third-flip pool run, T3 pins TA with cargo");
            }
            // --brspool340pinret=N: frames after T1's set-3 hf43 before T3's
            // return-cargo fires (must land after the kick window).
            var brsPool340PinRetArg = args.FirstOrDefault(a => a.StartsWith("--brspool340pinret=", StringComparison.OrdinalIgnoreCase));
            if (brsPool340PinRetArg != null && int.TryParse(brsPool340PinRetArg.Substring("--brspool340pinret=".Length), out var brsPool340PinRet) && brsPool340PinRet >= 0)
            {
                Settings.BlackrockSwTealPool340PinReturnDelay = brsPool340PinRet;
                Console.WriteLine($"BRSPOOL340PINRET ENABLED — T3 pin return {brsPool340PinRet}f after the release");
            }
            // --brspool388 (owner spec 2026-12-08 07:19 "Change the Pool
            // Builder to T3 and miner one more Mineral"): T3 builds at its
            // third flip, T1 walks the empty pin.
            if (args.Any(a => string.Equals(a, "--brspool388", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool388 = true;
                Console.WriteLine("BRSPOOL388 ENABLED — T3 third-flip pool run, T1 pins TA empty");
            }
            var brsPool388FloorArg = args.FirstOrDefault(a => a.StartsWith("--brspool388holdfloor=", StringComparison.OrdinalIgnoreCase));
            if (brsPool388FloorArg != null && int.TryParse(brsPool388FloorArg.Substring("--brspool388holdfloor=".Length), out var brsPool388Floor) && brsPool388Floor >= 0)
            {
                Settings.BlackrockSwTealPool388HoldFloor = brsPool388Floor;
                Console.WriteLine($"BRSPOOL388HOLDFLOOR ENABLED — T1 pin hold floor f{brsPool388Floor}");
            }
            var brsPool388PinGatherArg = args.FirstOrDefault(a => a.StartsWith("--brspool388pingather=", StringComparison.OrdinalIgnoreCase));
            if (brsPool388PinGatherArg != null && int.TryParse(brsPool388PinGatherArg.Substring("--brspool388pingather=".Length), out var brsPool388PinGather) && brsPool388PinGather >= 0)
            {
                Settings.BlackrockSwTealPool388PinGatherDelay = brsPool388PinGather;
                Console.WriteLine($"BRSPOOL388PINGATHER ENABLED — T1 pin re-gather {brsPool388PinGather}f after the hold");
            }
            var brsPool388PinDepthArg = args.FirstOrDefault(a => a.StartsWith("--brspool388pindepth=", StringComparison.OrdinalIgnoreCase));
            if (brsPool388PinDepthArg != null && float.TryParse(brsPool388PinDepthArg.Substring("--brspool388pindepth=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsPool388PinDepth) && brsPool388PinDepth > 0)
            {
                Settings.BlackrockSwTealPool388PinDepth = brsPool388PinDepth;
                Console.WriteLine($"BRSPOOL388PINDEPTH ENABLED — T1 pin stand depth {brsPool388PinDepth}u from TA center on the burst line");
            }
            if (args.Any(a => string.Equals(a, "--brspool388pinearly", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool388PinEarly = true;
                Console.WriteLine("BRSPOOL388PINEARLY ENABLED — T1 skips set 3, parks the empty pin before T3's flip");
            }
            if (args.Any(a => string.Equals(a, "--brs13t4keep", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13T4Keep = true;
                Console.WriteLine("BRS13T4KEEP ENABLED — the f0 egg is kept (no cancel), hatches into the pre-pool 13-T4");
            }
            if (args.Any(a => string.Equals(a, "--brspool388t1build", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool388T1Build = true;
                Console.WriteLine("BRSPOOL388T1BUILD ENABLED — T1 builds the pool at its flip 4, T3 mines set 4 then loops");
            }
            if (args.Any(a => string.Equals(a, "--brspool388t3late", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool388T3Late = true;
                Console.WriteLine("BRSPOOL388T3LATE ENABLED — T3 builds the pool at its flip 4 (one set later), T1 loops TA");
            }
            if (args.Any(a => string.Equals(a, "--brsstaydronefirst", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealStayDroneFirst = true;
                Console.WriteLine("BRSSTAYDRONEFIRST ENABLED — post-pool ladder: drone at 50, overlord at 100, drone at next 50");
            }
            if (args.Any(a => string.Equals(a, "--brst4gas", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealT4Gas = true;
                Console.WriteLine("BRST4GAS ENABLED — the drone-first drone mines TB once then builds a plain extractor on VB");
            }
            if (args.Any(a => string.Equals(a, "--brsmhprobe", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.MacroHatcherySiteProbe = true;
                Console.WriteLine("BRSMHPROBE ENABLED — the macro-hatchery build row probes .5-grid cells nearest-first around the raw owner point until the game accepts one");
            }
            if (args.Any(a => string.Equals(a, "--brsmh12", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealMh12 = true;
                Console.WriteLine("BRSMH12 ENABLED — Pool13-MH12: no post-pool overlord/drones; the first TA miner past the bank gate runs the pool-builder legs at the macro hatchery site");
            }
            var brsMh12BankArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12bank=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12BankArg != null && int.TryParse(brsMh12BankArg.Substring("--brsmh12bank=".Length), out var brsMh12Bank) && brsMh12Bank >= 0)
            {
                Settings.BlackrockSwTealMh12Bank = brsMh12Bank;
                Console.WriteLine($"BRSMH12BANK ENABLED — macro hatchery builder departs once bank reaches {brsMh12Bank}");
            }
            var brsMh12BuildBankArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12buildbank=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12BuildBankArg != null && int.TryParse(brsMh12BuildBankArg.Substring("--brsmh12buildbank=".Length), out var brsMh12BuildBank) && brsMh12BuildBank > 0)
            {
                Settings.BlackrockSwTealMh12BuildBank = brsMh12BuildBank;
                Console.WriteLine($"BRSMH12BUILDBANK ENABLED — macro hatchery build fires once bank reaches {brsMh12BuildBank} at the site");
            }
            var brsMh12ThruDepthArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12thrudepth=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12ThruDepthArg != null && float.TryParse(brsMh12ThruDepthArg.Substring("--brsmh12thrudepth=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12ThruDepth) && brsMh12ThruDepth > 0)
            {
                Settings.BlackrockSwTealMh12ThruDepth = brsMh12ThruDepth;
                Console.WriteLine($"BRSMH12THRUDEPTH ENABLED — macro hatchery move-thru point {brsMh12ThruDepth}u past the site");
            }
            if (args.Any(a => string.Equals(a, "--brsmh12past", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealMh12Past = true;
                Console.WriteLine("BRSMH12PAST ENABLED — the run terminates at the deep thru; a per-frame driver fires MOVE one frame before the site pass, then the chained BUILD");
            }
            if (args.Any(a => string.Equals(a, "--brss2ta", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealS2Ta = true;
                Console.WriteLine("BRSS2TA ENABLED — S2 replaces the departed Teal builder (M42-walk return leg, mineral-walk harvest leg to TA); post-MH drone@50 -> overlord@100 -> drones until pool -> zerglings");
            }
            if (args.Any(a => string.Equals(a, "--brsmh12b1", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealMh12B1 = true;
                Console.WriteLine("BRSMH12B1 ENABLED — B1 macro-hatchery builder champion test (5u-north tangent, apex return, 6N/3W exit, move-thru; past driver snaps)");
            }
            var brsMh12B1FromArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1from=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1FromArg != null && int.TryParse(brsMh12B1FromArg.Substring("--brsmh12b1from=".Length), out var brsMh12B1From) && brsMh12B1From >= 0)
            {
                Settings.BlackrockSwTealMh12B1From = brsMh12B1From;
                Console.WriteLine($"BRSMH12B1FROM ENABLED — B1 latch frame floor {brsMh12B1From}");
            }
            var brsMh12B1AimNorthArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1aimn=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1AimNorthArg != null && float.TryParse(brsMh12B1AimNorthArg.Substring("--brsmh12b1aimn=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12B1AimNorth) && brsMh12B1AimNorth > 0)
            {
                Settings.BlackrockSwTealMh12B1AimNorth = brsMh12B1AimNorth;
                Console.WriteLine($"BRSMH12B1AIMN ENABLED — B1 tangent aim north depth {brsMh12B1AimNorth}u");
            }
            var brsMh12B1RetFrameArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1retframe=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1RetFrameArg != null && int.TryParse(brsMh12B1RetFrameArg.Substring("--brsmh12b1retframe=".Length), out var brsMh12B1RetFrame) && brsMh12B1RetFrame >= 0)
            {
                Settings.BlackrockSwTealMh12B1ReturnFrame = brsMh12B1RetFrame;
                Console.WriteLine($"BRSMH12B1RETFRAME ENABLED — B1 SMART return cargo at absolute frame {brsMh12B1RetFrame}");
            }
            var brsMh12B1ExitEArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1exite=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1ExitEArg != null && float.TryParse(brsMh12B1ExitEArg.Substring("--brsmh12b1exite=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12B1ExitE))
            {
                Settings.BlackrockSwTealMh12B1ExitEast = brsMh12B1ExitE;
                Console.WriteLine($"BRSMH12B1EXITE ENABLED — B1 exit aim {brsMh12B1ExitE}u east of the hatchery");
            }
            var brsMh12B1ExitNArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1exitn=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1ExitNArg != null && float.TryParse(brsMh12B1ExitNArg.Substring("--brsmh12b1exitn=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12B1ExitN))
            {
                Settings.BlackrockSwTealMh12B1ExitNorth = brsMh12B1ExitN;
                Console.WriteLine($"BRSMH12B1EXITN ENABLED — B1 exit aim {brsMh12B1ExitN}u north of the hatchery");
            }
            var brsMh12B1ThrFrameArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12b1thrframe=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12B1ThrFrameArg != null && int.TryParse(brsMh12B1ThrFrameArg.Substring("--brsmh12b1thrframe=".Length), out var brsMh12B1ThrFrame) && brsMh12B1ThrFrame >= 0)
            {
                Settings.BlackrockSwTealMh12B1ThruFrame = brsMh12B1ThrFrame;
                Console.WriteLine($"BRSMH12B1THRFRAME ENABLED — B1 move-thru at absolute frame {brsMh12B1ThrFrame}");
            }
            if (args.Contains("--brsmh12s3", StringComparer.OrdinalIgnoreCase))
            {
                Settings.BlackrockSwTealMh12S3 = true;
                Console.WriteLine("BRSMH12S3 ENABLED — S3 macro-hatchery builder champion test step 1 (move 8 East of the hatchery on the f900-area flip)");
            }
            var brsMh12S3FromArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12s3from=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12S3FromArg != null && int.TryParse(brsMh12S3FromArg.Substring("--brsmh12s3from=".Length), out var brsMh12S3From) && brsMh12S3From >= 0)
            {
                Settings.BlackrockSwTealMh12S3From = brsMh12S3From;
                Console.WriteLine($"BRSMH12S3FROM ENABLED — S3 latch frame floor {brsMh12S3From}");
            }
            var brsMh12S3EastArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12s3east=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12S3EastArg != null && float.TryParse(brsMh12S3EastArg.Substring("--brsmh12s3east=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12S3East) && brsMh12S3East > 0)
            {
                Settings.BlackrockSwTealMh12S3East = brsMh12S3East;
                Console.WriteLine($"BRSMH12S3EAST ENABLED — S3 step-1 aim {brsMh12S3East}u east of the hatchery");
            }
            var brsMh12S3NorthArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12s3north=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12S3NorthArg != null && float.TryParse(brsMh12S3NorthArg.Substring("--brsmh12s3north=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsMh12S3North))
            {
                Settings.BlackrockSwTealMh12S3North = brsMh12S3North;
                Console.WriteLine($"BRSMH12S3NORTH ENABLED — S3 step-1 aim {brsMh12S3North}u north of the hatchery");
            }
            var brsMh12S3RetFrameArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12s3retframe=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12S3RetFrameArg != null && int.TryParse(brsMh12S3RetFrameArg.Substring("--brsmh12s3retframe=".Length), out var brsMh12S3RetFrame) && brsMh12S3RetFrame >= 0)
            {
                Settings.BlackrockSwTealMh12S3ReturnFrame = brsMh12S3RetFrame;
                Console.WriteLine($"BRSMH12S3RETFRAME ENABLED — S3 SMART return cargo at absolute frame {brsMh12S3RetFrame}");
            }
            var brsMh12S3ThrFrameArg = args.FirstOrDefault(a => a.StartsWith("--brsmh12s3thrframe=", StringComparison.OrdinalIgnoreCase));
            if (brsMh12S3ThrFrameArg != null && int.TryParse(brsMh12S3ThrFrameArg.Substring("--brsmh12s3thrframe=".Length), out var brsMh12S3ThrFrame) && brsMh12S3ThrFrame >= 0)
            {
                Settings.BlackrockSwTealMh12S3ThruFrame = brsMh12S3ThrFrame;
                Console.WriteLine($"BRSMH12S3THRFRAME ENABLED — S3 move-thru at absolute frame {brsMh12S3ThrFrame}");
            }
            if (args.Contains("--brsmh12pooldrone", StringComparer.OrdinalIgnoreCase))
            {
                Settings.BlackrockSwTealMh12PoolDrone = true;
                Console.WriteLine("BRSMH12POOLDRONE ENABLED — a drone morphs at the first bank>=50 after the pool starts (MH12)");
            }
            if (args.Contains("--brsmh12pooldroneearly", StringComparer.OrdinalIgnoreCase))
            {
                Settings.BlackrockSwTealMh12PoolDroneEarly = true;
                Console.WriteLine("BRSMH12POOLDRONEEARLY ENABLED — pool-drone gate is _stayPoolObserved (~f490); REQUIRES --brsmh12bank=170 so the seed latch keeps the champion edge");
            }
            var brs14T4WalkArg = args.FirstOrDefault(a => a.StartsWith("--brs14t4walkframe=", StringComparison.OrdinalIgnoreCase));
            if (brs14T4WalkArg != null && int.TryParse(brs14T4WalkArg.Substring("--brs14t4walkframe=".Length), out var brs14T4Walk) && brs14T4Walk >= 0)
            {
                Settings.BlackrockSwTeal14T4WalkFrame = brs14T4Walk;
                Console.WriteLine($"BRS14T4WALKFRAME ENABLED — 14-T4 mineral walk to SA at absolute frame {brs14T4Walk}");
            }
            var brs14T4MovArg = args.FirstOrDefault(a => a.StartsWith("--brs14t4movframe=", StringComparison.OrdinalIgnoreCase));
            if (brs14T4MovArg != null && int.TryParse(brs14T4MovArg.Substring("--brs14t4movframe=".Length), out var brs14T4Mov) && brs14T4Mov >= 0)
            {
                Settings.BlackrockSwTeal14T4MovFrame = brs14T4Mov;
                Console.WriteLine($"BRS14T4MOVFRAME ENABLED — 14-T4 move to TB harvest point at absolute frame {brs14T4Mov}");
            }
            var brs14T4SmartArg = args.FirstOrDefault(a => a.StartsWith("--brs14t4smartframe=", StringComparison.OrdinalIgnoreCase));
            if (brs14T4SmartArg != null && int.TryParse(brs14T4SmartArg.Substring("--brs14t4smartframe=".Length), out var brs14T4Smart) && brs14T4Smart >= 0)
            {
                Settings.BlackrockSwTeal14T4SmartFrame = brs14T4Smart;
                Console.WriteLine($"BRS14T4SMARTFRAME ENABLED — 14-T4 SMART on TB at absolute frame {brs14T4Smart}");
            }
            var brsSaPinDepthArg = args.FirstOrDefault(a => a.StartsWith("--brssapindepth=", StringComparison.OrdinalIgnoreCase));
            if (brsSaPinDepthArg != null && float.TryParse(brsSaPinDepthArg.Substring("--brssapindepth=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var brsSaPinDepth) && brsSaPinDepth > 0)
            {
                Settings.BlackrockSwTealSaPinDepth = brsSaPinDepth;
                Console.WriteLine($"BRSSAPINDEPTH ENABLED — S3 SA pin stand depth {brsSaPinDepth}u from SA center on the SA->hatchery line");
            }
            // --brspool388stay (owner spec 2026-12-08 13:32): no-rotate T3-pool
            // variant — T2 bank-200 TB/TA switch, T3 builds on arrival, 13-T4
            // drone to TB + overlord after pool start.
            if (args.Any(a => string.Equals(a, "--brspool388stay", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealPool388Stay = true;
                Console.WriteLine("BRSPOOL388STAY ENABLED — T2 bank-200 TB/TA switch, T3 builds pool, 13-T4->TB + overlord");
            }
            // --brs13pool (owner spec 2026-12-02 13:22 "Lets make a copy of
            // this with '13 Pool' We will add W4 and W5 in now"): W4 (S1)
            // mines SA first with T1's champion book; W5 (S3) hugs the
            // hatchery, parks on SA, waits for a turn, partners SA.
            if (args.Any(a => string.Equals(a, "--brs13pool", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13Pool = true;
                Console.WriteLine("BRS13POOL ENABLED — W4(S1)+W5(S3) pair-mine SA (W4 champion, W5 hug->park->partner)");
            }
            // --brsw4walk=XX (owner spec 2026-12-02 13:22): W4's f0
            // mineral-walk target — BA, YB, or YA (owner's guess: YA).
            var brsW4WalkArg = args.FirstOrDefault(a => a.StartsWith("--brsw4walk=", StringComparison.OrdinalIgnoreCase));
            if (brsW4WalkArg != null)
            {
                var w4WalkLabel = brsW4WalkArg.Substring("--brsw4walk=".Length).Trim().ToUpperInvariant();
                if (w4WalkLabel.Length > 0)
                {
                    Settings.BlackrockSwTealW4WalkMineral = w4WalkLabel;
                    Console.WriteLine($"BRSW4WALK ENABLED — W4 mineral walk target {w4WalkLabel}");
                }
            }
            // --brs13morph (owner spec 2026-12-02 15:07): S1 move-thru
            // opener, S3 back on the suicide squad, most-west larva morphs
            // to a drone at f0 (bump measurement against S1's opening leg).
            if (args.Any(a => string.Equals(a, "--brs13morph", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13PoolMorph = true;
                Console.WriteLine("BRS13MORPH ENABLED — S1 move-thru opener, S3 on squad, morph the larva under S1 at f0");
            }
            // --brsw4farwalk=LABEL (owner spec 2026-12-02 16:01 "Start S1 on
            // a mineral Walk to M42-E12"): --brs13morph variant — S1's f0
            // walk target becomes a far mineral, resolved live by label ->
            // position -> observation tag (far-mineral tags are per-game
            // ephemeral, never hardcoded).
            var brsW4FarWalkArg = args.FirstOrDefault(a => a.StartsWith("--brsw4farwalk=", StringComparison.OrdinalIgnoreCase));
            if (brsW4FarWalkArg != null)
            {
                var farWalkLabel = brsW4FarWalkArg.Substring("--brsw4farwalk=".Length).Trim().ToUpperInvariant();
                if (farWalkLabel.Length > 0)
                {
                    Settings.BlackrockSwTealW4FarWalkLabel = farWalkLabel;
                    Console.WriteLine($"BRSW4FARWALK ENABLED — S1 f0 mineral walk target label {farWalkLabel} (live tag by position)");
                }
            }
            // --brsw4samove=N (owner spec 2026-12-02 16:01): the far-walk
            // variant's SA move-thru frame (default 6 — "mineral walk 5
            // frames then move thru on frame 6").
            var brsW4SaMoveArg = args.FirstOrDefault(a => a.StartsWith("--brsw4samove=", StringComparison.OrdinalIgnoreCase));
            if (brsW4SaMoveArg != null && int.TryParse(brsW4SaMoveArg.Substring("--brsw4samove=".Length), out var brsW4SaMove) && brsW4SaMove >= 0)
            {
                Settings.BlackrockSwTealW4SaMoveFrame = brsW4SaMove;
                Console.WriteLine($"BRSW4SAMOVE SET — S1 far-walk SA move-thru frame {brsW4SaMove}");
            }
            // --brs13t4 (owner spec 2026-12-03 04:53): the 13-T4 variant —
            // morph labeled 13-T4, W4's cycle-1 flip becomes a bump leg
            // onto the egg + rally-to-TA, W5 takes the M42-E12 far walk and
            // bursts to BB, W7 walks to SA and partners with W4.
            // --brst4rallyprobe=TA|SMR (owner spec 2026-12-03 19:42: "change
            // the Rally Point of the Morph back and Forth from TA to SMR
            // point" — first the transparency law probe): one-shot rally on
            // the egg the frame after it is observed.
            var brsT4RallyProbeArg = args.FirstOrDefault(a => a.StartsWith("--brst4rallyprobe=", StringComparison.OrdinalIgnoreCase));
            if (brsT4RallyProbeArg != null)
            {
                var probeTarget = brsT4RallyProbeArg.Substring("--brst4rallyprobe=".Length).Trim().ToUpperInvariant();
                if (probeTarget == "TA" || probeTarget == "SMR")
                {
                    Settings.BlackrockSwTeal13T4RallyProbe = probeTarget;
                    Console.WriteLine($"BRS13T4 RALLY PROBE ENABLED - egg rally to {probeTarget} at egg-observe + 1 frame");
                }
            }
            // --brstbegg=D (owner spec 2026-12-03 20:30): T2's loop return
            // leg bursts off the 13-T4 egg — post-deposit walk to TB, then a
            // distance-gated burst move at the egg.
            var brsTbEggArg = args.FirstOrDefault(a => a.StartsWith("--brstbegg=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggArg != null && double.TryParse(brsTbEggArg.Substring("--brstbegg=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbEgg) && brsTbEgg > 0)
            {
                Settings.BlackrockSwTealTbEggBurst = brsTbEgg;
                Console.WriteLine($"BRSTBEGG ENABLED - T2 egg burst return leg, gate D={brsTbEgg}");
            }
            // --brstbeggwalk=LABEL (owner spec 2026-12-03 20:30): the
            // egg-burst walk's target mineral — the walk LINE chooses the
            // egg crossing.
            var brsTbEggWalkArg = args.FirstOrDefault(a => a.StartsWith("--brstbeggwalk=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggWalkArg != null)
            {
                var eggWalkLabel = brsTbEggWalkArg.Substring("--brstbeggwalk=".Length).Trim().ToUpperInvariant();
                if (eggWalkLabel == "SA" || eggWalkLabel == "SB" || eggWalkLabel == "BB" || eggWalkLabel == "BA" || eggWalkLabel == "YB" || eggWalkLabel == "YA" || eggWalkLabel == "TA" || eggWalkLabel == "TB")
                {
                    Settings.BlackrockSwTealTbEggBurstWalk = eggWalkLabel;
                    Console.WriteLine($"BRSTBEGGWALK ENABLED - egg burst walk targets {eggWalkLabel}");
                }
            }
            // --brstbeggeast=E (owner spec 2026-12-03 20:30): shift the
            // egg-burst return aim + gate E units east — the deposit moves
            // east of the egg so the walk crosses its center.
            var brsTbEggEastArg = args.FirstOrDefault(a => a.StartsWith("--brstbeggeast=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggEastArg != null && double.TryParse(brsTbEggEastArg.Substring("--brstbeggeast=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbEggEast) && brsTbEggEast > 0)
            {
                Settings.BlackrockSwTealTbEggBurstEast = brsTbEggEast;
                Console.WriteLine($"BRSTBEGGEAST ENABLED - egg burst return shifted {brsTbEggEast} east");
            }
            // --brstbegggate=G (owner spec 2026-12-03 20:30): south-offset
            // of the burst move's gate point along the egg->TB line — the
            // radial eject must fire on the egg's south half.
            var brsTbEggGateArg = args.FirstOrDefault(a => a.StartsWith("--brstbegggate=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggGateArg != null && double.TryParse(brsTbEggGateArg.Substring("--brstbegggate=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbEggGate) && brsTbEggGate >= 0)
            {
                Settings.BlackrockSwTealTbEggBurstGate = brsTbEggGate;
                Console.WriteLine($"BRSTBEGGGATE ENABLED - egg burst gate {brsTbEggGate} toward TB");
            }
            // --brstbeggne (owner spec 2026-12-04 02:09): NE-walk variant -
            // see the Settings comment.
            if (args.Any(a => string.Equals(a, "--brstbeggne", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealTbEggBurstNe = true;
                Console.WriteLine("BRSTBEGGNE ENABLED - egg burst return walks NE past the egg");
            }
            // --brstbeggned=D: NE-walk gate distance from the egg center
            // (default 0.6 = fires on the last frames before contact).
            var brsTbEggNedArg = args.FirstOrDefault(a => a.StartsWith("--brstbeggned=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggNedArg != null && double.TryParse(brsTbEggNedArg.Substring("--brstbeggned=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbEggNed) && brsTbEggNed > 0)
            {
                Settings.BlackrockSwTealTbEggBurstNeGate = brsTbEggNed;
                Console.WriteLine($"BRSTBEGGNED ENABLED - NE walk gate {brsTbEggNed} from egg");
            }
            // --brstbeggnep=X,Y[,D]: SMART-return fire point NE of the egg
            // (default (17.15,13.85) @0.5 - the deposit lands NE of the egg
            // so the SB walk crosses it near dead-center).
            var brsTbEggNepArg = args.FirstOrDefault(a => a.StartsWith("--brstbeggnep=", StringComparison.OrdinalIgnoreCase));
            if (brsTbEggNepArg != null)
            {
                var nepParts = brsTbEggNepArg.Substring("--brstbeggnep=".Length).Split(',');
                if (nepParts.Length >= 2
                    && double.TryParse(nepParts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var nepX)
                    && double.TryParse(nepParts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var nepY))
                {
                    Settings.BlackrockSwTealTbEggBurstNePointX = nepX;
                    Settings.BlackrockSwTealTbEggBurstNePointY = nepY;
                    if (nepParts.Length >= 3 && double.TryParse(nepParts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var nepD) && nepD > 0)
                    {
                        Settings.BlackrockSwTealTbEggBurstNePointDist = nepD;
                    }
                    Console.WriteLine($"BRSTBEGGNEP ENABLED - NE return point ({nepX},{nepY})");
                }
            }
            if (args.Any(a => string.Equals(a, "--brs13t4", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13T4 = true;
                Console.WriteLine("BRS13T4 ENABLED — morph labeled 13-T4, W4 egg-flip+rally, W5 far-walk burst to BB, W7 SA partner");
            }
            // --brs13t4cancel (owner spec 2026-12-03 14:58): f0 morph ->
            // same-frame cancel (refund) -> second TRAIN_DRONE on the
            // hatchery so the game's larva selection is measured.
            if (args.Any(a => string.Equals(a, "--brs13t4cancel", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13T4Cancel = true;
                Console.WriteLine("BRS13T4CANCEL ENABLED — f0 morph/cancel/refund + game-selected second morph");
            }
            // --brs13t4cancelat=N (owner spec 2026-12-04 07:21): cancel the
            // 13-T4 egg N frames after the morph — "does the burst remain".
            var brs13t4CancelAtArg = args.FirstOrDefault(a => a.StartsWith("--brs13t4cancelat=", StringComparison.OrdinalIgnoreCase));
            if (brs13t4CancelAtArg != null && int.TryParse(brs13t4CancelAtArg.Split('=')[1], out var brs13t4CancelAtVal))
            {
                Settings.BlackrockSwTeal13T4CancelAt = brs13t4CancelAtVal;
                Console.WriteLine($"BRS13T4CANCELAT ENABLED — 13-T4 egg cancelled at morph+{brs13t4CancelAtVal} (burst-remains probe)");
            }
            // --brs13t4cycle: cancel -> morph (East) -> cancel -> morph (West, kept as the boost).
            if (args.Any(a => string.Equals(a, "--brs13t4cycle", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTeal13T4Cycle = true;
                Console.WriteLine("BRS13T4CYCLE ENABLED — cancel central, morph East (cancel), morph West (kept as the boost)");
            }
            // --brsrace (owner spec 2026-12-04 07:21): S3 (W5) East+far-walk
            // + West-egg burst to TB vs T2 (W2) f0 move-thru to TB.
            if (args.Any(a => string.Equals(a, "--brsrace", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealRace = true;
                Console.WriteLine("BRSRACE ENABLED — W5 East+far-walk burst to TB vs W2 move-thru to TB");
            }
            var brsRaceWalkArg = args.FirstOrDefault(a => a.StartsWith("--brsracewalk=", StringComparison.OrdinalIgnoreCase));
            if (brsRaceWalkArg != null && int.TryParse(brsRaceWalkArg.Split('=')[1], out var brsRaceWalkVal))
            {
                Settings.BlackrockSwTealRaceWalkFrame = brsRaceWalkVal;
                Console.WriteLine($"BRSRACEWALK — W5 far walk takes over at f{brsRaceWalkVal}");
            }
            var brsRaceBurstArg = args.FirstOrDefault(a => a.StartsWith("--brsraceburst=", StringComparison.OrdinalIgnoreCase));
            if (brsRaceBurstArg != null && int.TryParse(brsRaceBurstArg.Split('=')[1], out var brsRaceBurstVal))
            {
                Settings.BlackrockSwTealRaceBurstFrame = brsRaceBurstVal;
                Console.WriteLine($"BRSRACEBURST — W5 burst MOVE to TB at f{brsRaceBurstVal}");
            }
            // --brss1egg (owner spec 2026-12-04 10:31): S1 holds SA-side of
            // the West-egg larva; move-thru SA the frame the egg appears.
            if (args.Any(a => string.Equals(a, "--brss1egg", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealS1Egg = true;
                Console.WriteLine("BRSS1EGG ENABLED — S1 holds for the West egg, move-thru SA on its appearance frame");
            }
            var brsS1EggPArg = args.FirstOrDefault(a => a.StartsWith("--brss1eggp=", StringComparison.OrdinalIgnoreCase));
            if (brsS1EggPArg != null)
            {
                var s1eParts = brsS1EggPArg.Substring("--brss1eggp=".Length).Split(',');
                if (s1eParts.Length == 2
                    && float.TryParse(s1eParts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s1eX)
                    && float.TryParse(s1eParts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s1eY))
                {
                    Settings.BlackrockSwTealS1EggX = s1eX;
                    Settings.BlackrockSwTealS1EggY = s1eY;
                    Console.WriteLine($"BRSS1EGGP — S1 hold point ({s1eX},{s1eY})");
                }
            }
            // --brss2sb (owner spec 2026-12-04 14:15): W6 straight to SB —
            // the only straight-to-mineral opener in the build.
            if (args.Any(a => string.Equals(a, "--brss2sb", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealS2Sb = true;
                Console.WriteLine("BRSS2SB ENABLED — S2 (W6) straight-to-SB speed mine");
            }
            // --brss2thrudepth=D / --brss2thrudeg=DEG (owner spec
            // 2026-12-04 17:00 "Work on the Move Thru Point for SB"):
            // S2's opener move-thru target off the hatchery line.
            var brsS2ThruDepthArg = args.FirstOrDefault(a => a.StartsWith("--brss2thrudepth=", StringComparison.OrdinalIgnoreCase));
            if (brsS2ThruDepthArg != null && double.TryParse(brsS2ThruDepthArg.Substring("--brss2thrudepth=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsS2ThruDepth) && brsS2ThruDepth > 0)
            {
                Settings.BlackrockSwTealS2ThruDepth = brsS2ThruDepth;
                Console.WriteLine($"BRSS2THRUDEPTH={brsS2ThruDepth} — S2 opener move-thru depth off SB center");
            }
            var brsS2ThruDegArg = args.FirstOrDefault(a => a.StartsWith("--brss2thrudeg=", StringComparison.OrdinalIgnoreCase));
            if (brsS2ThruDegArg != null && double.TryParse(brsS2ThruDegArg.Substring("--brss2thrudeg=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsS2ThruDeg))
            {
                Settings.BlackrockSwTealS2ThruDeg = brsS2ThruDeg;
                Console.WriteLine($"BRSS2THRUDEG={brsS2ThruDeg} — S2 opener move-thru rotation off the hatchery line");
            }
            // --brsw5hug (owner spec 2026-12-04 13:16): W5 hugs the hatchery
            // for S1's walk burst even with the morph egg kept.
            if (args.Any(a => string.Equals(a, "--brsw5hug", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealW5Hug = true;
                Console.WriteLine("BRSW5HUG ENABLED — W5 hatchery hug forced alongside the morph (egg kept)");
            }
            // --brss3t2 (owner spec 2026-12-04 10:31): S3 as the T2
            // challenger — W-SW of the egg, far walk, burst move to TB.
            if (args.Any(a => string.Equals(a, "--brss3t2", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealS3T2 = true;
                Console.WriteLine("BRSS3T2 ENABLED — S3 W-SW of the egg + far walk + burst to TB");
            }
            var brsS3T2PArg = args.FirstOrDefault(a => a.StartsWith("--brss3t2p=", StringComparison.OrdinalIgnoreCase));
            if (brsS3T2PArg != null)
            {
                var s3pParts = brsS3T2PArg.Substring("--brss3t2p=".Length).Split(',');
                if (s3pParts.Length == 2
                    && float.TryParse(s3pParts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s3pX)
                    && float.TryParse(s3pParts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s3pY))
                {
                    Settings.BlackrockSwTealS3T2X = s3pX;
                    Settings.BlackrockSwTealS3T2Y = s3pY;
                    Console.WriteLine($"BRSS3T2P — S3 move point ({s3pX},{s3pY})");
                }
            }
            var brsS1EggGateArg = args.FirstOrDefault(a => a.StartsWith("--brss1egggate=", StringComparison.OrdinalIgnoreCase));
            if (brsS1EggGateArg != null && double.TryParse(brsS1EggGateArg.Substring("--brss1egggate=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsS1EggGateVal) && brsS1EggGateVal > 0)
            {
                Settings.BlackrockSwTealS1EggGate = brsS1EggGateVal;
                Console.WriteLine($"BRSS1EGGGATE — S1 SMART gate {brsS1EggGateVal} from SA center");
            }
            var brsS3T2WalkArg = args.FirstOrDefault(a => a.StartsWith("--brss3t2walk=", StringComparison.OrdinalIgnoreCase));
            if (brsS3T2WalkArg != null && int.TryParse(brsS3T2WalkArg.Split('=')[1], out var brsS3T2WalkVal))
            {
                Settings.BlackrockSwTealS3T2WalkFrame = brsS3T2WalkVal;
                Console.WriteLine($"BRSS3T2WALK — S3 far walk takes over at f{brsS3T2WalkVal}");
            }
            var brsS3T2BurstArg = args.FirstOrDefault(a => a.StartsWith("--brss3t2burst=", StringComparison.OrdinalIgnoreCase));
            if (brsS3T2BurstArg != null && int.TryParse(brsS3T2BurstArg.Split('=')[1], out var brsS3T2BurstVal))
            {
                Settings.BlackrockSwTealS3T2BurstFrame = brsS3T2BurstVal;
                Console.WriteLine($"BRSS3T2BURST — S3 burst MOVE to TB at f{brsS3T2BurstVal}");
            }
            // --brst3walk (owner spec 2026-12-03 15:52): T3 mineral-walks
            // to TA at f0 instead of hugging the hatchery; the TA move-thru
            // rides --brst3move.
            if (args.Any(a => string.Equals(a, "--brst3walk", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealT3Walk = true;
                Console.WriteLine("BRST3WALK ENABLED — T3 f0 mineral walk to TA, move-thru on --brst3move");
            }
            // --brsw5burst=N (owner spec 2026-12-03 04:53): frame W5's
            // M42-E12 walk becomes the collision-enabled burst MOVE to BB.
            var brsW5BurstArg = args.FirstOrDefault(a => a.StartsWith("--brsw5burst=", StringComparison.OrdinalIgnoreCase));
            if (brsW5BurstArg != null && int.TryParse(brsW5BurstArg.Substring("--brsw5burst=".Length), out var brsW5Burst) && brsW5Burst >= 0)
            {
                Settings.BlackrockSwTealW5BurstFrame = brsW5Burst;
                Console.WriteLine($"BRSW5BURST SET — W5 far-walk burst-to-BB frame {brsW5Burst}");
            }
            // --brsw5park=N (owner report 2026-12-05 21:56): frame W5's
            // hatchery hug becomes the SA park (was T3MoveFrame — the
            // champion --brst3move=3 killed the hug at f3).
            var brsW5ParkArg = args.FirstOrDefault(a => a.StartsWith("--brsw5park=", StringComparison.OrdinalIgnoreCase));
            if (brsW5ParkArg != null && int.TryParse(brsW5ParkArg.Substring("--brsw5park=".Length), out var brsW5Park) && brsW5Park >= 0)
            {
                Settings.BlackrockSwTealW5ParkFrame = brsW5Park;
                Console.WriteLine($"BRSW5PARK SET — W5 hug-to-SA-park frame {brsW5Park}");
            }
            // --brsw7park=N (owner spec 2026-12-03 04:53): frame W7's SA
            // transit walk becomes the MOVE park on SA's center.
            var brsW7ParkArg = args.FirstOrDefault(a => a.StartsWith("--brsw7park=", StringComparison.OrdinalIgnoreCase));
            if (brsW7ParkArg != null && int.TryParse(brsW7ParkArg.Substring("--brsw7park=".Length), out var brsW7Park) && brsW7Park >= 0)
            {
                Settings.BlackrockSwTealW7ParkFrame = brsW7Park;
                Console.WriteLine($"BRSW7PARK SET — W7 SA park frame {brsW7Park}");
            }
            // --brsw5race=N (owner spec 2026-12-05 22:08): frame W5's
            // hug releases — MOVE to the race test point instead of
            // the SA park + partner loop.
            var brsW5RaceArg = args.FirstOrDefault(a => a.StartsWith("--brsw5race=", StringComparison.OrdinalIgnoreCase));
            if (brsW5RaceArg != null && int.TryParse(brsW5RaceArg.Substring("--brsw5race=".Length), out var brsW5Race) && brsW5Race >= 0)
            {
                Settings.BlackrockSwTealW5RaceFrame = brsW5Race;
                Console.WriteLine($"BRSW5RACE SET — W5 hug release/race frame {brsW5Race}");
            }
            // --brsw5stage=X,Y: W5 race-leg staging point (default
            // (14.5,13.0) — clear ground south of the SW corner).
            var brsW5StageArg = args.FirstOrDefault(a => a.StartsWith("--brsw5stage=", StringComparison.OrdinalIgnoreCase));
            if (brsW5StageArg != null)
            {
                var stageParts = brsW5StageArg.Substring("--brsw5stage=".Length).Split(',');
                if (stageParts.Length >= 2
                    && double.TryParse(stageParts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var stageX)
                    && double.TryParse(stageParts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var stageY))
                {
                    Settings.BlackrockSwTealW5StageX = stageX;
                    Settings.BlackrockSwTealW5StageY = stageY;
                    Console.WriteLine($"BRSW5STAGE SET - W5 race staging point ({stageX},{stageY})");
                }
            }
            // --brsw5hugx/--brsw5hugy (owner spec 2026-12-05 22:08): W5's
            // hug target offset from the hatchery center (default 0,0).
            var brsW5HugXArg = args.FirstOrDefault(a => a.StartsWith("--brsw5hugx=", StringComparison.OrdinalIgnoreCase));
            if (brsW5HugXArg != null && float.TryParse(brsW5HugXArg.Substring("--brsw5hugx=".Length), out var brsW5HugX))
                Settings.BlackrockSwTealW5HugX = brsW5HugX;
            var brsW5HugYArg = args.FirstOrDefault(a => a.StartsWith("--brsw5hugy=", StringComparison.OrdinalIgnoreCase));
            if (brsW5HugYArg != null && float.TryParse(brsW5HugYArg.Substring("--brsw5hugy=".Length), out var brsW5HugY))
                Settings.BlackrockSwTealW5HugY = brsW5HugY;
            // --brs7race=N (same spec): frame W7's hug releases — MOVE
            // to the race test point instead of the SA park + partner.
            var brsB7RaceArg = args.FirstOrDefault(a => a.StartsWith("--brs7race=", StringComparison.OrdinalIgnoreCase));
            if (brsB7RaceArg != null && int.TryParse(brsB7RaceArg.Substring("--brs7race=".Length), out var brsB7Race) && brsB7Race >= 0)
            {
                Settings.BlackrockSwTealB7RaceFrame = brsB7Race;
                Console.WriteLine($"BRSB7RACE SET — W7 hug release/race frame {brsB7Race}");
            }
            // --brsb1bb (owner spec 2026-12-04 21:34): B1 (W8) BB champion
            // book — f0 walk to --brsb1walk, burst MOVE to BB at --brsb1burst.
            if (args.Any(a => string.Equals(a, "--brsb1bb", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealB1Bb = true;
                Console.WriteLine("BRSB1BB ENABLED — B1 (W8) BB champion book");
            }
            // --brsb1walk=LABEL: B1's f0 mineral-walk target (default SA).
            var brsB1WalkArg = args.FirstOrDefault(a => a.StartsWith("--brsb1walk=", StringComparison.OrdinalIgnoreCase));
            if (brsB1WalkArg != null)
            {
                Settings.BlackrockSwTealB1WalkMineral = brsB1WalkArg.Substring("--brsb1walk=".Length).Trim().ToUpperInvariant();
                Console.WriteLine($"BRSB1WALK SET — B1 f0 mineral walk to {Settings.BlackrockSwTealB1WalkMineral}");
            }
            // --brsb1burst=N: frame B1's walk becomes the burst MOVE to BB center.
            var brsB1BurstArg = args.FirstOrDefault(a => a.StartsWith("--brsb1burst=", StringComparison.OrdinalIgnoreCase));
            if (brsB1BurstArg != null && int.TryParse(brsB1BurstArg.Substring("--brsb1burst=".Length), out var brsB1Burst) && brsB1Burst >= 0)
            {
                Settings.BlackrockSwTealB1BurstFrame = brsB1Burst;
            }
            // --brsb2hugy=N: offset B2's hatchery-hug move target N units
            // north of the hatchery center (owner 2026-12-05 09:40 "Change
            // B2 to 2u North").
            var brsB2HugYArg = args.FirstOrDefault(a => a.StartsWith("--brsb2hugy=", StringComparison.OrdinalIgnoreCase));
            if (brsB2HugYArg != null && float.TryParse(brsB2HugYArg.Substring("--brsb2hugy=".Length), out var brsB2HugY))
                Settings.BlackrockSwTealB2HugY = brsB2HugY;
            var brsB2HugXArg = args.FirstOrDefault(a => a.StartsWith("--brsb2hugx=", StringComparison.OrdinalIgnoreCase));
            if (brsB2HugXArg != null && float.TryParse(brsB2HugXArg.Substring("--brsb2hugx=".Length), out var brsB2HugX))
                Settings.BlackrockSwTealB2HugX = brsB2HugX;
            // --brsb2race (owner spec 2026-12-05 10:22 "For both 5-S3 and
            // 7-B2 we want a race for the best B2 Champion"): after each
            // worker's own bump frame, both MOVE to the common test point
            // 1u E / 0.75u N of BB center; arrival telemetry decides B2.
            if (args.Any(a => string.Equals(a, "--brsb2race", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealB2Race = true;
                Console.WriteLine("BRSB2RACE ENABLED - W5/W7 race to the BB test point after their bump frames");
            }
            // --brsw7sa: keep W7's 13T4 SA-partner book instead of the squad.
            if (args.Any(a => string.Equals(a, "--brsw7sa", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealW7SaPartner = true;
                Console.WriteLine("BRSW7SA ENABLED - W7 keeps its 13T4 SA-partner book");
            }
            // --brslabeltest: display-only seat-label swap (see Settings).
            if (args.Any(a => string.Equals(a, "--brslabeltest", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealLabelTest = true;
                Console.WriteLine("BRSLABELTEST ENABLED - W4=B2 W5=S1 W7=B1 W8=S3 display only");
            }
            // --brsw7bump=N: W7's release frame from the hug to the race move.
            var brsW7BumpArg = args.FirstOrDefault(a => a.StartsWith("--brsw7bump=", StringComparison.OrdinalIgnoreCase));
            if (brsW7BumpArg != null && int.TryParse(brsW7BumpArg.Substring("--brsw7bump=".Length), out var brsW7Bump) && brsW7Bump >= 0)
                Settings.BlackrockSwTealW7BumpFrame = brsW7Bump;
            // --brsfarprobe: one-shot diagnostic for the far-walk mineral
            // gate — dump neutral mineral counts + nearest to the label pos.
            if (args.Any(a => string.Equals(a, "--brsfarprobe", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealFarProbe = true;
                Console.WriteLine("BRSFARPROBE ENABLED - far-walk mineral gate diagnostic");
            }
            // --brsgatherhf=N (owner spec 2026-12-01 18:09): harvest-frame
            // count that fires a loop gather as a mineral walk when the
            // partner is about to flip.
            var brsGatherHfArg = args.FirstOrDefault(a => a.StartsWith("--brsgatherhf=", StringComparison.OrdinalIgnoreCase));
            if (brsGatherHfArg != null && int.TryParse(brsGatherHfArg.Substring("--brsgatherhf=".Length), out var brsGatherHf) && brsGatherHf >= 0)
            {
                Settings.BlackrockSwTealGatherHarvestFrames = brsGatherHf;
                Console.WriteLine($"BRSGATHERHF ENABLED — loop gather partner-hf trigger {brsGatherHf}");
            }
            // --brssuicide=N (2026-12-01 08:11): override the f200 suicide
            // contract for long-window verification runs.
            var brsSuicideArg = args.FirstOrDefault(a => a.StartsWith("--brssuicide=", StringComparison.OrdinalIgnoreCase));
            if (brsSuicideArg != null && int.TryParse(brsSuicideArg.Substring("--brssuicide=".Length), out var brsSuicide) && brsSuicide > 0)
            {
                Settings.BlackrockSwTealSuicideFrame = brsSuicide;
                Console.WriteLine($"BRSSUICIDE ENABLED — suicide frame {brsSuicide}");
            }
            var brsTbThruArg = args.FirstOrDefault(a => a.StartsWith("--brstbthru=", StringComparison.OrdinalIgnoreCase));
            if (brsTbThruArg != null && double.TryParse(brsTbThruArg.Substring("--brstbthru=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTbThru) && brsTbThru >= 0)
            {
                Settings.BlackrockSwTealTbThruDepth = brsTbThru;
                Console.WriteLine($"BRSTBTHRU ENABLED — TB move-thru depth {brsTbThru}");
            }
            var brsTbThruFrameArg = args.FirstOrDefault(a => a.StartsWith("--brstbthruframe=", StringComparison.OrdinalIgnoreCase));
            if (brsTbThruFrameArg != null && int.TryParse(brsTbThruFrameArg.Substring("--brstbthruframe=".Length), out var brsTbThruFrame) && brsTbThruFrame >= 0)
            {
                Settings.BlackrockSwTealTbThruFrame = brsTbThruFrame;
                Console.WriteLine($"BRSTBTHRUFRAME ENABLED — TB move-thru frame {brsTbThruFrame}");
            }
            // --brstbthruang=DEG (owner go-ahead 2026-11-30 22:55): second-
            // approach angle sweep for the TB move-thru probe.
            var brsTbThruAngArg = args.FirstOrDefault(a => a.StartsWith("--brstbthruang=", StringComparison.OrdinalIgnoreCase));
            if (brsTbThruAngArg != null && int.TryParse(brsTbThruAngArg.Substring("--brstbthruang=".Length), out var brsTbThruAng))
            {
                Settings.BlackrockSwTealTbThruDeg = brsTbThruAng;
                Console.WriteLine($"BRSTBTHRUANG ENABLED — TB move-thru angle {brsTbThruAng}deg");
            }
            // --brsathru=D / --brsathruang=DEG / --brsathruframe=N (owner go
            // 2026-11-30 23:23 "go for TA"): TA second-approach probe knobs.
            var brsTaThruArg = args.FirstOrDefault(a => a.StartsWith("--brsathru=", StringComparison.OrdinalIgnoreCase));
            if (brsTaThruArg != null && double.TryParse(brsTaThruArg.Substring("--brsathru=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var brsTaThru) && brsTaThru >= 0)
            {
                Settings.BlackrockSwTealTaThruDepth = brsTaThru;
                Console.WriteLine($"BRSATHRU ENABLED — TA move-thru depth {brsTaThru}");
            }
            var brsTaThruAngArg = args.FirstOrDefault(a => a.StartsWith("--brsathruang=", StringComparison.OrdinalIgnoreCase));
            if (brsTaThruAngArg != null && int.TryParse(brsTaThruAngArg.Substring("--brsathruang=".Length), out var brsTaThruAng))
            {
                Settings.BlackrockSwTealTaThruDeg = brsTaThruAng;
                Console.WriteLine($"BRSATHRUANG ENABLED — TA move-thru angle {brsTaThruAng}deg");
            }
            var brsTaThruFrameArg = args.FirstOrDefault(a => a.StartsWith("--brsathruframe=", StringComparison.OrdinalIgnoreCase));
            if (brsTaThruFrameArg != null && int.TryParse(brsTaThruFrameArg.Substring("--brsathruframe=".Length), out var brsTaThruFrame) && brsTaThruFrame >= 0)
            {
                Settings.BlackrockSwTealTaThruFrame = brsTaThruFrame;
                Console.WriteLine($"BRSATHRUFRAME ENABLED — TA move-thru frame {brsTaThruFrame}");
            }
            // --brsflip (owner spec 2026-11-30 18:20): append TA/TB flip
            // legs to W2/W4 — "learn the fastest flip for TA and TB".
            if (args.Any(a => string.Equals(a, "--brsflip", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.BlackrockSwTealFlip = true;
                Console.WriteLine("BRSFLIP ENABLED — TA/TB flip legs appended to W2/W4");
            }
            // --brsaim=DEG (owner spec 2026-11-30 18:04): round-footprint
            // approach learning — rotate T1's TA aim off the center line.
            var brsAimArg = args.FirstOrDefault(a => a.StartsWith("--brsaim=", StringComparison.OrdinalIgnoreCase));
            if (brsAimArg != null && int.TryParse(brsAimArg.Substring("--brsaim=".Length), out var brsAimDeg))
            {
                Settings.BlackrockSwTealT1AimDeg = brsAimDeg;
                Console.WriteLine($"BRSAIM ENABLED — T1 TA aim rotated {brsAimDeg}deg off the center line");
            }

            // --smsweep (owner spec 2026-10-29 08:39): SM-harvest-point angular
            // sweep. Parsed HERE, before the build selection below, for the same
            // reason as --naturaltest above (the Sharky pipeline picks the build
            // from Settings at SetBuild time).
            Settings.SmSweepMode = args.Any(a => string.Equals(a, "--smsweep", StringComparison.OrdinalIgnoreCase));
            if (Settings.SmSweepMode)
            {
                Console.WriteLine("SMSWEEP ENABLED — two workers per far mineral leapfrog Smart commands at 1.87u, 5/2/1 deg coarse-to-fine sweep; SmSweepService owns all worker commands");
            }

            // --smstage (owner spec 2026-10-29 12:11): verify the sweep's ideal
            // stand points (Smart from 1.87u + harvest check via mineral
            // contents), scan +/- 1 deg for the approach tipping point, and
            // probe the staging area around the stand point. Parsed HERE, before
            // the build selection, for the same reason as --smsweep.
            Settings.SmStageMode = args.Any(a => string.Equals(a, "--smstage", StringComparison.OrdinalIgnoreCase));
            if (Settings.SmStageMode)
            {
                var subsetArg = args.FirstOrDefault(a => a.StartsWith("--smminerals=", StringComparison.OrdinalIgnoreCase));
                Settings.SmStageMinerals = subsetArg != null ? subsetArg.Substring("--smminerals=".Length).Trim() : string.Empty;
                Console.WriteLine($"SMSTAGE ENABLED — verify + tipping scan + staging-area probe per far mineral{(string.IsNullOrEmpty(Settings.SmStageMinerals) ? "" : $" subset=[{Settings.SmStageMinerals}]")}; SmStageService owns all worker commands");
            }

            // --smhandoff (owner spec 2026-10-29 16:37): staging with 2 workers
            // per far mineral and harvest frames — A harvests, B holds at the
            // staging spot until A has 32 harvest frames, then B gets a Smart.
            // Parsed HERE, before the build selection, for the same reason as
            // --smsweep / --smstage.
            Settings.SmHandoffMode = args.Any(a => string.Equals(a, "--smhandoff", StringComparison.OrdinalIgnoreCase));
            if (Settings.SmHandoffMode)
            {
                var subsetArg = args.FirstOrDefault(a => a.StartsWith("--smminerals=", StringComparison.OrdinalIgnoreCase));
                Settings.SmHandoffMinerals = subsetArg != null ? subsetArg.Substring("--smminerals=".Length).Trim() : string.Empty;
                var radiusArg = args.FirstOrDefault(a => a.StartsWith("--smradius=", StringComparison.OrdinalIgnoreCase));
                if (radiusArg != null
                    && double.TryParse(radiusArg.Substring("--smradius=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var handoffRadius)
                    && handoffRadius > 0.05 && handoffRadius < 2.0)
                {
                    Settings.SmHandoffRadius = handoffRadius;
                }
                var bearingArg = args.FirstOrDefault(a => a.StartsWith("--smbearing=", StringComparison.OrdinalIgnoreCase));
                if (bearingArg != null
                    && double.TryParse(bearingArg.Substring("--smbearing=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var handoffBearing)
                    && handoffBearing >= 0.0 && handoffBearing <= 60.0)
                {
                    Settings.SmHandoffBearing = handoffBearing;
                }
                Console.WriteLine($"SMHANDOFF ENABLED — 2 workers per far mineral{(string.IsNullOrEmpty(Settings.SmHandoffMinerals) ? "" : $" subset=[{Settings.SmHandoffMinerals}]")}; A harvests, B holds at ideal+{Settings.SmHandoffRadius:F2}u{(Settings.SmHandoffBearing > 0 ? $" offset {Settings.SmHandoffBearing:F0}deg from the best-angle corridor (auto-sign)" : " toward hatchery")}, B Smart at A's 32 harvest frames; SmHandoffService owns all worker commands");
            }

            // --f0test (owner spec 2026-10-31 16:15): first-20-frames telemetry
            // test — T1 no-assist roll to TA SMH, Y1 roll to YA harvest point,
            // T4/T5 mineral-walk SA, B2/Y4 mineral-walk BA, staggered suicide.
            // Parsed HERE, before the build selection, for the same reason as
            // --smsweep/--smstage/--smhandoff.
            Settings.F0TelemetryMode = args.Any(a => string.Equals(a, "--f0test", StringComparison.OrdinalIgnoreCase));
            if (Settings.F0TelemetryMode)
            {
                var gateArg = args.FirstOrDefault(a => a.StartsWith("--f0gate=", StringComparison.OrdinalIgnoreCase));
                if (gateArg != null
                    && float.TryParse(gateArg.Substring("--f0gate=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gateRadius)
                    && gateRadius > 0.05f && gateRadius <= 3.0f)
                {
                    Settings.F0SmartGateRadius = gateRadius;
                }
                Settings.F0NoBump = args.Any(a => string.Equals(a, "--f0nobump", StringComparison.OrdinalIgnoreCase));
                var returnArg = args.FirstOrDefault(a => a.StartsWith("--f0return=", StringComparison.OrdinalIgnoreCase));
                Settings.F0ReturnAssist = returnArg != null
                    && string.Equals(returnArg.Substring("--f0return=".Length), "move", StringComparison.OrdinalIgnoreCase);
                var switchArg = args.FirstOrDefault(a => a.StartsWith("--f0switch=", StringComparison.OrdinalIgnoreCase));
                if (switchArg != null
                    && int.TryParse(switchArg.Substring("--f0switch=".Length), out var switchFrame)
                    && switchFrame >= 5 && switchFrame <= 18)
                {
                    Settings.F0SwitchFrame = switchFrame;
                }
                Settings.F0SwitchControl = args.Any(a => string.Equals(a, "--f0switchctl", StringComparison.OrdinalIgnoreCase));
                void ParseVia(string name, Action<double, double, int> apply)
                {
                    var viaArg = args.FirstOrDefault(a => a.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase));
                    if (viaArg == null) return;
                    var parts = viaArg.Substring(name.Length + 1).Split(',');
                    if (parts.Length >= 1 && double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var vd)
                        && parts.Length >= 2 && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var vdist)
                        && parts.Length >= 3 && int.TryParse(parts[2], out var vuntil))
                    {
                        apply(vd, vdist, vuntil);
                    }
                }
                ParseVia("--f0t1via", (vd, vdist, vuntil) => { Settings.F0T1ViaDeltaDeg = vd; Settings.F0T1ViaDist = vdist; Settings.F0T1ViaUntilFrame = vuntil; });
                ParseVia("--f0y1via", (vd, vdist, vuntil) => { Settings.F0Y1ViaDeltaDeg = vd; Settings.F0Y1ViaDist = vdist; Settings.F0Y1ViaUntilFrame = vuntil; });
                Console.WriteLine($"F0TEST ENABLED — first-20-frames telemetry: T1 roll->TA SMH, Y1 roll->YA HP, T4/T5 MW->SA, B2/Y4 MW->BA; staggered suicide; F0TelemetryService owns all worker commands; SMART gate {Settings.F0SmartGateRadius:F2}u{(Settings.F0NoBump ? "; NOBUMP control" : "")}{(Settings.F0T1ViaDeltaDeg != 0 ? $"; T1 via {Settings.F0T1ViaDeltaDeg:F0}deg/{Settings.F0T1ViaDist:F1}u until f{Settings.F0T1ViaUntilFrame}" : "")}{(Settings.F0Y1ViaDeltaDeg != 0 ? $"; Y1 via {Settings.F0Y1ViaDeltaDeg:F0}deg/{Settings.F0Y1ViaDist:F1}u until f{Settings.F0Y1ViaUntilFrame}" : "")}");
            }

            // Start loading map data as early as possible so it can overlap GameConnection startup.
            // --smhcorner must be parsed BEFORE this load: the cache filename and
            // schema version include the flag so corner SMH points never
            // contaminate the baseline cache (the full arg-parse block below
            // re-confirms it and prints the banner).
            Settings.SmhCornerStand = args.Any(a => string.Equals(a, "--smhcorner", StringComparison.OrdinalIgnoreCase));
            MapDataManager.TryLoadMapDataAsync(mapNameForData);

            var gameConnection = new GameConnection();
            var babySharkBot = new AI.BabySharkAI(gameConnection);

            var zergBuildChoices = new AI.ZergBuildChoices(babySharkBot.GetUnderlyingBot());

            // NOTE: the Sharky BuildChoices pipeline below is vestigial in this
            // bot — BabySharkBot.cs wires the real opening build via
            // BabySharkBuildManager.SetBuild (TwelvePoolBuild / BuildIne /
            // NaturalObservationBuild for --naturaltest).
            var chosenBuildName = zergBuildChoices.BuildChoices.Builds.Keys.FirstOrDefault(name => name.Contains("MutaliskRush"))
                ?? zergBuildChoices.BuildChoices.Builds.Keys.First();
            var fixedSequence = new System.Collections.Generic.List<System.Collections.Generic.List<string>>
            {
                new System.Collections.Generic.List<string> { chosenBuildName }
            };
            zergBuildChoices.BuildChoices.BuildSequences[Race.Terran.ToString()] = fixedSequence;
            zergBuildChoices.BuildChoices.BuildSequences[Race.Zerg.ToString()] = fixedSequence;
            zergBuildChoices.BuildChoices.BuildSequences[Race.Protoss.ToString()] = fixedSequence;
            zergBuildChoices.BuildChoices.BuildSequences[Race.Random.ToString()] = fixedSequence;
            zergBuildChoices.BuildChoices.BuildSequences["Transition"] = fixedSequence;

            Console.WriteLine($"BabySharkBot: using fixed Zerg build '{chosenBuildName}'");
            babySharkBot.SetBuildChoices(Race.Zerg, zergBuildChoices.BuildChoices);

            // Enable zerg specific tasks by default.  These can also be enabled or disabled for specific builds in the OnFrame or StartBuild methods
            // todo create MicroTaskData for my bot
            //defaultSharkyBot.MicroTaskData[typeof(BurrowBlockExpansionsTask).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(BurrowDronesFromHarras).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(CreepTumorTask).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(ChangelingScoutTask).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(QueenCreepTask).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(QueenDefendTask).Name].Enable();
            //defaultSharkyBot.MicroTaskData[typeof(QueenInjectTask).Name].Enable();

            var sharkyExampleBot = babySharkBot.CreateBot();

            Settings.BaseDtosLoadedBeforeGameConnection = Settings.SerializeDataLoaded && Settings.MapDataLoaded;
            Console.WriteLine($"BabySharkBot: BaseDtos loaded before GameConnection opened={Settings.BaseDtosLoadedBeforeGameConnection}");

            // --seed=N (owner request 2026-10-23): explicit game random seed so
            // repeated self-launched single-player runs can roll different
            // spawns (without a seed SC2 reuses the same layout every game).
            var seedArg = args.FirstOrDefault(a => a.StartsWith("--seed=", StringComparison.OrdinalIgnoreCase));
            var gameSeed = -1;
            if (seedArg != null
                && int.TryParse(seedArg.Substring("--seed=".Length), out var parsedSeed)
                && parsedSeed >= 0)
            {
                gameSeed = parsedSeed;
                Console.WriteLine($"GameSeed ENABLED — random seed {gameSeed}");
            }

            // --t1test=N (owner spec 2026-10-24): T1-arrival test battery. Even N
            // rolls NW (seed 1), odd N rolls SE (seed 2), unless --seed is given
            // explicitly. Variant (N / 2) swaps the T1/T4/T5 startup books.
            var t1TestArg = args.FirstOrDefault(a => a.StartsWith("--t1test=", StringComparison.OrdinalIgnoreCase));
            if (t1TestArg != null
                && int.TryParse(t1TestArg.Substring("--t1test=".Length), out var parsedT1Test)
                && parsedT1Test >= 0
                && parsedT1Test <= 35)
            {
                Settings.T1TestNumber = parsedT1Test;
                if (gameSeed < 0)
                {
                    gameSeed = parsedT1Test % 2 == 0 ? 1 : 2;
                }
                Console.WriteLine($"T1TEST {parsedT1Test} ENABLED — variant {parsedT1Test / 2} seed {gameSeed} ({(parsedT1Test % 2 == 0 ? "NW" : "SE")})");
            }

            // --t4walk=N (owner test suite 2026-10-27 15:24): T4 mineral-walks
            // toward SA for N frames before the move to TB (the bump crossing
            // T1's SMH line). Sweep 9/10/11/12 to find the sweet spot.
            var t4WalkArg = args.FirstOrDefault(a => a.StartsWith("--t4walk=", StringComparison.OrdinalIgnoreCase));
            if (t4WalkArg != null
                && int.TryParse(t4WalkArg.Substring("--t4walk=".Length), out var parsedT4Walk)
                && parsedT4Walk >= 0)
            {
                Settings.T4WalkFrames = parsedT4Walk;
                Console.WriteLine($"T4WALK ENABLED — T4 mineral-walks {parsedT4Walk} frames before the TB bump move");
            }

            // --t4angle=D (owner test suite 2026-10-28 08:14): T4 STARTS with a
            // plain MOVE along its start -> SA heading rotated by D degrees
            // (0 = the old mineral-walk heading), switching to the TB move at
            // frame 8. Sweep -10/-5/0/+5/+10 around the heading.
            var t4AngleArg = args.FirstOrDefault(a => a.StartsWith("--t4angle=", StringComparison.OrdinalIgnoreCase));
            if (t4AngleArg != null
                && int.TryParse(t4AngleArg.Substring("--t4angle=".Length), out var parsedT4Angle)
                && parsedT4Angle >= -180
                && parsedT4Angle <= 180)
            {
                Settings.T4AngleDegrees = parsedT4Angle;
                Console.WriteLine($"T4ANGLE ENABLED — T4 starts with a MOVE rotated {parsedT4Angle} deg from the SA heading, TB move at frame 8");
            }

            // --t1angle=D (owner test 2026-11-04 20:31): rotate T1's start-line
            // direction by D degrees (+ = CCW in map coords) around its latched
            // start; --meetframe=N: the T1/T4 meet-switch frame (default 11).
            var t1AngleArg = args.FirstOrDefault(a => a.StartsWith("--t1angle=", StringComparison.OrdinalIgnoreCase));
            if (t1AngleArg != null
                && float.TryParse(t1AngleArg.Substring("--t1angle=".Length), out var parsedT1Angle)
                && parsedT1Angle >= -45f
                && parsedT1Angle <= 45f)
            {
                Settings.T1StartAngleDeg = parsedT1Angle;
                Console.WriteLine($"T1ANGLE ENABLED — T1 start line rotated {parsedT1Angle} deg (CCW +)");
            }
            var meetFrameArg = args.FirstOrDefault(a => a.StartsWith("--meetframe=", StringComparison.OrdinalIgnoreCase));
            if (meetFrameArg != null
                && int.TryParse(meetFrameArg.Substring("--meetframe=".Length), out var parsedMeetFrame)
                && parsedMeetFrame >= 5
                && parsedMeetFrame <= 20)
            {
                Settings.BumpMeetFrame = parsedMeetFrame;
                Console.WriteLine($"MEETFRAME ENABLED — T1/T4 meet switch at frame {parsedMeetFrame}");
            }

            // --smrthru=U (owner question 2026-11-05 15:27): SMR thru-distance sweep.
            var smrThruArg = args.FirstOrDefault(a => a.StartsWith("--smrthru=", StringComparison.OrdinalIgnoreCase));
            if (smrThruArg != null
                && float.TryParse(smrThruArg.Substring("--smrthru=".Length), out var parsedSmrThru)
                && parsedSmrThru >= 0f
                && parsedSmrThru <= 4f)
            {
                Settings.SmrThruUnitsOverride = parsedSmrThru;
                Console.WriteLine($"SMRTHRU ENABLED — SMR thru distance {parsedSmrThru}u");
            }

            // --staymin (owner spec 2026-11-05 15:47): steady-state harness —
            // every worker repeats only its first mineral on the {X,X}
            // self-pair SMH/SMR points forever; rotation chapters skipped.
            if (args.Any(a => string.Equals(a, "--staymin", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.StayMineralLoop = true;
                Console.WriteLine("STAYMIN ENABLED — every worker repeats its first mineral forever (self-pair SMH/SMR loop)");
            }

            // --smhcorner (owner spec 2026-11-06 15:21): for minerals whose SMR
            // direction is x-dominant (SB,BB,BA,YB,YA at SE), stand at the
            // "left point" — the SMR-facing side/corner of the stand
            // rectangle — instead of the measured face-midpoint SMH.
            if (args.Any(a => string.Equals(a, "--smhcorner", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.SmhCornerStand = true;
                Console.WriteLine("SMHCORNER ENABLED — x-dominant minerals stand at the SMR-facing left point of the footprint");
            }

            // Pattern B (owner spec 2026-11-07 05:47): under --staymin the four
            // second miners switch to the team A mineral after their first
            // B-mineral flip (T4->TA, T5->SA, Y5->BA, Y4->YA). ON by default
            // with --staymin; --nopatternb gives the pure stay-mineral control.
            if (args.Any(a => string.Equals(a, "--nopatternb", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternBMineralSwitch = false;
                Console.WriteLine("PATTERN-B DISABLED — second miners stay on their B minerals forever");
            }

            // --patterna (owner spec 2026-11-07 08:16 "Do Pattern A"): the four
            // extra workers stage at A minerals from the start (Sharky-style)
            // instead of mining B minerals first. Implies no Pattern B switch —
            // there is no B-mineral first set to switch from.
            if (args.Any(a => string.Equals(a, "--patterna", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternAStart = true;
                Settings.PatternBMineralSwitch = false;
                Console.WriteLine("PATTERN-A ENABLED — T5->TA, T4->SA, Y4->BA, Y5->YA from the start (Sharky-style)");
            }

            // --patternc (owner spec 2026-11-07 19:52): "mostly B pattern, but
            // send Y5 to SA" with per-trip rotation. Start: TA:T1, TB:T2+T4,
            // SA:T3+Y5, SB:S2+T5, BB:B2 (late), BA:Y3, YB:Y2+Y4, YA:Y1; then
            // the first miners on SA/SB/BB rotate right (T3: SA/SB alternating,
            // S2: SB/BB, B2: BB/BA from trip 2) and the B-pattern pairs repeat
            // twice before their second worker rotates (T4: TB,TB then TA/TB;
            // Y4: YB,YB then YA/YB). Every pair ends with 3 workers.
            if (args.Any(a => string.Equals(a, "--patternc", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternCRotation = true;
                Settings.PatternBMineralSwitch = false;
                Console.WriteLine("PATTERN-C ENABLED — Y5->SA; T3 SA/SB, S2 SB/BB, B2 BB/BA rotate right from trip 2; T4 TB,TB then TA/TB; Y4 YB,YB then YA/YB");
            }

            // --patternd (owner spec 2026-11-08 08:55): return-swap rotation —
            // Pattern A startups unchanged (bumps included), but from trip 2
            // the fast workers rotate onto the slow B minerals: T1 TA/TB,
            // T2 TB/TA, Y1 YA/YB, Y2 YB/YA, S2 SB/BB, B2 BB/SB; T4 stages SB
            // then alternates BB/SB; T3 solo SA; T5/Y5/Y3/Y4 pinned. Implies
            // Pattern A start; no Pattern B switch. Sim: ~f324 vs A's f334.
            if (args.Any(a => string.Equals(a, "--patternd", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.PatternDReturnSwap = true;
                Settings.PatternAStart = true;
                Settings.PatternBMineralSwitch = false;
                Console.WriteLine("PATTERN-D ENABLED — return-swap: T1 TA/TB, T2 TB/TA, Y1 YA/YB, Y2 YB/YA, S2 SB/BB, B2 BB/SB, T4 SB then BB/SB; T3 solo SA");
            }
            // --stepwindow=N (owner spec 2026-11-14 06:30): extend the
            // Debugger.Break() step-thru window to frame N.
            var stepWindowArg = args.FirstOrDefault(a => a.StartsWith("--stepwindow=", StringComparison.OrdinalIgnoreCase));
            if (stepWindowArg != null && int.TryParse(stepWindowArg.Substring("--stepwindow=".Length), out var parsedStepWindow) && parsedStepWindow > 0)
            {
                Settings.StepBreakWindowOverride = parsedStepWindow;
                Console.WriteLine($"STEP WINDOW OVERRIDE — Debugger.Break() window extended to f{parsedStepWindow}");
            }
            // --stepfrom=N (owner spec 2026-12-10 02:33): break every frame
            // from N onward, no stop frame (the f0..stepwindow opening window
            // is suppressed while this is set).
            var stepFromArg = args.FirstOrDefault(a => a.StartsWith("--stepfrom=", StringComparison.OrdinalIgnoreCase));
            if (stepFromArg != null && int.TryParse(stepFromArg.Substring("--stepfrom=".Length), out var parsedStepFrom) && parsedStepFrom >= 0)
            {
                Settings.StepBreakFromFrame = parsedStepFrom;
                Console.WriteLine($"STEP FROM OVERRIDE — Debugger.Break() every frame from f{parsedStepFrom}, no stop frame");
            }
            // --t2ret=N / --t2ext=U (owner spec 2026-11-22 11:04): T1 first-return
            // sweep — non-queued SMART Return at absolute frame N, JIT move-thru
            // extended U units toward the hatchery.
            var t2RetArg = args.FirstOrDefault(a => a.StartsWith("--t2ret=", StringComparison.OrdinalIgnoreCase));
            if (t2RetArg != null && int.TryParse(t2RetArg.Substring("--t2ret=".Length), out var parsedT2Ret))
            {
                Settings.T2ReturnFrame = parsedT2Ret;
                Console.WriteLine($"T2 RETURN SWEEP — SMART Return frame f{parsedT2Ret} (non-queued)");
            }
            var t2ExtArg = args.FirstOrDefault(a => a.StartsWith("--t2ext=", StringComparison.OrdinalIgnoreCase));
            if (t2ExtArg != null && float.TryParse(t2ExtArg.Substring("--t2ext=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedT2Ext))
            {
                Settings.T2MoveExt = parsedT2Ext;
                Console.WriteLine($"T2 RETURN SWEEP — move-thru extension {parsedT2Ext:F3}u toward hatchery");
            }
            // --t1queued (owner spec 2026-11-22 19:48): T1 queued-return test —
            // reachable 3.125 straight-line stand point + QUEUED SMART Return.
            if (args.Any(a => string.Equals(a, "--t1queued", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.T1QueuedReturn = true;
                Console.WriteLine("T1 QUEUED RETURN — reachable stand point + queued SMART Return");
            }
            // --t1stand=U (owner spec 2026-11-22 20:22): stand-radius sweep for
            // the queued-return point (default 3.125; 2.875 = rim contact).
            var t1StandArg = args.FirstOrDefault(a => a.StartsWith("--t1stand=", StringComparison.OrdinalIgnoreCase));
            if (t1StandArg != null && float.TryParse(t1StandArg.Substring("--t1stand=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedT1Stand))
            {
                Settings.T1StandOffset = parsedT1Stand;
                Console.WriteLine($"T1 STAND SWEEP — queued-return stand radius {parsedT1Stand:F3}");
            }
            // --t2line=N (owner spec 2026-11-22 22:04): T2 line test — post-flip
            // MOVE to a return-circle point + QUEUED SMART Return + QUEUED
            // SMART TA. 1=JIT bearing, 2=SMH bearing, 3=middle.
            var t2LineArg = args.FirstOrDefault(a => a.StartsWith("--t2line=", StringComparison.OrdinalIgnoreCase));
            if (t2LineArg != null && int.TryParse(t2LineArg.Substring("--t2line=".Length), out var parsedT2Line))
            {
                Settings.T2LineMode = parsedT2Line;
                Console.WriteLine($"T2 LINE TEST — mode {parsedT2Line} (1=JIT 2=SMH 3=middle, circle point + queued return + queued TA)");
            }
            // --t2retframe=N / --t2linedeep (owner spec 2026-11-22 22:04 pass 2):
            // non-queued SMART Return at absolute N / deep move-thru point.
            var t2LineRetArg = args.FirstOrDefault(a => a.StartsWith("--t2retframe=", StringComparison.OrdinalIgnoreCase));
            if (t2LineRetArg != null && int.TryParse(t2LineRetArg.Substring("--t2retframe=".Length), out var parsedT2LineRet))
            {
                Settings.T2LineRetFrame = parsedT2LineRet;
                Console.WriteLine($"T2 LINE TEST — NON-QUEUED SMART Return at f{parsedT2LineRet}");
            }
            if (args.Any(a => string.Equals(a, "--t2linedeep", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.T2LineDeep = true;
                Console.WriteLine("T2 LINE TEST — deep move-thru point (r-0.528, needs --t2retframe)");
            }
            // --t2linerad=U (pass 3): circle-point radius sweep for the queued shape.
            var t2LineRadArg = args.FirstOrDefault(a => a.StartsWith("--t2linerad=", StringComparison.OrdinalIgnoreCase));
            if (t2LineRadArg != null && float.TryParse(t2LineRadArg.Substring("--t2linerad=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedT2LineRad))
            {
                Settings.T2LineRadius = parsedT2LineRad;
                Console.WriteLine($"T2 LINE TEST — circle radius {parsedT2LineRad:F3}");
            }
            // --t1walkend=N (owner spec 2026-11-22 23:10): end 2-T1's corridor
            // mineral walk at absolute frame N instead of 108 — sooner exit =
            // solid-again collision window with 3-T2 near the deepest overlap.
            var t1WalkEndArg = args.FirstOrDefault(a => a.StartsWith("--t1walkend=", StringComparison.OrdinalIgnoreCase));
            if (t1WalkEndArg != null && int.TryParse(t1WalkEndArg.Substring("--t1walkend=".Length), out var parsedT1WalkEnd))
            {
                Settings.T1WalkEnd = parsedT1WalkEnd;
                Console.WriteLine($"T1 WALK EXIT SWEEP — mineral walk ends at f{parsedT1WalkEnd} (default 108)");
            }
            // --jitlog (owner spec 2026-11-14 14:36): JIT collision tracking,
            // log-only — flip ETAs, outbound ETAs vs occupancy, predicted
            // crossing frames.
            if (args.Any(a => string.Equals(a, "--jitlog", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.JitCollisionLog = true;
                Console.WriteLine("JIT COLLISION LOG — flip ETAs / occupancy / crossing predictions (log-only)");
            }
            // --jitact (owner go 2026-11-14 16:39): JIT action layer rule 1 —
            // redirect the closest outbound worker to a flipped mineral when
            // the predicted post-flip idle window exceeds --jitidle (def 25).
            if (args.Any(a => string.Equals(a, "--jitact", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.JitActionLayer = true;
                Settings.JitCollisionLog = true;
                Console.WriteLine("JIT ACTION LAYER — idle-window reassignment active");
            }
            var jitIdleArg = args.FirstOrDefault(a => a.StartsWith("--jitidle=", StringComparison.OrdinalIgnoreCase));
            if (jitIdleArg != null
                && int.TryParse(jitIdleArg.Substring("--jitidle=".Length), out var jitIdleFrames))
            {
                Settings.JitIdleThreshold = jitIdleFrames;
                Console.WriteLine($"JIT IDLE THRESHOLD — {jitIdleFrames}f");
            }

            // --nocolavoid (owner spec 2026-11-07 18:57: "every mineral walk to
            // avoid collision was unnecessary — disable worker aware collision
            // and test that"): hard-disable the collision-avoidance detour
            // service so crossings are resolved by the engine. Counter-test to
            // the 2026-10-12/14 design assumption that head-on Move pairs grind.
            if (args.Any(a => string.Equals(a, "--nocolavoid", StringComparison.OrdinalIgnoreCase)))
            {
                Settings.WorkerCollisionAvoidance = false;
                Console.WriteLine("COLLISION AVOIDANCE DISABLED — engine resolves all worker crossings");
            }

            // --suicide-role=NAME (owner spec 2026-10-28 08:14): the --suicide-end
            // trigger role — default T1; later Y1 when T1's first return is locked.
            var suicideRoleArg = args.FirstOrDefault(a => a.StartsWith("--suicide-role=", StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(suicideRoleArg))
            {
                Settings.EarlySuicideRole = suicideRoleArg.Substring("--suicide-role=".Length).Trim();
                Console.WriteLine($"SUICIDE ROLE — {Settings.EarlySuicideRole}");
            }

            // --suicide-200 (owner spec 2026-10-28 08:14): keep the OLD 200-mineral
            // bank trigger for later testing; --suicide-end alone now means the
            // role's first returned cargo (time-to-first-return metric).
            Settings.EarlySuicideOnRoleReturn = !args.Any(a => string.Equals(a, "--suicide-200", StringComparison.OrdinalIgnoreCase));

            // --gatelead=N (owner test suite 2026-10-28 08:51): fire T1's SMH
            // Smart N frames before SMH arrival. 0 = on-arrival (control).
            var gateLeadArg = args.FirstOrDefault(a => a.StartsWith("--gatelead=", StringComparison.OrdinalIgnoreCase));
            if (gateLeadArg != null
                && int.TryParse(gateLeadArg.Substring("--gatelead=".Length), out var parsedGateLead)
                && parsedGateLead >= 0
                && parsedGateLead <= 5)
            {
                Settings.SmhSmartGateLeadFrames = parsedGateLead;
                Console.WriteLine($"GATELEAD ENABLED — T1's SMH Smart fires {parsedGateLead} frames before SMH arrival");
            }

            // --t1trace (owner test suite 2026-10-28 08:51): per-frame T1
            // position/ability dump over relative frames 5-80.
            Settings.T1PositionTrace = args.Any(a => string.Equals(a, "--t1trace", StringComparison.OrdinalIgnoreCase));

            // --wpos (owner spec 2026-11-23 11:06): per-frame position dump for
            // every labeled worker — leg-speed audit (deceleration detection).
            Settings.WorkerPositionTrace = args.Any(a => string.Equals(a, "--wpos", StringComparison.OrdinalIgnoreCase));

            // --retlead=N (owner sweep 2026-11-23 12:51 "cobra kai sweep the
            // leg"): 3-T2's return move-thru pre-issued QUEUED N harvest frames
            // before the pickup edge. 0 = standard flip-frame move.
            var retLeadArg = args.FirstOrDefault(a => a.StartsWith("--retlead=", StringComparison.OrdinalIgnoreCase));
            if (retLeadArg != null && int.TryParse(retLeadArg.Substring("--retlead=".Length), out var retLeadFrames))
            {
                Settings.ReturnMoveLeadFrames = retLeadFrames;
                Console.WriteLine($"RETURN-LEAD ENABLED - 3-T2 return move-thru queued {retLeadFrames} harvest frames before the pickup edge");
            }

            // --retsmartdelay=M (owner sweep 2026-11-23): 3-T2's return MOVE
            // alone on the flip frame, SMART Return queued M frames later.
            var retSmartArg = args.FirstOrDefault(a => a.StartsWith("--retsmartdelay=", StringComparison.OrdinalIgnoreCase));
            if (retSmartArg != null && int.TryParse(retSmartArg.Substring("--retsmartdelay=".Length), out var retSmartFrames))
            {
                Settings.ReturnSmartDelayFrames = retSmartFrames;
                Console.WriteLine($"RETURN-SMART-DELAY ENABLED - 3-T2 SMART Return queued {retSmartFrames} frames after the flip-frame MOVE");
            }

            // --bumpviz (owner spec 2026-10-26 05:45): persistent per-frame debug
            // geometry for the bump-choreography discussion (both start locations).
            Settings.BumpChoreographyViz = args.Any(a => string.Equals(a, "--bumpviz", StringComparison.OrdinalIgnoreCase));
            Settings.BumpVizHarvestBands = args.Any(a => string.Equals(a, "--hbands", StringComparison.OrdinalIgnoreCase));
            if (Settings.BumpVizHarvestBands)
            {
                Console.WriteLine("HARVEST BANDS VIZ — 3 hatchery circles (min/mid/max stand distance) + markers at the 8 harvest stands");
            }
            if (Settings.BumpChoreographyViz)
            {
                Console.WriteLine("BUMPVIZ ENABLED — hatchery/mineral/telemetry guide overlay drawn every frame (both starts)");
            }

            // --live (owner request 2026-10-26 06:46 "make it live so that I can
            // step thru"): launch the single-player game in REAL-TIME mode — the
            // simulation advances at human pace and the SC2 client can pause it,
            // instead of the bot driving every frame at max speed.
            var liveMode = args.Any(a => string.Equals(a, "--live", StringComparison.OrdinalIgnoreCase));
            if (liveMode)
            {
                Console.WriteLine("LIVE MODE ENABLED — real-time game, pause/step from the SC2 client");
            }

            var myRace = Race.Zerg;
            // Spawn guard removed 2026-10-20 (owner directive "Turn NW Start back
            // on"): NW and SE games both run in self-launched single-player games.
            if (args.Length == 0 || !hasLadderArgsEarly)
            {
                gameConnection.RunSinglePlayer(sharkyExampleBot, @randomMap, myRace, Race.Zerg, Difficulty.CheatInsane, AIBuild.RandomBuild, randomSeed: gameSeed, botName: botName, realTime: liveMode).Wait();
            }
            else
            {
                gameConnection.RunLadder(sharkyExampleBot, myRace, args, botName: botName).Wait();
            }

            var miningManager = babySharkBot.Managers.OfType<BabySharkMiningManager>().FirstOrDefault();
            // --flip68build rewrites the teal four's AssignedWorkers routes in
            // memory — never persist that harness-only mutation into the cached dat.
            if (Settings.Flip68BuildMode)
            {
                Console.WriteLine("BabySharkBot: FLIP68 active — skipping BaseDtos dat save so the cached dat stays clean.");
            }
            else
            {
                WriteBaseDataSnapshot(mapNameForData, miningManager?.CurrentMapData);
            }
        }

        private static bool IsHarnessArg(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                return false;
            }
            if (string.Equals(arg, "--suicide-end", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--no-spawn-guard", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--bumpviz", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--hbands", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--live", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--flip68build", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--flip68nw", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patterna", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternanw", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternjit", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternjitnw", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternjitstay", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaretinside", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternalead2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternastand1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternastand2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternahalf1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternahalf2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestfar1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestfar2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestaim", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestclosest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestwest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaharvestwestsmart", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternaburst", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternasplit", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--stairstep", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--blackrockswteal", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsopening", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsdrone150", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brst1pastegg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspooldrone", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsopenings3mh", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsworker1083", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsopenings3mhsteady", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brswalk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmove=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst2=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst2t=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst2walk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst2burst=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbstand=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbang=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbsmart=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbsmart2=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstasmart=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstasmart2=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstasmartflip=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstasmartreturn=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsretdist=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbsmartflip=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brssuicide=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbthru=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbthruframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbthruang=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsathru=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsathruang=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsathruframe=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsflip", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brstbchain", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brstachain", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstachaindepth=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbchaindepth=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbface=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstaface=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsfacehf=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsfacedist=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsnodecel", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsgatetol=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst1walkgate=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsloop", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brst2rotate", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsrotate", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brst3", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst3move=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspoolclear=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspoolretd=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst3gatherdelay=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool3", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst3pooldelay=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspool3pingather=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool340", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool388", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspool388holdfloor=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspool388pingather=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspool388pindepth=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool388pinearly", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13t4keep", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool388t1build", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool388t3late", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsstaydronefirst", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brst4gas", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmhprobe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12bank=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12buildbank=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12thrudepth=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12past", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brss2ta", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12b1", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1from=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1aimn=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1retframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1exite=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1exitn=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12b1thrframe=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12s3", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12s3from=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12s3east=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12s3north=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12s3retframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsmh12s3thrframe=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12pooldrone", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsmh12pooldroneearly", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brs14t4walkframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brs14t4movframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brs14t4smartframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brssapindepth=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brspool388stay", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brspool340pinret=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13pool", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw4walk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw4farwalk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw4samove=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13t4", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13t4cancel", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brs13t4cancelat=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13t4cycle", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsrace", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsracewalk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsraceburst=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brss2sb", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss2thrudepth=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss2thrudeg=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsw5hug", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brss1egg", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss1eggp=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss1egggate=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brss3t2", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss3t2p=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss3t2walk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brss3t2burst=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brst4rallyprobe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbegg=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbeggwalk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbeggeast=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbegggate=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brstbeggne", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbeggned=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brstbeggnep=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brst3walk", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5burst=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5park=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5race=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brs7race=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5stage=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5hugx=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw5hugy=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw7park=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsb1bb", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsb1walk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsb1burst=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsb2hugy=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsb2hugx=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsb2race", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsw7sa", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brslabeltest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brsfarprobe", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsw7bump=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--brs13morph", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsgatherhf=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--brsaim=", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            // --bump-test=N / --bump-angle=X (=value form so the value token never
            // leaks into the ladder-args check).
            return arg.StartsWith("--bump-test=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--bump-angle=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--seed=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t1test=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t4walk=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t4angle=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t1angle=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--meetframe=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--smrthru=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--s3burst=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--s3walkba", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--s3smarttol=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--suicide-role=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--gatelead=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--suicide-200", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--staymin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--smhcorner", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--nopatternb", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patterna", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternc", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--patternd", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--nocolavoid", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--t1trace", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--wpos", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--naturaltest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--smsweep", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--smstage", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--smhandoff", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--f0test", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--f0gate=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--stepwindow=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--stepfrom=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--jitlog", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--jitact", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--jitidle=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--f0nobump", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--f0return=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--f0switch=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--f0switchctl", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--f0t1via=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--f0y1via=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--smminerals=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--smradius=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--smbearing=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t2ret=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t2ext=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--t1queued", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t1stand=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t2line=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t2retframe=", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--t2linedeep", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t2linerad=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--t1walkend=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--retlead=", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--retsmartdelay=", StringComparison.OrdinalIgnoreCase);
        }

        private static string SanitizeMapNameForFilename(string map)
        {
            if (string.IsNullOrWhiteSpace(map))
            {
                return "unknown_map";
            }

            var invalid = Path.GetInvalidFileNameChars();
            var chars = map.Select(c => Array.IndexOf(invalid, c) >= 0 ? '_' : c).ToArray();
            return new string(chars).Trim();
        }

        private static void ConfigureRlModes(string[] args)
        {
            var hasRecordFlag = args.Any(a => string.Equals(a, "--record", StringComparison.OrdinalIgnoreCase));
            var hasTrainFlag = args.Any(a => string.Equals(a, "--train", StringComparison.OrdinalIgnoreCase));
            var hasEvaluateFlag = args.Any(a => string.Equals(a, "--evaluate", StringComparison.OrdinalIgnoreCase));

            var modelExists = File.Exists(Settings.RLModelPath);
            var metadataExists = File.Exists(Settings.RLMetadataPath);
            var trainingDataExists = Directory.Exists(Settings.RLTrainingDataPath);

            Settings.EnableImitationRecording = hasRecordFlag;
            Settings.EnableTraining = hasTrainFlag && trainingDataExists;
            Settings.EnableRLInference = (hasTrainFlag || hasEvaluateFlag || modelExists) && modelExists && metadataExists;

            // Autorun test harness (owner request 2026-10-17 22:41): end the
            // game at the 200-mineral bank so the optimization loop can restart.
            // 2026-11-05 (owner spec 15:47 "Suicide at 200 bank"): --suicide-200
            // alone now also enables the harness — previously it only flipped the
            // trigger selection and never ended anything by itself.
            Settings.EarlySuicideTestEnd = args.Any(a => string.Equals(a, "--suicide-end", StringComparison.OrdinalIgnoreCase)
                || string.Equals(a, "--suicide-200", StringComparison.OrdinalIgnoreCase));
            if (Settings.EarlySuicideTestEnd)
            {
                Console.WriteLine(Settings.EarlySuicideOnRoleReturn
                    ? "EarlySuicideTestEnd ENABLED — when T1 AND Y1 have both returned their first cargo the pool is cancelled and all workers attack our own hatchery"
                    : "EarlySuicideTestEnd ENABLED (200 mode) — at 200 minerals the pool is cancelled and all workers attack our own hatchery");
            }

            // Bump test harness (owner spec 2026-10-18; frame-schedule choreography
            // 2026-10-20): --bump-test=1|2|3 selects the opening configuration —
            // mode 1 = no-help baseline (helpers mineral-walk at frame 0); modes
            // 0/2/3 = the frame-schedule choreography (T4/T5 mineral-walk SA, Y4/B2
            // SB for frames 0-5, then all four follow T1/Y1's live position every
            // frame 6-18, mineral-walk SB at frame 19, and stage on their own B
            // mineral at frame 25) — mode 0 is the default, so no flag is needed.
            // --bump-angle=degrees is the retired stand-point rotation knob (now
            // inert). Both are single-player harness flags (=value form so the
            // ladder-arg filter above can recognize them).
            var bumpTestArg = args.FirstOrDefault(a => a.StartsWith("--bump-test=", StringComparison.OrdinalIgnoreCase));
            if (bumpTestArg != null
                && int.TryParse(bumpTestArg.Substring("--bump-test=".Length), out var bumpTestMode)
                && bumpTestMode >= 1 && bumpTestMode <= 3)
            {
                Settings.BumpTestMode = bumpTestMode;
                Console.WriteLine($"BumpTestMode ENABLED — mode {bumpTestMode} opening configuration");
            }
            else
            {
                // Always print the effective mode: mode 0 (no flag) IS the
                // frame-schedule choreography now (owner directive 2026-10-20
                // 19:03) — T4/T5 target SA frames 0-5 then follow T1 from
                // frame 6. Only mode 1 (--bump-test=1) keeps the no-help
                // baseline opening.
                Console.WriteLine($"BumpTestMode = {Settings.BumpTestMode} (0/2/3 = frame-schedule choreography; 1 = no-help baseline)");
            }
            var bumpAngleArg = args.FirstOrDefault(a => a.StartsWith("--bump-angle=", StringComparison.OrdinalIgnoreCase));
            if (bumpAngleArg != null
                && float.TryParse(bumpAngleArg.Substring("--bump-angle=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bumpAngleDegrees))
            {
                Settings.BumpAngleDegrees = bumpAngleDegrees;
                Console.WriteLine($"BumpAngleDegrees ENABLED — {bumpAngleDegrees:F1}° bumper stand-point rotation");
            }

            if (hasTrainFlag && !trainingDataExists)
            {
                Console.WriteLine($"RL disabled: missing training data folder '{Settings.RLTrainingDataPath}'");
            }

            if (!modelExists || !metadataExists)
            {
                Console.WriteLine($"RL inference disabled: modelExists={modelExists}, metadataExists={metadataExists}");
            }

            Console.WriteLine($"RL mode: record={Settings.EnableImitationRecording}, train={Settings.EnableTraining}, inference={Settings.EnableRLInference}");
        }

        private static void DumpMapDataToJson(string mapName)
        {
            var safeMapName = SanitizeMapNameForFilename(mapName);
            var dataFolder = Path.Combine(Directory.GetCurrentDirectory(), "data", "base");
            var versionPath = Path.Combine(dataFolder, $"{safeMapName}.Version{Settings.SpeedMiningCacheVersion}.dat");
            var outputPath = Path.Combine(dataFolder, $"{safeMapName}.dump.json");
            Console.WriteLine($"--dump-dat: reading {versionPath}");
            var bytes = File.ReadAllBytes(versionPath);
            var data = MemoryPackSerializer.Deserialize<MawBaseLocationData>(bytes);
            if (data == null)
            {
                Console.WriteLine("--dump-dat: deserialize returned null");
                return;
            }
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(outputPath, json);
            Console.WriteLine($"--dump-dat: wrote {outputPath} ({json.Length} chars)");
        }

        private static void ApplyDatAdjustments(string mapName, string adjustmentsPath)
        {
            var safeMapName = SanitizeMapNameForFilename(mapName);
            var dataFolder = Path.Combine(Directory.GetCurrentDirectory(), "data", "base");
            var versionPath = Path.Combine(dataFolder, $"{safeMapName}.Version{Settings.SpeedMiningCacheVersion}.dat");
            var backupPath = versionPath + ".bak";
            Console.WriteLine($"--apply-dat: reading {versionPath}");
            var bytes = File.ReadAllBytes(versionPath);
            var data = MemoryPackSerializer.Deserialize<MawBaseLocationData>(bytes);
            if (data == null)
            {
                Console.WriteLine("--apply-dat: deserialize returned null");
                return;
            }

            var doc = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(adjustmentsPath));
            var adjustments = doc["Adjustments"] as Newtonsoft.Json.Linq.JArray;
            if (adjustments == null)
            {
                Console.WriteLine("--apply-dat: no Adjustments array in " + adjustmentsPath);
                return;
            }

            foreach (var adj in adjustments)
            {
                var startIndex = (int)adj["StartIndex"];
                var label = (string)adj["MineralLabel"];
                // Optional absolute SM-point override (measured telemetry). When
                // SmHarvestX/SmHarvestY and/or SmReturnX/SmReturnY are present the
                // stored SmHarvestPoint/SmReturnPoint are set absolutely (Z is
                // preserved); HarvestPoint/ReturnPoint are NOT touched.
                if (adj["SmHarvestX"] != null || adj["SmReturnX"] != null)
                {
                    ApplySmPointOverride(data, startIndex, label, adj);
                }
                // Legacy harvest-shift (delta-moves SmHarvestPoint with it).
                if (adj["NewX"] != null && adj["NewY"] != null)
                {
                    ApplyHarvestShift(data, startIndex, label, (float)adj["NewX"], (float)adj["NewY"]);
                }
            }

            File.Copy(versionPath, backupPath, overwrite: true);
            var updated = MemoryPackSerializer.Serialize(data);
            File.WriteAllBytes(versionPath, updated);
            Console.WriteLine($"--apply-dat: backed up to {backupPath}");
            Console.WriteLine($"--apply-dat: wrote updated {versionPath} ({updated.Length} bytes)");
        }

        // Shifts every stored harvest coordinate for one mineral at one start to
        // the measured stop position. The SmHarvestPoint (small/standoff point)
        // keeps its existing offset from HarvestPoint by shifting by the same
        // delta, so whatever geometry convention produced the dat is preserved.
        private static void ApplyHarvestShift(MawBaseLocationData data, int startIndex, string label, float newX, float newY)
        {
            var total = 0;

            OrderedMineral MatchOrderedMineral(IEnumerable<OrderedMineral> minerals)
            {
                return minerals?.FirstOrDefault(m => string.Equals(m?.FinalLabel, label, StringComparison.OrdinalIgnoreCase));
            }

            void ShiftPair(Vector2Dto harvest, Vector2Dto smHarvest)
            {
                if (harvest == null)
                {
                    return;
                }
                var dx = newX - harvest.X;
                var dy = newY - harvest.Y;
                if (Math.Abs(dx) < 0.0005f && Math.Abs(dy) < 0.0005f)
                {
                    return;
                }
                harvest.X = newX;
                harvest.Y = newY;
                if (smHarvest != null)
                {
                    smHarvest.X += dx;
                    smHarvest.Y += dy;
                }
                total++;
            }

            // 1. Canonical ordered minerals.
            if (startIndex >= 0 && startIndex < (data.OrderedMainMinerals?.Count ?? 0))
            {
                var m = MatchOrderedMineral(data.OrderedMainMinerals[startIndex]);
                if (m != null)
                {
                    ShiftPair(m.HarvestPoint, m.SmHarvestPoint);
                }
            }

            // 2. Mineral cargo points — matched by unit tag when present, else by
            //    resource position (persisted cargo rows have UnitTag 0 on some
            //    schema versions, so position is the reliable key).
            if (startIndex >= 0 && startIndex < (data.OrderedMainMinerals?.Count ?? 0))
            {
                var m = MatchOrderedMineral(data.OrderedMainMinerals[startIndex]);
                if (m != null && startIndex < (data.MainMineralCargoPoints?.Count ?? 0))
                {
                    var cargoList = data.MainMineralCargoPoints[startIndex];
                    var cp = cargoList?.FirstOrDefault(c => c?.UnitTag != 0 && c.UnitTag == m.UnitTag);
                    if (cp == null && m.Position != null)
                    {
                        cp = cargoList?.FirstOrDefault(c =>
                            c?.ResourcePosition != null
                            && Math.Abs(c.ResourcePosition.X - m.Position.X) <= 0.001f
                            && Math.Abs(c.ResourcePosition.Y - m.Position.Y) <= 0.001f);
                    }
                    if (cp != null)
                    {
                        ShiftPair(cp.HarvestPoint, cp.SmHarvestPoint);
                    }
                }
            }

            // 3. Mining target cross-table routes (ResourceLabel == destination mineral).
            if (startIndex >= 0 && startIndex < (data.MiningTargetCrossTables?.Count ?? 0))
            {
                var table = data.MiningTargetCrossTables[startIndex];
                foreach (var route in table?.Routes?.SelectMany(r => r ?? new List<MiningTargetDto>()) ?? Enumerable.Empty<MiningTargetDto>())
                {
                    if (route == null)
                    {
                        continue;
                    }
                    if (string.Equals(route.ResourceLabel, label, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(route.ToResourceLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        ShiftPair(route.HarvestPoint, route.SmHarvestPoint);
                    }
                }
            }

            // 4. Assigned-worker mining targets.
            if (startIndex >= 0 && startIndex < (data.AssignedWorkers?.Count ?? 0))
            {
                foreach (var target in data.AssignedWorkers[startIndex]?.SelectMany(w => w?.MiningTargets ?? new List<MiningTargetDto>()) ?? Enumerable.Empty<MiningTargetDto>())
                {
                    if (target == null)
                    {
                        continue;
                    }
                    if (string.Equals(target.ResourceLabel, label, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(target.ToResourceLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        ShiftPair(target.HarvestPoint, target.SmHarvestPoint);
                    }
                }
            }

            // 5. Team patch assignment mineral copies.
            if (startIndex >= 0 && startIndex < (data.TeamPatchAssignments?.Count ?? 0))
            {
                foreach (var m in data.TeamPatchAssignments[startIndex]?.SelectMany(a => a?.Minerals ?? new List<OrderedMineral>()) ?? Enumerable.Empty<OrderedMineral>())
                {
                    if (m != null && string.Equals(m.FinalLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        ShiftPair(m.HarvestPoint, m.SmHarvestPoint);
                    }
                }
            }

            Console.WriteLine($"--apply-dat: start={startIndex} {label} -> ({newX:F3},{newY:F3}) [{total} coordinate pairs shifted]");
        }

        // Absolute override of the stored SM harvest/return points from measured
        // telemetry (owner spec 2026-10-28: "SM Harvest is on the Mineral
        // footprint. T1 Starts very near SM Return Cargo."). Only
        // SmHarvestPoint/SmReturnPoint are written (X/Y; Z preserved) —
        // HarvestPoint/ReturnPoint keep their existing footprint geometry.
        private static void ApplySmPointOverride(MawBaseLocationData data, int startIndex, string label, Newtonsoft.Json.Linq.JToken adj)
        {
            var total = 0;

            void SetPair(Vector2Dto smHarvest, Vector2Dto smReturn)
            {
                if (smHarvest != null && adj["SmHarvestX"] != null && adj["SmHarvestY"] != null)
                {
                    smHarvest.X = (float)adj["SmHarvestX"];
                    smHarvest.Y = (float)adj["SmHarvestY"];
                    total++;
                }
                if (smReturn != null && adj["SmReturnX"] != null && adj["SmReturnY"] != null)
                {
                    smReturn.X = (float)adj["SmReturnX"];
                    smReturn.Y = (float)adj["SmReturnY"];
                    total++;
                }
            }

            // 1. Canonical ordered minerals.
            if (startIndex >= 0 && startIndex < (data.OrderedMainMinerals?.Count ?? 0))
            {
                var m = data.OrderedMainMinerals[startIndex]
                    ?.FirstOrDefault(mm => string.Equals(mm?.FinalLabel, label, StringComparison.OrdinalIgnoreCase));
                if (m != null)
                {
                    SetPair(m.SmHarvestPoint, m.SmReturnPoint);
                }
            }

            // 2. Mineral cargo points — matched by unit tag when present, else by
            //    resource position (same keys as ApplyHarvestShift).
            if (startIndex >= 0 && startIndex < (data.OrderedMainMinerals?.Count ?? 0)
                && startIndex < (data.MainMineralCargoPoints?.Count ?? 0))
            {
                var m = data.OrderedMainMinerals[startIndex]
                    ?.FirstOrDefault(mm => string.Equals(mm?.FinalLabel, label, StringComparison.OrdinalIgnoreCase));
                var cargoList = data.MainMineralCargoPoints[startIndex];
                var cp = m != null
                    ? cargoList?.FirstOrDefault(c => c?.UnitTag != 0 && c.UnitTag == m.UnitTag)
                    : null;
                if (cp == null && m?.Position != null)
                {
                    cp = cargoList?.FirstOrDefault(c =>
                        c?.ResourcePosition != null
                        && Math.Abs(c.ResourcePosition.X - m.Position.X) <= 0.001f
                        && Math.Abs(c.ResourcePosition.Y - m.Position.Y) <= 0.001f);
                }
                if (cp != null)
                {
                    SetPair(cp.SmHarvestPoint, cp.SmReturnPoint);
                }
            }

            // 3. Mining target cross-table routes.
            if (startIndex >= 0 && startIndex < (data.MiningTargetCrossTables?.Count ?? 0))
            {
                var table = data.MiningTargetCrossTables[startIndex];
                foreach (var route in table?.Routes?.SelectMany(r => r ?? new List<MiningTargetDto>()) ?? Enumerable.Empty<MiningTargetDto>())
                {
                    if (route == null)
                    {
                        continue;
                    }
                    if (string.Equals(route.ResourceLabel, label, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(route.ToResourceLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        SetPair(route.SmHarvestPoint, route.SmReturnPoint);
                    }
                }
            }

            // 4. Assigned-worker mining targets.
            if (startIndex >= 0 && startIndex < (data.AssignedWorkers?.Count ?? 0))
            {
                foreach (var target in data.AssignedWorkers[startIndex]?.SelectMany(w => w?.MiningTargets ?? new List<MiningTargetDto>()) ?? Enumerable.Empty<MiningTargetDto>())
                {
                    if (target == null)
                    {
                        continue;
                    }
                    if (string.Equals(target.ResourceLabel, label, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(target.ToResourceLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        SetPair(target.SmHarvestPoint, target.SmReturnPoint);
                    }
                }
            }

            // 5. Team patch assignment mineral copies.
            if (startIndex >= 0 && startIndex < (data.TeamPatchAssignments?.Count ?? 0))
            {
                foreach (var m in data.TeamPatchAssignments[startIndex]?.SelectMany(a => a?.Minerals ?? new List<OrderedMineral>()) ?? Enumerable.Empty<OrderedMineral>())
                {
                    if (m != null && string.Equals(m.FinalLabel, label, StringComparison.OrdinalIgnoreCase))
                    {
                        SetPair(m.SmHarvestPoint, m.SmReturnPoint);
                    }
                }
            }

            Console.WriteLine($"--apply-dat: start={startIndex} {label} SM override [{total} SM points set]"
                + (adj["SmHarvestX"] != null ? $" smH=({(float)adj["SmHarvestX"]:F3},{(float)adj["SmHarvestY"]:F3})" : "")
                + (adj["SmReturnX"] != null ? $" smR=({(float)adj["SmReturnX"]:F3},{(float)adj["SmReturnY"]:F3})" : ""));
        }

        private static void WriteBaseDataSnapshot(string mapName, MawBaseLocationData mapData)
        {
            if (mapData == null)
            {
                Console.WriteLine("BabySharkBot: no BaseDtos data was available to write.");
                return;
            }

            var safeMapName = SanitizeMapNameForFilename(mapName);
            var outputDirectory = Path.Combine(AppContext.BaseDirectory, "data", "base");
            Directory.CreateDirectory(outputDirectory);

            var outputPath = Path.Combine(outputDirectory, $"{safeMapName}.Version{Settings.SpeedMiningCacheVersion}.dat");
            using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            MemoryPackSerializer.SerializeAsync(outputStream, mapData).GetAwaiter().GetResult();
            Console.WriteLine($"BabySharkBot: wrote BaseDtos MemoryPack data to {outputPath}");
        }
    }
}
