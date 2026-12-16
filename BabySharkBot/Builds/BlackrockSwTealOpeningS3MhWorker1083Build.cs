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
    /// "BlackRockAIE-SW-Teal" S3-MH + WORKER-1083 build order (owner specs
    /// 2026-12-13): the S3 MH build verbatim (champion opening + S3 builds
    /// the Macro Hatchery + the pool-start second drone) PLUS:
    ///   16:28 "around frame 1083 at 50 bank add a worker, morph a new
    ///   egg" — one more drone morph at the first frame >= f1083 with
    ///   bank >= 50 (owner screenshot: f1083, bank 50, supply 12/14);
    ///   16:43 "Start That Worker out as 15-S5 with Speed Mining
    ///   instruction for SB, f1386 make it stay and wait for SB to flip,
    ///   it will take turns with 6-S2 on SB" — the hatched worker takes
    ///   the extra role 15-S5 (mineral walk SB -> park at SB -> the
    ///   absolute-f1386 stay-and-wait pounce -> the standard Speed Mine
    ///   SB champion tail), and S2's SB loop gather carries the hf43
    ///   partner trigger so the two alternate on SB (the T1/T3 TA
    ///   alternation law: both sides carry the trigger).
    /// The hatched workers take their roles through the base class's
    /// unlabeled-WORKER scan.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the S3 MH build and flips
    /// exactly three virtuals; the base book is untouched.
    /// </summary>
    public class BlackrockSwTealOpeningS3MhWorker1083Build : BlackrockSwTealOpeningS3MhBuild
    {
        public BlackrockSwTealOpeningS3MhWorker1083Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool WorkerAt1083 => true;

        protected override string ExtraPendingRole => "15-S5";

        protected override bool S2SbPartnerTrigger => true;
    }
}
