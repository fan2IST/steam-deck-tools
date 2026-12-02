using System;
using System.Collections.Generic;
using System.Globalization;

namespace CommonHelpers
{
    /// <summary>
    /// Minimal, dependency-free string localisation for the SteamDeckTools fork.
    ///
    /// The upstream code base carries its user-visible strings inline and
    /// English-only. Shipping a satellite assembly per locale would mean
    /// maintaining a .resx for every window, so this fork keeps a small
    /// in-memory table instead: a stable key maps to one translation per
    /// culture, and <see cref="T"/> falls back to the English source text when
    /// no translation is registered. That keeps every call site readable
    /// (`Localization.T("Exit", "退出")`) and means a missing entry degrades to
    /// English rather than to an empty label.
    ///
    /// The culture is picked from the OS UI language, overridable through the
    /// SDK_FORCE_LANG environment variable for testing.
    /// </summary>
    public static class Localization
    {
        /// <summary>Set to a two-letter code to force a language, e.g. "zh".</summary>
        public const String ForceLanguageVariable = "SDK_FORCE_LANG";

        private static String currentLanguage;

        /// <summary>Active two-letter language code, lower case.</summary>
        public static String CurrentLanguage
        {
            get
            {
                if (currentLanguage is not null)
                    return currentLanguage;

                String forced = Environment.GetEnvironmentVariable(ForceLanguageVariable);
                if (!String.IsNullOrWhiteSpace(forced))
                {
                    currentLanguage = forced.Trim().ToLowerInvariant();
                    return currentLanguage;
                }

                String ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                currentLanguage = String.IsNullOrEmpty(ui) ? "en" : ui.ToLowerInvariant();
                return currentLanguage;
            }
        }

        /// <summary>True when the active language is Simplified Chinese.</summary>
        public static bool IsChinese => CurrentLanguage == "zh";

        private static readonly Dictionary<String, String> Chinese = new Dictionary<String, String>()
        {
            // ---- 通用 ----
            { "Exit", "退出" },
            { "Help", "帮助" },
            { "Show", "显示" },
            { "Hide", "隐藏" },
            { "Always on Top", "窗口置顶" },
            { "Run On Startup", "开机自动运行" },
            { "Check for Updates", "检查更新" },
            { "Control", "控制" },
            { "Settings", "设置" },
            { "Options", "选项" },
            { "Default", "默认" },
            { "Custom", "自定义" },
            { "Auto", "自动" },
            { "Manual", "手动" },
            { "On", "开" },
            { "Off", "关" },
            { "Enabled", "已启用" },
            { "Disabled", "已禁用" },

            // ---- FanControl ----
            { "Steam Deck Fan Control", "Steam Deck 风扇控制" },
            { "This application is highly experimental.\r\nUse at your own risk!", "本程序仍属实验性功能，\r\n请自行承担使用风险。" },
            { "Fan Control", "风扇控制" },
            { "FanMode", "风扇模式" },
            { "Silent", "静音" },
            { "Balanced", "均衡" },
            { "Performance", "性能" },
            { "Max", "最大" },
            { "MaxFanSpeed", "最高转速" },
            { "CurrentFanSpeed", "当前转速" },
            { "CurrentTemperature", "当前温度" },
            { "RPM", "转速" },

            // ---- OSD 菜单项 ----
            { "TDP", "功耗限制" },
            { "Power", "功耗" },
            { "Volume", "音量" },
            { "Brightness", "亮度" },
            { "RefreshRate", "刷新率" },
            { "Resolution", "分辨率" },
            { "FPSLimit", "帧率上限" },
            { "CPU", "处理器" },
            { "GPU", "显卡" },
            { "CPUFrequency", "CPU 频率" },
            { "GPUFrequency", "GPU 频率" },
            { "CPU-Core", "CPU 核心" },
            { "GPU-Core", "GPU 核心" },
            { "Power-Save", "省电" },
            { "PowerSave", "省电" },
            { "SMT", "超线程 (SMT)" },
            { "Battery", "电池" },
            { "ChargeLimit", "充电上限" },
            { "PerformanceOverlay", "性能浮层" },
            { "Performance Overlay", "性能浮层" },
            { "SteamController", "手柄映射" },
            { "Steam Controller", "手柄映射" },
            { "Profiles", "配置档" },
            { "Sharpening", "锐化" },
            { "GPUColors", "色彩模式" },
            { "GPUScaling", "GPU 缩放" },
            { "Scaling", "缩放" },
            { "Preset", "预设" },
            { "Temperature", "温度" },
            { "Fan", "风扇" },
            { "Watts", "瓦" },
            { "MHz", "兆赫" },
            { "FPS", "帧率" },
            { "Percent", "百分比" },
        };

        private static readonly Dictionary<String, Dictionary<String, String>> Tables =
            new Dictionary<String, Dictionary<String, String>> { { "zh", Chinese } };

        /// <summary>
        /// Translate <paramref name="english"/>, falling back to the source
        /// string when the active language has no entry for it.
        /// </summary>
        public static String T(String english) => T(english, english);

        /// <summary>
        /// Translate <paramref name="english"/>, falling back to
        /// <paramref name="fallback"/> when no entry exists.
        /// </summary>
        public static String T(String english, String fallback)
        {
            if (english is null)
                return fallback;

            if (Tables.TryGetValue(CurrentLanguage, out Dictionary<String, String> table))
            {
                if (table.TryGetValue(english, out String translated))
                    return translated;
            }
            return fallback;
        }

        /// <summary>
        /// Apply translations to a label and, when the language is Chinese, a
        /// CJK-capable font so the text is not rendered as boxes.
        /// </summary>
        public static void Apply(System.Windows.Forms.Control control, String english)
        {
            if (control is null)
                return;
            control.Text = T(english);
            if (IsChinese)
                Themes.ApplyCjkFont(control);
        }
    }
}
