using WindowsInput;

namespace SteamController.Profiles.Predefined
{
    public sealed class DesktopProfile : Default.BackPanelShortcutsProfile
    {
        private const String Consumed = "DesktopProfileOwner";

        public DesktopProfile()
        {
            IsDesktop = true;
        }

        public override System.Drawing.Icon Icon
        {
            get
            {
                if (CommonHelpers.WindowsDarkMode.IsDarkModeEnabled)
                    return Resources.monitor_white;
                else
                    return Resources.monitor;
            }
        }

        internal override ProfilesSettings.BackPanelSettings BackPanelSettings
        {
            get { return ProfilesSettings.DesktopPanelSettings.Default; }
        }

        public override bool Selected(Context context)
        {
            return context.Enabled;
        }

        public override Status Run(Context c)
        {
            if (base.Run(c).IsDone)
            {
                return Status.Done;
            }

            if (!c.KeyboardMouseValid)
            {
                // Failed to acquire secure context
                // Enable emergency Lizard.
                //
                // This is the one place upstream deliberately turns Lizard ON:
                // without a secure input context the desktop profile cannot
                // synthesise input, so it falls back to letting the firmware do
                // it. That is correct for the desktop - but the flag then stays
                // on, and a later switch into an emulating profile inherits it.
                // LizardGuard exists so X360/DS4 can detect and override it.
                c.Steam.LizardButtons = true;
                c.Steam.LizardMouse = true;
            }
            else
            {
                c.Steam.LizardButtons = SettingsDebug.Default.LizardButtons;
                c.Steam.LizardMouse = SettingsDebug.Default.LizardMouse;
            }

            EmulateScrollOnLPad(c);
            EmulateScrollOnLStick(c);
            EmulateMouseOnRPad(c);
            EmulateMouseOnRStick(c);
            EmulateDPadArrows(c);

            c.Keyboard[VirtualKeyCode.RETURN] = c.Steam.BtnA;
            c.Keyboard[VirtualKeyCode.BACK] = c.Steam.BtnB;

            return Status.Continue;
        }

        private void EmulateScrollOnLStick(Context c)
        {
            if (c.Steam.LeftThumbX)
            {
                c.Mouse.HorizontalScroll(
                    c.Steam.LeftThumbX.GetDeltaValue(
                        Context.ThumbToWhellSensitivity,
                        Devices.DeltaValueMode.AbsoluteTime,
                        Settings.Default.DesktopJoystickDeadzone
                    )
                );
            }
            if (c.Steam.LeftThumbY)
            {
                c.Mouse.VerticalScroll(
                    c.Steam.LeftThumbY.GetDeltaValue(
                        Context.ThumbToWhellSensitivity * (double)Settings.Default.ScrollDirection,
                        Devices.DeltaValueMode.AbsoluteTime,
                        Settings.Default.DesktopJoystickDeadzone
                    )
                );
            }
        }

        private void EmulateDPadArrows(Context c)
        {
            c.Keyboard[VirtualKeyCode.LEFT] = c.Steam.BtnDpadLeft;
            c.Keyboard[VirtualKeyCode.RIGHT] = c.Steam.BtnDpadRight;
            c.Keyboard[VirtualKeyCode.UP] = c.Steam.BtnDpadUp;
            c.Keyboard[VirtualKeyCode.DOWN] = c.Steam.BtnDpadDown;
        }
    }
}
