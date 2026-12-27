namespace ValheimModCore
{
    // A visible pause dialog is necessary but not sufficient during world
    // startup, logout, teleport/respawn, native loading overlays and game settings.
    internal static class SettingsVisibilityPolicy
    {
        internal static bool ScreenVisible(bool active,float alpha)
            => active && (float.IsNaN(alpha)||alpha>.001f);

        internal static bool CanShow(bool world,bool player,bool hud,bool loading,
            bool shuttingDown,bool respawning,bool connecting,bool dead,bool teleporting,bool pause,bool dialog,bool nativeSettings)
            => world && player && hud && !loading && !shuttingDown && !respawning && !connecting &&
                !dead && !teleporting && pause && dialog && !nativeSettings;
    }
}
