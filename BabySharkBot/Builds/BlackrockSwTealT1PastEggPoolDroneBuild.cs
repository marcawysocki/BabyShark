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
    /// "BlackRockAIE-SW-Teal" T1-PAST-EGG + POOL-DRONE build order (owner
    /// specs 2026-12-12): the T1PastEgg variant verbatim (T1 gets a straight
    /// MOVE to TA's exact x,y at f0, no mineral walk; the 13-T4 egg morph
    /// delayed from f0 to f2) PLUS a second drone morph — the first frame
    /// the Spawning Pool is observed morphing with bank >= 50 (owner 17:54
    /// "give me a second egg at 50 after the pool starts"). The hatched
    /// worker takes the next role from the queue (14-S4) through the base
    /// class's unlabeled-WORKER scan.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the T1PastEgg build and flips
    /// exactly one virtual; the base book is untouched.
    /// </summary>
    public class BlackrockSwTealT1PastEggPoolDroneBuild : BlackrockSwTealT1PastEggBuild
    {
        public BlackrockSwTealT1PastEggPoolDroneBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool SecondDroneAfterPool => true;
    }
}
