using System;
using System.Drawing;
using System.Windows.Forms;

namespace CommonHelpers
{
    /// <summary>
    /// A small, opinionated visual refresh for the WinForms surfaces in this fork.
    ///
    /// Upstream ships default WinForms chrome: system-grey backgrounds, 3D
    /// bevel buttons and the legacy 9pt MS Shell Dlg font, which looks dated on
    /// Windows 11 and renders Chinese as tofu boxes on a machine without the
    /// legacy fallback configured. This class applies a flat, dark-aware
    /// palette and a CJK-capable font stack, and it is applied from one place so
    /// every window stays consistent.
    ///
    /// Colours follow the Windows 11 neutral ramp; the accent is the same blue
    /// used by the Steam Deck's own UI so the tool feels native next to Steam.
    /// </summary>
    public static class Themes
    {
        /// <summary>Accent colour, Steam-era blue.</summary>
        public static readonly Color Accent = Color.FromArgb(0x4C, 0x9A, 0xFF);
        /// <summary>Hover/selected accent, slightly deeper.</summary>
        public static readonly Color AccentDark = Color.FromArgb(0x2F, 0x6F, 0xD0);

        public static readonly Color LightSurface = Color.FromArgb(0xF7, 0xF9, 0xFC);
        public static readonly Color LightCard = Color.White;
        public static readonly Color LightBorder = Color.FromArgb(0xE3, 0xE7, 0xEF);
        public static readonly Color LightText = Color.FromArgb(0x1B, 0x1F, 0x27);
        public static readonly Color LightSubtle = Color.FromArgb(0x62, 0x6B, 0x7A);

        public static readonly Color DarkSurface = Color.FromArgb(0x1B, 0x1D, 0x22);
        public static readonly Color DarkCard = Color.FromArgb(0x24, 0x27, 0x2E);
        public static readonly Color DarkBorder = Color.FromArgb(0x35, 0x39, 0x42);
        public static readonly Color DarkText = Color.FromArgb(0xE9, 0xEC, 0xF2);
        public static readonly Color DarkSubtle = Color.FromArgb(0x99, 0xA1, 0xB0);

        /// <summary>Preferred UI fonts in order, first installed one wins.</summary>
        private static readonly String[] UiFonts = new String[]
        {
            "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI Variable Text",
            "Segoe UI", "Sans-Serif"
        };

        private static readonly String[] MonoFonts = new String[]
        {
            "Cascadia Mono", "Consolas", "Courier New", "Monospace"
        };

        private static Font uiFont;
        private static Font monoFont;

        /// <summary>A UI font that has Chinese glyphs on a stock Windows install.</summary>
        public static Font UiFont
        {
            get
            {
                if (uiFont is null)
                {
                    String name = PickInstalled(UiFonts, "Segoe UI");
                    uiFont = new Font(name, 9.25f, FontStyle.Regular, GraphicsUnit.Point);
                }
                return uiFont;
            }
        }

        /// <summary>A monospaced font for the OSD and logs.</summary>
        public static Font MonoFont
        {
            get
            {
                if (monoFont is null)
                {
                    String name = PickInstalled(MonoFonts, "Consolas");
                    monoFont = new Font(name, 9.75f, FontStyle.Regular, GraphicsUnit.Point);
                }
                return monoFont;
            }
        }

        private static String PickInstalled(String[] candidates, String fallback)
        {
            foreach (String name in candidates)
            {
                try
                {
                    using (var probe = new FontFamily(name))
                    {
                        if (probe.Name.Length > 0)
                            return name;
                    }
                }
                catch (ArgumentException)
                {
                    // Not installed; try the next candidate.
                }
            }
            return fallback;
        }

        /// <summary>Switch a control tree to a CJK-capable font.</summary>
        public static void ApplyCjkFont(Control root)
        {
            if (root is null)
                return;
            if (Localization.IsChinese && root.Font is not null && !HasCjk(root.Font))
                root.Font = UiFont;
            foreach (Control child in root.Controls)
                ApplyCjkFont(child);
        }

        private static bool HasCjk(Font font)
        {
            try
            {
                return font.FontFamily.Name.IndexOf("YaHei", StringComparison.OrdinalIgnoreCase) >= 0
                    || font.FontFamily.Name.IndexOf("SimSun", StringComparison.OrdinalIgnoreCase) >= 0
                    || font.FontFamily.Name.IndexOf("Noto", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Apply the flat theme to a whole form: background, menu strips,
        /// buttons, the property grid and the status label.
        /// </summary>
        public static void Apply(Form form, bool dark)
        {
            if (form is null)
                return;

            Color surface = dark ? DarkSurface : LightSurface;
            Color card = dark ? DarkCard : LightCard;
            Color border = dark ? DarkBorder : LightBorder;
            Color text = dark ? DarkText : LightText;
            Color subtle = dark ? DarkSubtle : LightSubtle;

            form.BackColor = surface;
            form.ForeColor = text;
            form.Font = UiFont;
            form.Padding = new Padding(form.Padding.Left, form.Padding.Top + 4, form.Padding.Right, form.Padding.Bottom);

            foreach (Control control in form.Controls)
                StyleControl(control, dark, surface, card, border, text, subtle);

            if (Localization.IsChinese)
                ApplyCjkFont(form);
        }

        private static void StyleControl(Control control, bool dark, Color surface, Color card, Color border, Color text, Color subtle)
        {
            switch (control)
            {
                case MenuStrip menu:
                    menu.BackColor = card;
                    menu.ForeColor = text;
                    menu.Renderer = new FlatMenuRenderer(dark);
                    menu.Padding = new Padding(6, 2, 6, 2);
                    break;

                case ToolStrip strip:
                    strip.BackColor = card;
                    strip.ForeColor = text;
                    strip.Renderer = new FlatToolStripRenderer(dark);
                    break;

                case TableLayoutPanel table:
                    table.BackColor = surface;
                    break;

                case PropertyGrid grid:
                    grid.BackColor = card;
                    grid.ViewBackColor = card;
                    grid.ViewForeColor = text;
                    grid.HelpBackColor = surface;
                    grid.HelpForeColor = subtle;
                    grid.CommandsBackColor = surface;
                    grid.LineColor = border;
                    grid.CategoryForeColor = text;
                    grid.Font = UiFont;
                    break;

                case Label label:
                    label.ForeColor = subtle;
                    break;

                case Button button:
                    button.FlatStyle = FlatStyle.Flat;
                    button.BackColor = card;
                    button.ForeColor = text;
                    button.FlatAppearance.BorderColor = border;
                    button.FlatAppearance.MouseOverBackColor = dark ? Color.FromArgb(0x2C, 0x30, 0x38) : Color.FromArgb(0xEE, 0xF3, 0xFB);
                    button.UseVisualStyleBackColor = false;
                    break;

                case TextBox box:
                    box.BackColor = card;
                    box.ForeColor = text;
                    box.BorderStyle = BorderStyle.FixedSingle;
                    break;

                case CheckBox check:
                    check.ForeColor = text;
                    break;
            }

            foreach (Control child in control.Controls)
                StyleControl(child, dark, surface, card, border, text, subtle);
        }


        /// <summary>Flat renderer for menu strips, matching the Win11 look.</summary>
        private sealed class FlatMenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly bool dark;

            public FlatMenuRenderer(bool dark) : base(new FlatColorTable(dark))
            {
                this.dark = dark;
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = dark ? DarkText : LightText;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected)
                {
                    base.OnRenderMenuItemBackground(e);
                    return;
                }
                Rectangle bounds = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
                using (var brush = new SolidBrush(dark ? Color.FromArgb(0x2C, 0x30, 0x38) : Color.FromArgb(0xE8, 0xEF, 0xFB)))
                    e.Graphics.FillRectangle(brush, bounds);
            }
        }

        /// <summary>Flat renderer for the tray context menus.</summary>
        private sealed class FlatToolStripRenderer : ToolStripProfessionalRenderer
        {
            private readonly bool dark;

            public FlatToolStripRenderer(bool dark) : base(new FlatColorTable(dark))
            {
                this.dark = dark;
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = dark ? DarkText : LightText;
                base.OnRenderItemText(e);
            }
        }

        private sealed class FlatColorTable : ProfessionalColorTable
        {
            private readonly bool dark;

            public FlatColorTable(bool dark) { this.dark = dark; }

            private Color Card => dark ? DarkCard : LightCard;
            private Color Surface => dark ? DarkSurface : LightSurface;
            private Color Border => dark ? DarkBorder : LightBorder;

            public override Color ToolStripDropDownBackground => Card;
            public override Color ImageMarginGradientBegin => Card;
            public override Color ImageMarginGradientMiddle => Card;
            public override Color ImageMarginGradientEnd => Card;
            public override Color MenuBorder => Border;
            public override Color MenuItemBorder => Accent;
            public override Color MenuItemSelected => dark ? Color.FromArgb(0x2C, 0x30, 0x38) : Color.FromArgb(0xE8, 0xEF, 0xFB);
            public override Color MenuItemSelectedGradientBegin => MenuItemSelected;
            public override Color MenuItemSelectedGradientEnd => MenuItemSelected;
            public override Color MenuStripGradientBegin => Card;
            public override Color MenuStripGradientEnd => Card;
            public override Color ToolStripGradientBegin => Card;
            public override Color ToolStripGradientMiddle => Card;
            public override Color ToolStripGradientEnd => Card;
            public override Color SeparatorDark => Border;
            public override Color SeparatorLight => Surface;
        }
    }
}
