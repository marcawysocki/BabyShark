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
    /// "BlackRockAIE-SW-Teal" T1-PAST-EGG build order (owner specs
    /// 2026-12-12): T1 gets a straight MOVE to TA's exact x,y at f0 (owner
    /// 17:20 "give T1 a Move on f0" — no mineral walk), and the 13-T4 egg
    /// morph is delayed from f0 to f2 (owner 18:06 "Move the egg to f2",
    /// was f3) so T1's f0 MOVE clears the egg's spawn cell before the egg
    /// exists. Everything else is verbatim champion.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the opening build and flips
    /// exactly one virtual; the base book is untouched.
    /// </summary>
    public class BlackrockSwTealT1PastEggBuild : BlackrockSwTealOpeningBuild
    {
        public BlackrockSwTealT1PastEggBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool T1MoveWhenPastEgg => true;
    }
}
