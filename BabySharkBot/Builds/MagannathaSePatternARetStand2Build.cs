using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A ret-stand lead-2" (owner experiment
    /// 2026-11-19 11:11): closest legal stand point (3.125 from center),
    /// SMART lead onset-2.
    /// </summary>
    public class MagannathaSePatternARetStand2Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetStand2Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override float ReturnThruStandOffset => ClosestStandOffset;
        protected override int ReturnSmartLeadFrames => 2;
    }
}
