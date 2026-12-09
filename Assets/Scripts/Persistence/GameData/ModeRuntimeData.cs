using Astrodiver.Modes.Capture;
using Astrodiver.Modes.Mining;
using System;

namespace Astrodiver.Persistence.GameData
{
    [Serializable]
    public sealed class ModeRuntimeData
    {
        public CaptureModeData capture;
        public MiningModeData mining;
    }
}
