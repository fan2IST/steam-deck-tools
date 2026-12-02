using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace CommonHelpers
{
    /// <summary>
    /// Localise the values a PropertyGrid renders for plain enum and boolean
    /// properties.
    ///
    /// <see cref="PropertyLocalizer"/> renames the captions; the values inside
    /// them still come from <c>Enum.ToString()</c> and <c>bool.ToString()</c>,
    /// which are culture-independent. A TypeConverter on the descriptor
    /// intercepts the conversion so "Default" reads as "默认" and True/False as
    /// 是/否 without adding [TypeConverter] to every model type.
    /// </summary>
    public static class ValueLocalizer
    {
        private static readonly Dictionary<String, String> Values = new Dictionary<String, String>()
        {
            { "Default", "默认" },
            { "Silent", "静音" },
            { "Balanced", "均衡" },
            { "Performance", "性能" },
            { "Max", "最大" },
            { "Low", "低" },
            { "Medium", "中" },
            { "High", "高" },
            { "Auto", "自动" },
            { "Manual", "手动" },
            { "On", "开" },
            { "Off", "关" },
            { "Enabled", "已启用" },
            { "Disabled", "已禁用" },
            { "True", "是" },
            { "False", "否" },
            { "Yes", "是" },
            { "No", "否" },
        };

        /// <summary>Translate a rendered value, or return it unchanged.</summary>
        public static String Translate(String raw)
        {
            if (String.IsNullOrEmpty(raw))
                return raw;
            if (!Localization.IsChinese)
                return raw;
            return Values.TryGetValue(raw, out String translated) ? translated : raw;
        }

        /// <summary>Build the converter used by the property descriptor.</summary>
        internal static TypeConverter Wrap(TypeConverter inner, String memberName)
        {
            if (inner is null || !Localization.IsChinese)
                return inner;
            return new LocalizingConverter(inner);
        }

        private sealed class LocalizingConverter : TypeConverter
        {
            private readonly TypeConverter inner;

            public LocalizingConverter(TypeConverter inner) { this.inner = inner; }

            public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
                => inner.CanConvertFrom(context, sourceType);

            public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
                => inner.CanConvertTo(context, destinationType) || destinationType == typeof(String);

            public override Object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, Object value)
                => inner.ConvertFrom(context, culture, value);

            public override Object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, Object value, Type destinationType)
            {
                if (destinationType == typeof(String) && value is not null)
                {
                    String raw = inner.CanConvertTo(context, destinationType)
                        ? inner.ConvertTo(context, culture, value, destinationType) as String
                        : value.ToString();

                    if (raw is not null)
                        return Translate(raw);
                }
                return inner.ConvertTo(context, culture, value, destinationType);
            }

            public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
                => inner.GetStandardValuesSupported(context);

            public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
                => inner.GetStandardValues(context);

            public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
                => inner.GetStandardValuesExclusive(context);
        }
    }
}
