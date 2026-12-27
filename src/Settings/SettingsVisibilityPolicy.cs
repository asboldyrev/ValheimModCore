namespace ValheimModCore
{
    // A visible pause dialog is necessary but not sufficient during world
    // startup, logout, teleport/respawn, and native loading overlays.
    internal static class SettingsVisibilityPolicy
    {
        internal static bool CanShow(bool world,bool player,bool hud,bool loading,
            bool dead,bool teleporting,bool pause,bool dialog)
            => world && player && hud && !loading && !dead && !teleporting && pause && dialog;
    }
}
