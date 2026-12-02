using System;

namespace SteamController.Devices
{
    /// <summary>
    /// Tracks whether Lizard mode (the Valve firmware's own keyboard/mouse
    /// emulation) is currently allowed to inject input.
    ///
    /// Lizard lives in the controller firmware, not in Windows: while it is on,
    /// the device emits keyboard strokes and mouse movement on its own, on the
    /// same HID interfaces the OS binds to. A profile that maps the controller
    /// onto an emulated Xbox 360 pad therefore has to switch it off, otherwise
    /// every button press reaches the game twice - once through ViGEm and once
    /// as a raw keyboard event.
    ///
    /// Upstream relies on the selected profile to do that, which leaves a gap:
    /// the desktop profile turns Lizard *on* by design (it needs the firmware
    /// to move the cursor) and, when the Steam detection flips to a Steam Input
    /// profile, the last profile to run decides. This class gives the controller
    /// one place to remember what it actually asked the firmware for, so the
    /// emulating profiles can force Lizard off regardless of what ran before.
    /// </summary>
    public static class LizardGuard
    {
        private static bool? lastSentButtons;
        private static bool? lastSentMouse;

        /// <summary>
        /// True when the last feature report we sent left keyboard emulation on.
        /// </summary>
        public static bool ButtonEmulationActive => lastSentButtons ?? true;

        /// <summary>True when the last feature report we sent left mouse emulation on.</summary>
        public static bool MouseEmulationActive => lastSentMouse ?? true;

        /// <summary>Record what a feature report just asked the firmware to do.</summary>
        public static void Record(bool buttons, bool mouse)
        {
            lastSentButtons = buttons;
            lastSentMouse = mouse;
        }

        /// <summary>
        /// True when a profile that emulates a controller wants Lizard off.
        ///
        /// The caller passes its own desired state; this helper only answers the
        /// question "did something already turn it back on?" so the caller can
        /// re-send the disable report immediately instead of waiting for the
        /// 250 ms refresh window in <see cref="SteamController"/>.
        /// </summary>
        public static bool NeedsReassert(bool wantButtonsOff, bool wantMouseOff)
        {
            if (wantButtonsOff && ButtonEmulationActive)
                return true;
            if (wantMouseOff && MouseEmulationActive)
                return true;
            return false;
        }

        /// <summary>Forget the recorded state; used when the device is reopened.</summary>
        public static void Reset()
        {
            lastSentButtons = null;
            lastSentMouse = null;
        }
    }
}
