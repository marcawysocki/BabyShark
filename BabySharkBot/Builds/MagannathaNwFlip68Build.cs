using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha NW flip68" (owner spec 2026-11-18 09:45): the NW-spawn
    /// copy of MagannathaSeFlip68Build. The SE build is the base; this
    /// subclass overrides ONLY the three absolute map points that are
    /// SE-specific literals in the base — everything else (mineral/SMH/hatch
    /// /// resolution, worker seats, ray points, SMART frames, parks, suicide)
    /// is computed from live data and is spawn-agnostic.
    ///
    /// NW points derived by 180-degree rotation about map center (76,76) —
    /// (x,y) -> (152-x, 152-y) — verified against the owner-attached
    /// Sharky_Measured SE/NW telemetry (seats, SMH stand clusters):
    ///   SE TA center (127.00,18.50) -> NW TA (25.00,133.50);
    ///   SE TB center (128.00,17.50) -> NW TB (24.00,134.50).
    /// The (+0.5E,+0.6S) reposition offset is a fixed map direction, so it
    /// negates under rotation; the W3 start offset (-1W,0) likewise.
    /// </summary>
    public class MagannathaNwFlip68Build : MagannathaSeFlip68Build
    {
        public MagannathaNwFlip68Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        // W2 f7 reposition: SE = TA (127.00,18.50) + (0.5E,0.6S) -> NW =
        // TA_NW (25.00,133.50) + (-0.5,-0.6).
        protected override float W2RepositionX => 24.5f;
        protected override float W2RepositionY => 132.9f;

        // W3 f0 start: SE = (124.50,21.50), 1u west of the westmost teal seat
        // -> NW = (27.50,130.50), 1u east of W1's NW seat (26.50,130.50).
        protected override float W3StartX => 27.5f;
        protected override float W3StartY => 130.5f;

        // W3 f8 reposition: SE = TB (128.00,17.50) + (0.5E,0.6S) -> NW =
        // TB_NW (24.00,134.50) + (-0.5,-0.6).
        protected override float W3RepositionX => 23.5f;
        protected override float W3RepositionY => 133.9f;

        // owner spec 2026-11-19 (NW step-thru): 9-Y2's f0 start angle is
        // SOUTH so its walk bumps 10-Y1; 5-S1's is EAST so 12-Y3 bumps it.
        // Both are the 180-degree sign flips of the SE-tuned offsets above
        // (E0.25/N2.0 -> W0.25/S2.0; W2.0/S0.5 -> E2.0/N0.5).
        protected override float W9StartEast => -0.25f;
        protected override float W9StartNorth => -2f;
        protected override float S1StartWest => -2f;
        protected override float S1StartSouth => -0.5f;

        // owner spec 2026-11-19 (NW step-thru): 7-B1's f0 start was also
        // ~180 degrees off — same flip as W9 (E0.5/N2.0 -> W0.5/S2.0).
        protected override float W7StartEast => -0.5f;
        protected override float W7StartNorth => -2f;

        // owner spec 2026-11-19: 7-B2's post-bump angle is NW on NW (SE on
        // SE) — mirror of the base: west and north of the contact point.
        protected override float W8MoveEast => -2f;
        protected override float W8MoveSouth => -2f;

        // owner spec 2026-11-20 11:36: exact role-3 stands, NW telemetry
        // (tele76_nw_20261120114928) — the 180-degree rotations of the SE
        // base values, verified against the measured NW harvest stands.
        protected override float Role3TaStandDx => -0.040f;
        protected override float Role3TaStandDy => -0.967f;
        protected override float Role3SaStandDx => 0.276f;
        protected override float Role3SaStandDy => -0.846f;
        protected override float Role3BaStandDx => 1.250f;
        protected override float Role3BaStandDy => -0.273f;
        protected override float Role3YaStandDx => 1.250f;
        protected override float Role3YaStandDy => -0.012f;
    }
}
