using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SC2APIProtocol;
using Sharky;
using Sharky.DefaultBot;
using BabySharkBot.Services;
using BabySharkBot.Setup;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern JIT stay f166" (owner spec 2026-11-27 11:08):
    /// a copy of the Magannatha SE Pattern JIT champion f166 profile with one
    /// test change — ALL workers REMAIN on the mineral they start on and
    /// speed-mine it forever (2 book-driven workers per A mineral, 1 per B —
    /// the Pattern A steady state). Suicide gate moved to 350 bank (owner
    /// 2026-11-27 12:02; the rest of the family keeps 200). No JIT A/B
    /// alternation
    /// (AlternateAbMinerals off), no T1 return chain onto TB
    /// (UseT1ReturnChainTest off), no first-return stop bump / role-3
    /// press-pin (JitFirstReturnBump / UseJitRole3PressPin off — their books
    /// move T1 to TB after the first TA return). Legs keep the champion
    /// knowledge: return move-thru + team corridor (inherited from the JIT
    /// build) and the 11-19 harvest move-thru + onset-1 SMART on every
    /// re-engage leg (UseHarvestMoveThru on).
    /// Pair-up (owner 2026-11-27 12:52): 6-S2 mines SB once, returns cargo,
    /// then pairs with 3-T2 on TB; 8-B2 mines BB once, returns, then pairs
    /// with 9-Y2 on YB. Per the 2026-11-27 14:39 directive (no leaving the
    /// assigned mineral, no wandering, no conflicting re-commands) both
    /// members of each pair run the PARK-AND-POUNCE loop: after each
    /// deposit a plain MOVE parks the worker ORDERLESS at the face (the
    /// engine never re-paths an orderless worker), then one arrival-gated
    /// SMART whose send gate fires at the incumbent's 32nd harvest frame —
    /// inside the engine's ~15f re-path window, with zero post-release walk
    /// (pjitstay4's harvest-thru loop bounced workers to the freed home
    /// mineral because its 18-20f walk outlasted that timer). The 8
    /// non-pair workers keep the harvest-thru loop.
    ///
    /// CSV (owner spec 2026-11-27 11:08): the mineral-rate CSV in the
    /// BuildIne/TwelvePoolBuild format (same columns), written to
    /// data/mining_tests under the process working directory — under Visual
    /// Studio that is bin\Debug\net9.0\data\mining_tests. Per-build copy of
    /// the logger, matching the existing convention (BuildIne, BuildTest,
    /// TwelvePoolBuild each carry their own); TestNumber defaults to 166 so
    /// stay-test files sort apart from the BuildIne runs.
    /// </summary>
    public class MagannathaSePatternJitStayBuild : MagannathaSePatternJitBuild
    {
        public MagannathaSePatternJitStayBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        // owner spec 2026-11-27 11:08 (stay test): no A/B alternation, no T1
        // chain onto TB, no bump/pin openings — every worker speed-mines the
        // mineral it starts on.
        protected override bool AlternateAbMinerals => false;
        protected override bool UseT1ReturnChainTest => false;
        protected override bool JitFirstReturnBump => false;
        protected override bool UseJitRole3PressPin => false;
        // owner spec 2026-11-27 11:08 "The Legs must be Optimum ... All our
        // best knowledge applies": the proven 11-19 harvest move-thru +
        // onset-1 SMART on every loop re-engage leg.
        protected override bool UseHarvestMoveThru => true;

        // owner spec 2026-11-27 12:02 "Change the suicide to 350 bank": this
        // test ends when the mineral bank reaches 350 (the rest of the flip68
        // family keeps the 200 gate).
        protected override int SuicideBankMinerals => 350;

        // owner spec 2026-11-27 12:52: 6-S2 and 8-B2 mine their B mineral
        // once, return cargo, then pair up — S2 with 3-T2 on TB, B2 with
        // 9-Y2 on YB — with busy-mineral coordination so nobody wanders.
        protected override bool UseStayPairUpSwap => true;

        // owner spec 2026-11-29 17:08 (screenshot: S2 circled south of the
        // hatchery on the TB-line return — "NO Not SMR", the SMR dock marked
        // on the mineral-side rim): the TB-SmReturnPoint line swings S2
        // around the hatchery (the straight line passes 0.36u off the
        // hatchery center, the engine re-paths it the long way) and the
        // f92 NW-TA walk + f100 west-side SMART Return docks from the WRONG
        // side. S2's first SB return is the standard SMR cycle leg instead
        // (AppendCycle: flip-edge thru move at cruise, arrival gate, dock on
        // SB's SmReturnPoint + queued SMART Return) — S3/S1 are parked on SA
        // by f68, 1.9u clear of the SMR line, so no NW dodge is needed.
        // Supersedes the 2026-11-27 15:17/19:00/21:19 NW-walk return specs.
        protected override bool UseS2NwWalkReturn => false;

        // owner spec 2026-11-27 15:38: "f106 Mineral Walk 7-B1 to BA, then
        // Coordinate with 11-B3 for BA" — B1's first re-engage is the f106
        // mineral walk to BA, then the park-and-pounce pair loop on BA.
        protected override bool UseB1BaCoordinate => true;

        // owner spec 2026-11-27 16:06 ("Yes fix the other from wondering
        // off"): every remaining harvest-thru loop worker (1-T3, 2-T1, 4-S3,
        // 5-S1, 10-Y1, 11-B3, 12-Y3) runs the park-and-pounce loop on its
        // home mineral — no worker ever leaves its assigned mineral.
        protected override bool UseStayParkPounceLoops => true;

        // owner spec 2026-11-29 19:19: "When S1 returns to SA we want to pin
        // and Burst S3 into SB's Return line so that S3 will either return
        // 200 bank or pin and burst S2 at SB and S2 does the Pin and Burst
        // of the 200 bank" — S1's SA loop pins & bursts every S3 flip; S3's
        // third set detours onto SB's stand to pin S2's f299 flip, so S2's
        // third SB return (the deposit that crosses the 200 bank) launches
        // at full cruise.
        protected override bool UseS3SbCascade => true;

        // owner spec 2026-11-27 20:43 "Please change the returns to the
        // Speed mining returns": every cycle return leg runs the proven
        // staymin SMR shape (thru the measured SmReturnPoint at cruise,
        // arrival gate, dock on the SMR + queued Return) instead of the
        // corridor/3.125-line aim point.
        protected override bool UseSpeedMiningReturns => true;

        // owner spec 2026-11-28 06:27: "Change 5-S1 frame 0 Move to 2W/1uN
        // of starting position. 4-S3 Mineral Walk to BB. Have S1 pin and
        // Burst S3 off the Hatchery so that S3 can mine SA asap" — S1's f0
        // move drives 2W/1N onto the hatchery rim (the pin wall); S3 opens
        // with the f0 BB mineral walk phasing east, and the burst-frame MOVE
        // to SA's move-thru point at the S1 crossing kicks it south off the
        // hatchery so it takes SA's first-miner seat.
        protected override bool UseS1PinS3BbLaunch => true;
        protected override float S1StartSouth => 0f;
        protected override float S1StartNorth => 1f;

        // --- Mineral-rate CSV (BuildIne format, per-build copy convention) ---
        public int TestNumber { get; set; } = 166;
        private string _logFile;
        private bool _logFileResolved;
        readonly object _logLock = new object();
        int _prevMinerals = -1;
        int _initialMinerals = -1;
        int _initialFrame = 0;
        bool _initialRecordWritten = false;
        private bool _frameZeroContentsCaptured;
        private int _frameZeroWorkerCount;
        private readonly int[] _frameZeroMineralContents = new int[8];
        private readonly Dictionary<ulong, int> _frameZeroContentsByTag = new Dictionary<ulong, int>();
        private readonly Dictionary<string, int> _frameZeroContentsByPosition = new Dictionary<string, int>();
        private bool _frameZeroObservationCaptured;
        // Owner request 2026-11-08 16:32: the "Woke Label" CSV column — the
        // label(s) of the worker(s) who returned cargo on the row's frame,
        // space-separated. Tracked from the carry buffs (271/272)
        // true->false edges; tags map to team labels through the
        // assigned-workers table.
        private readonly Dictionary<ulong, bool> _prevCarryingByTag = new Dictionary<ulong, bool>();

        // The CSV is named lazily on first write so the NW/SE start-location tag
        // (resolved in OnStart, after this constructor runs) can be included in the name.
        private void EnsureLogFile()
        {
            if (_logFileResolved)
            {
                return;
            }
            _logFileResolved = true;
            try
            {
                var folder = Path.Combine(Directory.GetCurrentDirectory(), "data", "mining_tests");
                Directory.CreateDirectory(folder);
                var tag = MiningTestLogNaming.TagForFileName();
                _logFile = Path.Combine(folder, $"mining_test_{TestNumber}{tag}_{DateTime.Now:yyyyMMddHHmmss}.csv");

                if (!File.Exists(_logFile))
                {
                    File.WriteAllText(_logFile, "Loaded,TimestampUTC,GameSeconds,Minerals,Frame,Woke Label,Worker.Count,M[1].content,M[2].content,M[3].content,M[4].content,M[5].content,M[6].content,M[7].content,M[8].content" + Environment.NewLine);
                }
            }
            catch
            {
                _logFile = null;
            }
        }

        public override void OnStart(int frame)
        {
            base.OnStart(frame);
            _prevMinerals = -1;
            _initialMinerals = -1;
            _initialFrame = 0;
            _initialRecordWritten = false;
            _frameZeroContentsCaptured = false;
            _frameZeroObservationCaptured = false;
            _frameZeroWorkerCount = 0;
            Array.Clear(_frameZeroMineralContents, 0, _frameZeroMineralContents.Length);
            _frameZeroContentsByTag.Clear();
            _frameZeroContentsByPosition.Clear();
            _prevCarryingByTag.Clear();
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            var actions = base.OnFrame(observation);

            if (observation?.Observation != null && MacroData != null)
            {
                if (!_frameZeroObservationCaptured && MacroData.Frame >= 0)
                {
                    CaptureFrameZeroObservation(observation);
                }
                if (!_frameZeroContentsCaptured)
                {
                    TryResolveFrameZeroMineralContents();
                }

                // record mineral changes for spreadsheet (BuildIne semantics:
                // one row per bank-minerals change, plus the frame-zero row):
                var returnedLabels = DetectReturnedWorkerLabels(observation);
                var currentMinerals = MacroData.Minerals;
                var currentFrame = MacroData.Frame;

                if (_prevMinerals == -1)
                {
                    _prevMinerals = currentMinerals;
                    _initialMinerals = currentMinerals;
                    _initialFrame = currentFrame;
                }
                else if (currentMinerals != _prevMinerals)
                {
                    AppendMineralRecord(currentMinerals, currentFrame, useFrameZeroContents: false, wokeLabels: returnedLabels);
                    _prevMinerals = currentMinerals;
                }

                if (!_initialRecordWritten && _frameZeroContentsCaptured && _initialMinerals >= 0)
                {
                    AppendMineralRecord(_initialMinerals, _initialFrame, useFrameZeroContents: true);
                    _initialRecordWritten = true;
                }
            }

            return actions;
        }

        private string BuildCurrentMineralContentsCsv()
        {
            var mapData = Globals.CurrentMapData;
            var snapshot = Globals.CurrentObservation;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var orderedMinerals = mapData?.OrderedMainMinerals?.ElementAtOrDefault(startIndex)?
                .Where(mineral => mineral != null && mineral.Index >= 1 && mineral.Index <= 8)
                .OrderBy(mineral => mineral.Index)
                .ToList();
            if (snapshot == null || orderedMinerals == null || orderedMinerals.Count != 8)
            {
                return ",,,,,,,,,";
            }

            var liveMinerals = snapshot.Minerals ?? new Dictionary<ulong, MineralDto>();
            var contents = new int[8];
            foreach (var mineral in orderedMinerals)
            {
                var liveMineral = liveMinerals.TryGetValue(mineral.UnitTag, out var byTag)
                    ? byTag
                    : snapshot.VisibleMinerals?.FirstOrDefault(candidate => candidate != null
                        && candidate.Position != null
                        && mineral.Position != null
                        && Math.Abs(candidate.Position.X - mineral.Position.X) < 0.05f
                        && Math.Abs(candidate.Position.Y - mineral.Position.Y) < 0.05f);
                if (liveMineral == null)
                {
                    return ",,,,,,,,,";
                }

                contents[mineral.Index - 1] = liveMineral.MineralContents;
            }

            var workerCount = snapshot.AvailableWorkers?.Count
                ?? snapshot.SelfUnits?.Values.Count(worker => worker != null && worker.UnitType == (uint)UnitTypes.ZERG_DRONE)
                ?? 0;
            return $",{workerCount},{string.Join(",", contents)}";
        }

        // Detect cargo-return edges this frame: a self drone whose carry buff
        // (271 mineral / 272 vespene) was on last frame and is off now. Returns
        // the team labels ("T1", "Y1"...) of those workers, sorted for stable
        // output. Runs EVERY frame so the carry-edge state stays current.
        private List<string> DetectReturnedWorkerLabels(ResponseObservation observation)
        {
            var labels = new List<string>();
            var rawUnits = observation?.Observation?.RawData?.Units;
            if (rawUnits == null)
            {
                return labels;
            }

            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            var roleByTag = Globals.CurrentMapData?.AssignedWorkers?.ElementAtOrDefault(startIndex)
                ?.Where(worker => worker != null)
                .GroupBy(worker => worker.UnitID)
                .ToDictionary(group => group.Key, group => group.First().Role);

            foreach (var unit in rawUnits)
            {
                if (unit == null || unit.Alliance != Alliance.Self || unit.UnitType != (uint)UnitTypes.ZERG_DRONE)
                {
                    continue;
                }

                var carrying = unit.BuffIds != null && unit.BuffIds.Any(b => b == 271 || b == 272);
                if (carrying == false
                    && _prevCarryingByTag.TryGetValue(unit.Tag, out var wasCarrying)
                    && wasCarrying
                    && roleByTag != null
                    && roleByTag.TryGetValue(unit.Tag, out var role)
                    && !string.IsNullOrWhiteSpace(role))
                {
                    labels.Add(role);
                }
                _prevCarryingByTag[unit.Tag] = carrying;
            }

            labels.Sort(StringComparer.OrdinalIgnoreCase);
            return labels;
        }

        private void CaptureFrameZeroObservation(ResponseObservation observation)
        {
            _frameZeroObservationCaptured = true;
            var rawUnits = observation?.Observation?.RawData?.Units;
            if (rawUnits == null)
            {
                return;
            }

            _frameZeroWorkerCount = rawUnits.Count(unit => unit != null && unit.Alliance == Alliance.Self && unit.UnitType == (uint)UnitTypes.ZERG_DRONE);
            foreach (var unit in rawUnits.Where(unit => unit != null && unit.Alliance == Alliance.Neutral && unit.HasMineralContents && unit.Tag != 0))
            {
                _frameZeroContentsByTag[unit.Tag] = unit.MineralContents;
                _frameZeroContentsByPosition[$"{unit.Pos.X:F2},{unit.Pos.Y:F2}"] = unit.MineralContents;
            }
        }

        private void TryResolveFrameZeroMineralContents()
        {
            var mapData = Globals.CurrentMapData;
            var startIndex = Globals.CurrentStartIndex >= 0 ? Globals.CurrentStartIndex : Settings.CurrentSpawnIndex;
            if (mapData?.OrderedMainMinerals == null || startIndex < 0 || startIndex >= mapData.OrderedMainMinerals.Count)
            {
                return;
            }

            var orderedMinerals = mapData.OrderedMainMinerals[startIndex]
                .Where(mineral => mineral != null && mineral.Index >= 1 && mineral.Index <= 8)
                .OrderBy(mineral => mineral.Index)
                .ToList();
            if (orderedMinerals.Count != 8)
            {
                return;
            }

            var contents = new int[8];
            foreach (var mineral in orderedMinerals)
            {
                if (!_frameZeroContentsByTag.TryGetValue(mineral.UnitTag, out var content)
                    && (mineral.Position == null
                        || !_frameZeroContentsByPosition.TryGetValue($"{mineral.Position.X:F2},{mineral.Position.Y:F2}", out content)))
                {
                    return;
                }

                contents[mineral.Index - 1] = content;
            }

            Array.Copy(contents, _frameZeroMineralContents, contents.Length);
            _frameZeroContentsCaptured = true;
        }

        private void AppendMineralRecord(int minerals, int frame, bool useFrameZeroContents, IReadOnlyList<string> wokeLabels = null)
        {
            EnsureLogFile();
            if (string.IsNullOrEmpty(_logFile)) return;

            double gameSeconds = frame / 22.4;
            try
            {
                if (DefaultBot?.FrameToTimeConverter != null)
                {
                    gameSeconds = DefaultBot.FrameToTimeConverter.GetTime(frame).TotalSeconds;
                }
            }
            catch {}

            var contents = useFrameZeroContents
                ? $",{_frameZeroWorkerCount},{string.Join(",", _frameZeroMineralContents)}"
                : BuildCurrentMineralContentsCsv();
            var woke = wokeLabels == null || wokeLabels.Count == 0
                ? string.Empty
                : string.Join(" ", wokeLabels);
            var loadedStatus = Settings.BaseDtosLoadedBeforeGameConnection ? "loaded:true" : "loaded:false";
            var line = $"{loadedStatus},{DateTime.UtcNow:o},{gameSeconds:F3},{minerals},{frame},{woke}{contents}{Environment.NewLine}";

            try
            {
                lock (_logLock)
                {
                    File.AppendAllText(_logFile, line);
                }
            }
            catch {}
        }
    }
}
