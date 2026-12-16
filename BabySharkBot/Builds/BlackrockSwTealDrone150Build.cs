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
    /// "BlackRockAIE-SW-Teal" DRONE-150 build order (owner spec 2026-12-12
    /// 14:56, after the T1-pool variant was judged "way too early"): the
    /// T3-pool opening VERBATIM + a SECOND drone morph — the first frame
    /// at/after f150 where the bank is back to 50 (owner screenshot: bank
    /// 50 at f155, supply 13/14). The hatched worker takes the next role
    /// from the queue (14-S4) through the base class's unlabeled-WORKER
    /// scan, exactly like the f0 morph's 13-T4.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the opening build and flips
    /// exactly one virtual; the base book is untouched.
    /// </summary>
    public class BlackrockSwTealDrone150Build : BlackrockSwTealOpeningBuild
    {
        public BlackrockSwTealDrone150Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool EarlySecondDrone => true;
    }
}
