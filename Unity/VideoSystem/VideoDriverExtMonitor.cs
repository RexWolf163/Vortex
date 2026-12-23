using System;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

namespace Vortex.Unity.VideoSystem
{
    /// <summary>
    /// Расширение драйвера.
    /// Родной режим основного монитора — его предпочтительный режим из EDID, а не режим рабочего стола и не режимы
    /// видеокарты: в списке режимов Windows (и в <c>Screen.resolutions</c>) бывают виртуальные режимы выше
    /// возможностей монитора (DSR/VSR). Основной монитор — тот, чей рабочий стол начинается в точке (0, 0).
    /// Источник — DisplayConfig API Windows; на других платформах родной режим не определяется.
    /// Здесь же — разрешение рабочего стола основного монитора: его драйвер применяет в полноэкранном окне без рамок
    /// и если сохранённого разрешения нет среди доступных.
    /// </summary>
    public partial class VideoDriver
    {
        /// <summary>
        /// Родной режим основного монитора. false — не определён (не Windows или ошибка API): список разрешений по
        /// монитору не ограничивается.
        /// </summary>
        private static bool TryGetPrimaryMonitorResolution(out int width, out int height)
        {
            width = 0;
            height = 0;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!TryGetPrimaryPath(out var path, out _))
                return false;

            var preferred = new TargetPreferredMode
            {
                Header = Header(GetTargetPreferredMode, Marshal.SizeOf<TargetPreferredMode>(), path.Target.AdapterId,
                    path.Target.Id)
            };
            if (DisplayConfigGetDeviceInfo(ref preferred) != 0 || preferred.Width == 0 || preferred.Height == 0)
                return false;

            width = (int)preferred.Width;
            height = (int)preferred.Height;
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Разрешение рабочего стола основного монитора — из настроек Windows, а не текущий режим экрана: при запуске
        /// в эксклюзивном полноэкранном режиме текущий режим — режим игры, а не стола. Не Windows — текущее разрешение
        /// экрана (<c>Screen.currentResolution</c>). false — не определено.
        /// </summary>
        private static bool TryGetPrimaryDesktopResolution(out int width, out int height)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            width = 0;
            height = 0;
            if (!TryGetPrimaryPath(out _, out var gdiDeviceName))
                return false;

            var mode = new DevMode { Size = (ushort)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(gdiDeviceName, EnumRegistrySettings, ref mode) || mode.PelsWidth == 0 ||
                mode.PelsHeight == 0)
                return false;

            width = (int)mode.PelsWidth;
            height = (int)mode.PelsHeight;
            return true;
#else
            width = UnityEngine.Screen.currentResolution.width;
            height = UnityEngine.Screen.currentResolution.height;
            return width > 0 && height > 0;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private const uint OnlyActivePaths = 2;
        private const int GetSourceName = 1;
        private const int GetTargetPreferredMode = 3;
        private const int EnumCurrentSettings = -1;
        private const int EnumRegistrySettings = -2;

        // Путь DisplayConfig основного монитора и GDI-имя его источника (\\.\DISPLAYn).
        private static bool TryGetPrimaryPath(out PathInfo primary, out string gdiDeviceName)
        {
            primary = default;
            gdiDeviceName = null;
            if (GetDisplayConfigBufferSizes(OnlyActivePaths, out var pathCount, out var modeCount) != 0)
                return false;

            var paths = new PathInfo[pathCount];
            var modes = new ModeInfo[modeCount];
            if (QueryDisplayConfig(OnlyActivePaths, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
                return false;

            for (var i = 0; i < pathCount; i++)
            {
                var source = new SourceDeviceName
                {
                    Header = Header(GetSourceName, Marshal.SizeOf<SourceDeviceName>(), paths[i].Source.AdapterId,
                        paths[i].Source.Id)
                };
                if (DisplayConfigGetDeviceInfo(ref source) != 0 || !IsPrimary(source.ViewGdiDeviceName))
                    continue;

                primary = paths[i];
                gdiDeviceName = source.ViewGdiDeviceName;
                return true;
            }

            return false;
        }

        // Основной монитор — его рабочий стол начинается в точке (0, 0).
        private static bool IsPrimary(string gdiDeviceName)
        {
            var mode = new DevMode { Size = (ushort)Marshal.SizeOf<DevMode>() };
            return EnumDisplaySettings(gdiDeviceName, EnumCurrentSettings, ref mode) &&
                   mode.PositionX == 0 && mode.PositionY == 0;
        }

        private static DeviceInfoHeader Header(int type, int size, Luid adapterId, uint id) =>
            new() { Type = type, Size = size, AdapterId = adapterId, Id = id };

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PathSourceInfo
        {
            public Luid AdapterId;
            public uint Id;
            public uint ModeInfoIdx;
            public uint StatusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PathTargetInfo
        {
            public Luid AdapterId;
            public uint Id;
            public uint ModeInfoIdx;
            public uint OutputTechnology;
            public uint Rotation;
            public uint Scaling;
            public uint RefreshRateNumerator;
            public uint RefreshRateDenominator;
            public uint ScanLineOrdering;
            public int TargetAvailable;
            public uint StatusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PathInfo
        {
            public PathSourceInfo Source;
            public PathTargetInfo Target;
            public uint Flags;
        }

        // DISPLAYCONFIG_MODE_INFO: содержимое не читается, нужен только размер (64 байта)
        [StructLayout(LayoutKind.Sequential, Size = 64)]
        private struct ModeInfo
        {
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInfoHeader
        {
            public int Type;
            public int Size;
            public Luid AdapterId;
            public uint Id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SourceDeviceName
        {
            public DeviceInfoHeader Header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string ViewGdiDeviceName;
        }

        // DISPLAYCONFIG_VIDEO_SIGNAL_INFO (48 байт); поля после ширины и высоты предпочтительного режима не читаются
        [StructLayout(LayoutKind.Sequential)]
        private struct VideoSignalInfo
        {
            public ulong PixelRate;
            public uint HSyncNumerator, HSyncDenominator, VSyncNumerator, VSyncDenominator;
            public uint ActiveWidth, ActiveHeight, TotalWidth, TotalHeight;
            public uint VideoStandard;
            public uint ScanLineOrdering;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TargetPreferredMode
        {
            public DeviceInfoHeader Header;
            public uint Width;
            public uint Height;
            public VideoSignalInfo TargetMode;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            public ushort SpecVersion, DriverVersion, Size, DriverExtra;
            public uint Fields;
            public int PositionX, PositionY;
            public uint DisplayOrientation, DisplayFixedOutput;
            public short Color, Duplex, YResolution, TtOption, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
            public ushort LogPixels;
            public uint BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency, IcmMethod, IcmIntent,
                MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] PathInfo[] paths,
            ref uint modeCount, [Out] ModeInfo[] modes, IntPtr topologyId);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref SourceDeviceName request);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref TargetPreferredMode request);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode mode);
#endif
    }
}
