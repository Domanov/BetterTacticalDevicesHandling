namespace BetterTacticalDevicesHandling.Client;

internal static class Constants
{
    internal static class Plugin
    {
        internal const string GuidSptCore = "com.SPT.core";

        internal const string ConfigSectionGeneral = "1. General";
        internal const string ConfigKeyEnabled = "Enabled";
        internal const string ConfigDescriptionEnabled =
            "Master switch for the whole mod. Off removes all of its patches, closes the wheel and the inspect panels right away; on brings them back.";

        internal const string ConfigSectionWheel = "Wheel";
        internal const string ConfigKeyWheelKey = "Wheel key";
        internal const string ConfigDescriptionWheelKey =
            "Opens the device wheel for the weapon in your hands and your helmet's devices (column on the right); press again or Esc to close. "
            + "Clear it to turn the wheel off. "
            + "Middle mouse is also the game's free look key by default.";
        internal const string ConfigKeyActivation = "Activation";
        internal const string ConfigDescriptionActivation =
            "Toggle: press the wheel key to open, click tiles, press it again (or Esc / right mouse / left click outside the tiles) to close. "
            + "Hold: hold the wheel key, point at a tile and release the key to apply it.";
        internal const string ConfigKeyMoveWhileOpen = "Move while open";
        internal const string ConfigDescriptionMoveWhileOpen =
            "Keep walking, sprinting, crouching, jumping and leaning while the wheel is open. Mouse look stays blocked, so the mouse picks tiles.";

        internal const string ConfigSectionTacticalKey = "Tactical key";
        internal const string ConfigKeyRestoreSetup = "T restores wheel setup";
        internal const string ConfigDescriptionRestoreSetup =
            "The tactical device key switches between all off and the last setup you made in the wheel or inspect panel, per weapon. "
            + "Without a remembered setup it works as in the base game. Ctrl+T is not changed.";

        internal const string ConfigSectionInspect = "Inspect window";
        internal const string ConfigKeyInspectPanel = "Show device panel";
        internal const string ConfigDescriptionInspectPanel = "Show the device switches in the 3D preview of a weapon's inspect window.";

        internal const string ConfigSectionDebug = "Debug";
        internal const string ConfigKeyVerboseLogging = "Verbose logging";
        internal const string ConfigDescriptionVerboseLogging =
            "Log details for bug reports: the parts found in each device mode the first time a device type shows up, "
            + "and the state of every device and beam when the wheel opens or the lights change.";
        internal const string ConfigKeyProfiling = "Profiling";
        internal const string ConfigDescriptionProfiling =
            "Time the mod's work and log the averages every 10 seconds (ms per frame, ms per call, max). Adds a little overhead while on.";

        internal const string ProfileKeyCheck = "Wheel key check";
    }

    internal static class UiFont
    {
        internal const string MatchGameFont = "Bender";
    }
}
