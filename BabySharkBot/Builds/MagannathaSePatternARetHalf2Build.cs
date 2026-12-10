using Sharky;
using Sharky.DefaultBot;

namespace BabySharkBot.Builds
{
    /// <summary>
    /// "Magannatha SE Pattern A ret-half lead-2" (owner experiment
    /// 2026-11-19 11:11): halfway point (2.9625 from center), SMART lead
    /// onset-2.
    /// </summary>
    public class MagannathaSePatternARetHalf2Build : MagannathaSePatternABuild
    {
        public MagannathaSePatternARetHalf2Build(DefaultSharkyBot defaultSharkyBot) : base(defaultSharkyBot)
        {
        }

        protected override float ReturnThruStandOffset => HalfStandOffset;
        protected override int ReturnSmartLeadFrames => 2;
    }
}
