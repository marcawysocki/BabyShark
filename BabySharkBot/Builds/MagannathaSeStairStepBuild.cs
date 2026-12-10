using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE stair step" (owner spec 2026-11-19 19:25): park 11
    /// workers out of the way; 6-S2 mines SB, BB, BA, YB from three STOPPED
    /// stand points per mineral — (1.5W,0.25N), (1.25W,0.5N), (1.0W,0.75N)
    /// of the mineral x,y — letting the worker come to a full stop at each
    /// point before the SMART (test is not about speed). The pickup
    /// position of each of the 12 mines is the resolved stand; measure the
    /// worker's distance to the hatchery at each.
    /// </summary>
    public class MagannathaSeStairStepBuild : MagannathaSeFlip68Build
    {
        public MagannathaSeStairStepBuild(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override bool UseStairStepTest => true;
    }
}
