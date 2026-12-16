using System;
using System.Collections.Generic;
using System.Linq;
using SC2APIProtocol;
using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "BlackRockAIE-SW-Teal" S3-MH-STEADY + OVERLORD-1286 build order
    /// (owner spec 2026-12-15 16:38: "at 100 bank, around f1286 morph an
    /// overlord"): the S3MhSteady build verbatim PLUS one overlord morph —
    /// TRAIN_OVERLORD at the first frame >= f1286 with bank >= 100 and a
    /// live larva (the (a5) f1083 worker-morph shape from
    /// BlackrockSwTealOpeningBuild, same gate structure, one-shot).
    ///
    /// Per the owner's law (Settings.cs, owner 2026-12-12 02:05): "a new
    /// test or idea is a NEW build order (a new class), never a new flag on
    /// the old one" — this class derives from
    /// BlackrockSwTealOpeningS3MhSteadyBuild and overrides exactly one
    /// method (OnFrame, calling base first); the steady build is untouched.
    ///
    /// Implies --brsopenings3mhsteady (+ worker1083 + s3mh + opening +
    /// blackrockswteal + flip68build).
    /// </summary>
    public class BlackrockSwTealOpeningS3MhSteadyOvlBuild : BlackrockSwTealOpeningS3MhSteadyBuild
    {
        private bool _ovlIssued;

        public BlackrockSwTealOpeningS3MhSteadyOvlBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        public override IEnumerable<SC2APIProtocol.Action> OnFrame(ResponseObservation observation)
        {
            var actions = base.OnFrame(observation)?.ToList() ?? new List<SC2APIProtocol.Action>();
            if (!_ovlIssued
                && observation?.Observation != null)
            {
                var frame = (int)observation.Observation.GameLoop;
                var bank = observation.Observation.PlayerCommon?.Minerals ?? 0;
                // The (a5) gate shape: first frame at/after the spec frame
                // with the spec bank and a live larva. One-shot; the game
                // selects the actual larva (measured law, same as f1083).
                var larvae = observation.Observation.RawData?.Units?
                    .Where(u => u != null && u.Alliance == Alliance.Self && u.UnitType == (uint)UnitTypes.ZERG_LARVA)
                    .ToList();
                if (frame >= 1286
                    && bank >= 100
                    && larvae != null && larvae.Count > 0)
                {
                    _ovlIssued = true;
                    Console.WriteLine($"[BLACKROCK-SW-TEAL STEADY OVL] frame={frame} bank={bank} larvae={larvae.Count} -> TRAIN_OVERLORD addressed-to larva tag={larvae[0].Tag} (the GAME selects the actual larva)");
                    actions.Add(new SC2APIProtocol.Action
                    {
                        ActionRaw = new ActionRaw
                        {
                            UnitCommand = new ActionRawUnitCommand
                            {
                                AbilityId = (int)Abilities.TRAIN_OVERLORD,
                                UnitTags = { larvae[0].Tag },
                            },
                        },
                    });
                }
            }
            return actions.Count > 0 ? actions : Array.Empty<SC2APIProtocol.Action>();
        }
    }
}
