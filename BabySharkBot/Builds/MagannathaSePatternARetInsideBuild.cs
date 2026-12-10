using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A ret-inside" (owner experiment 2026-11-19
    /// 09:58): identical to MagannathaSePatternABuild except the return
    /// move-thru POINT sits inside the hatchery at DroneRadius - 0.05
    /// (0.325 from center) instead of 0.05 off the footprint (2.80). The
    /// inside point is unreachable, so the MOVE can never complete and the
    /// worker cannot spool down into it — the SMART return (same frame as
    /// the standard books) intercepts at cruise. Tests whether the standard
    /// point makes the worker decelerate into the hatchery.
    /// </summary>
    public class MagannathaSePatternARetInsideBuild : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetInsideBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override float ReturnThruStandOffset => DroneRadius - 0.05f;
    }
}
