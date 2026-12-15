using UnityEngine;

namespace ThreadPuzzle.Core
{
    /// <summary>
    /// Sets the frame rate before the first scene loads (any scene, no scene wiring needed).
    /// Low-tier phones (budget GPU or very low RAM) run at 30 FPS so they stay smooth and cool;
    /// every other device runs at 60 FPS. Android / iOS default to 30 when nothing is set.
    /// VSync is off so targetFrameRate paces the frames (Android Frame Pacing smooths them).
    /// Tier is picked by GPU model, RAM only caps very low devices (see CLAUDE.md "Device Quality Tiers").
    /// </summary>
    public static class FrameRateLock
    {
        public const int HighFps = 60;
        public const int LowFps = 30;
        private const int VSyncOff = 0;

        // RAM (MB) at or below which a phone is always LOW, whatever its GPU.
        private const int LowRamMb = 3072;

        // Adreno: below 616 (5xx, 610-615) and 700-709 (702 etc.) are budget GPUs.
        private const int AdrenoLowBelow = 616;
        private const int AdrenoBudget7Min = 700;
        private const int AdrenoBudget7Max = 709;

        // Mali G-series budget models (G31, G41, G51, G52, G57, G310).
        private static readonly int[] MaliLowModels = { 31, 41, 51, 52, 57, 310 };

        /// <summary>Runtime state - true when this device was classified LOW (30 FPS).</summary>
        public static bool IsLowTier { get; private set; }

        /// <summary>Frame rate currently requested.</summary>
        public static int CurrentFps => Application.targetFrameRate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            IsLowTier = Application.isMobilePlatform && IsLowDevice(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize);
            SetFps(IsLowTier ? LowFps : HighFps);
            Debug.Log($"[FrameRateLock] GPU '{SystemInfo.graphicsDeviceName}', RAM {SystemInfo.systemMemorySize} MB -> {(IsLowTier ? "LOW" : "HIGH")} tier, {Application.targetFrameRate} FPS");
        }

        /// <summary>Sets the target frame rate (also used by the cheat menu to test the other tier).</summary>
        public static void SetFps(int fps)
        {
            QualitySettings.vSyncCount = VSyncOff;
            Application.targetFrameRate = fps;
        }

        private static bool IsLowDevice(string gpuName, int ramMb)
        {
            if (ramMb > 0 && ramMb <= LowRamMb) return true;
            if (string.IsNullOrEmpty(gpuName)) return false;

            string gpu = gpuName.ToLowerInvariant();
            if (gpu.Contains("powervr")) return true;

            if (gpu.Contains("adreno"))
            {
                int model = ReadNumberAfter(gpu, "adreno");
                if (model <= 0) return false;
                return model < AdrenoLowBelow || (model >= AdrenoBudget7Min && model <= AdrenoBudget7Max);
            }

            if (gpu.Contains("mali-t") || gpu.Contains("mali-4")) return true;
            if (gpu.Contains("mali-g"))
            {
                int model = ReadNumberAfter(gpu, "mali-g");
                for (int i = 0; i < MaliLowModels.Length; i++)
                {
                    if (MaliLowModels[i] == model) return true;
                }
            }
            return false;
        }

        // First run of digits after the marker, e.g. "adreno (tm) 610" -> 610, "mali-g57 mc2" -> 57.
        private static int ReadNumberAfter(string text, string marker)
        {
            int i = text.IndexOf(marker, System.StringComparison.Ordinal);
            if (i < 0) return 0;
            i += marker.Length;
            while (i < text.Length && !char.IsDigit(text[i])) i++;

            int value = 0;
            while (i < text.Length && char.IsDigit(text[i]))
            {
                value = value * 10 + (text[i] - '0');
                i++;
            }
            return value;
        }
    }
}
