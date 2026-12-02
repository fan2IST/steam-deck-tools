using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace CommonHelpers
{
    /// <summary>
    /// Translate PropertyGrid member names without touching every model class.
    ///
    /// The grids in this fork bind directly to plain objects, so member captions
    /// come from the property name and the <c>[Category]</c> attribute. Instead
    /// of annotating a dozen classes (which upstream would then have to carry),
    /// this installs one type description provider that rewrites the display
    /// name and category on the way to the grid. Unknown names pass through
    /// unchanged, so new upstream properties stay visible in English rather
    /// than disappearing.
    /// </summary>
    public static class PropertyLocalizer
    {
        private static bool installed;

        private static readonly Dictionary<String, String> Names = new Dictionary<String, String>()
        {
            // 分类
            { "Board", "主板" },
            { "Fan", "风扇" },
            { "Sensor - APU", "传感器 - APU" },
            { "APU", "APU" },
            { "CPU", "处理器" },
            { "GPU", "显卡" },
            { "Memory", "内存" },
            { "Battery", "电池" },
            { "Power", "功耗" },
            { "Display", "显示" },
            { "General", "常规" },
            { "Advanced", "高级" },

            // 属性名
            { "PDVersion", "PD 版本" },
            { "CurrentRPM", "当前转速" },
            { "DesiredRPM", "目标转速" },
            { "KernelDriversLoaded", "内核驱动已加载" },
            { "Mode", "模式" },
            { "Name", "名称" },
            { "Value", "数值" },
            { "Type", "类型" },
            { "Temperature", "温度" },
            { "TargetTemperature", "目标温度" },
            { "Silent4000RPMTemp", "静音转速阈值" },
            { "FanMode", "风扇模式" },
            { "AlwaysOnTop", "窗口置顶" },
            { "JoystickDeadzone", "摇杆死区" },
            { "TriggerDeadzone", "扳机死区" },
            { "DesktopJoystickDeadzone", "桌面摇杆死区" },
            { "EnableNeptuneController", "启用内建手柄" },
            { "EnableVolumeControls", "启用音量按键控制" },
        };

        /// <summary>Install the provider. Safe to call more than once.</summary>
        public static void Install()
        {
            if (installed)
                return;
            TypeDescriptor.AddProvider(new LocalizingProvider(), typeof(Object));
            installed = true;
        }

        /// <summary>Translate a raw member name, returning it unchanged if unknown.</summary>
        public static String Translate(String raw)
        {
            if (String.IsNullOrEmpty(raw))
                return raw;
            if (!Localization.IsChinese)
                return raw;
            return Names.TryGetValue(raw, out String translated) ? translated : raw;
        }

        private sealed class LocalizingProvider : TypeDescriptionProvider
        {
            public LocalizingProvider() : base(TypeDescriptor.GetProvider(typeof(Object))) { }

            public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, Object instance)
            {
                ICustomTypeDescriptor parent = base.GetTypeDescriptor(objectType, instance);
                if (instance is null || !Localization.IsChinese)
                    return parent;
                return new LocalizingDescriptor(parent);
            }
        }

        private sealed class LocalizingDescriptor : CustomTypeDescriptor
        {
            public LocalizingDescriptor(ICustomTypeDescriptor parent) : base(parent) { }

            public override PropertyDescriptorCollection GetProperties()
                => Wrap(base.GetProperties());

            public override PropertyDescriptorCollection GetProperties(Attribute[] attributes)
                => Wrap(base.GetProperties(attributes));

            private static PropertyDescriptorCollection Wrap(PropertyDescriptorCollection source)
            {
                if (source is null || !Localization.IsChinese)
                    return source;

                var wrapped = new PropertyDescriptor[source.Count];
                for (int i = 0; i < source.Count; i++)
                    wrapped[i] = new LocalizingPropertyDescriptor(source[i]);

                return new PropertyDescriptorCollection(wrapped, true);
            }
        }

        private sealed class LocalizingPropertyDescriptor : PropertyDescriptor
        {
            private readonly PropertyDescriptor inner;
            private readonly String localName;
            private readonly String localCategory;

            public LocalizingPropertyDescriptor(PropertyDescriptor source)
                : base(source.Name, Narrow(source.Attributes))
            {
                inner = source;
                localName = Translate(source.DisplayName);
                localCategory = Translate(source.Category);
            }

            /// <summary>
            /// Drop the original DisplayName and Category attributes so the
            /// translated values below are not overridden by inheritance.
            /// </summary>
            private static Attribute[] Narrow(AttributeCollection attributes)
            {
                var kept = new List<Attribute>();
                foreach (Attribute attribute in attributes)
                {
                    if (attribute is DisplayNameAttribute || attribute is CategoryAttribute)
                        continue;
                    kept.Add(attribute);
                }
                return kept.ToArray();
            }

            public override String DisplayName => localName;
            public override String Category => localCategory;

            public override Type ComponentType => inner.ComponentType;
            public override Type PropertyType => inner.PropertyType;
            public override bool IsReadOnly => inner.IsReadOnly;
            public override bool IsBrowsable => inner.IsBrowsable;

            public override bool CanResetValue(Object component) => inner.CanResetValue(component);
            public override Object GetValue(Object component) => inner.GetValue(component);
            public override void ResetValue(Object component) => inner.ResetValue(component);
            public override void SetValue(Object component, Object value) => inner.SetValue(component, value);
            public override bool ShouldSerializeValue(Object component) => inner.ShouldSerializeValue(component);

            public override Object GetEditor(Type editorBaseType) => inner.GetEditor(editorBaseType);

            /// <summary>
            /// Route value formatting through <see cref="ValueLocalizer"/> so
            /// enum and boolean values read in Chinese as well.
            /// </summary>
            public override TypeConverter Converter => ValueLocalizer.Wrap(inner.Converter, Name);
        }
    }
}
