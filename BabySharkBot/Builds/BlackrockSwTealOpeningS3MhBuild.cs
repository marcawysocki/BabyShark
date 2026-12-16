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
    /// "BlackRockAIE-SW-Teal" OPENING + S3 MACRO HATCHERY build order (owner
    /// specs 2026-12-11 10:23/10:41/11:13/13:02, ported from the retired
    /// --brsmh12s3 chain 2026-12-12 21:24 "build it"): the champion opening
    /// VERBATIM (the T3 bank-200 pool, the 12 books, the 13-T4/14-S4
    /// onboarding) PLUS, once the pool is observed and the bank re-arms to
    /// >= 170, S3's next SA pickup edge replaces its speed loop with the MH
    /// run book — carry move to hatch+8E/1.5N, SMART return at +33, exit
    /// move, move-thru past the site at +55, the run-in MOVE to the site
    /// (the old phase-B snap as a book row), the 300-bank wait, and the
    /// queued BUILD_HATCHERY at the verified zergling-gap placement. Also
    /// flips SecondDroneAfterPool (owner 13:02 "as soon as the pool starts
    /// morph a drone") — 14-S4's book backfills S3's SA seat.
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from the opening build and flips
    /// exactly two virtuals; the base book is untouched.
    /// </summary>
    public class BlackrockSwTealOpeningS3MhBuild : BlackrockSwTealOpeningBuild
    {
        public BlackrockSwTealOpeningS3MhBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool S3BuildsMacroHatchery => true;

        protected override bool SecondDroneAfterPool => true;
    }
}
