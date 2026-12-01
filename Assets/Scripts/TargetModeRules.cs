public enum TargetMode { StaticPhoto, MovingPhoto, Avatar }

internal static class TargetModeRules
{
    public static bool CanSwitch(GameRoundState state) => state == GameRoundState.Ready || state == GameRoundState.Results;
    public static TargetMode Next(TargetMode mode, bool avatarReady) => mode == TargetMode.MovingPhoto
        ? TargetMode.StaticPhoto : mode == TargetMode.StaticPhoto && avatarReady ? TargetMode.Avatar : TargetMode.MovingPhoto;
    public static bool CanUseAvatar(bool hasPrefab, bool humanRig, bool controller, bool rights, bool provenance) =>
        hasPrefab && humanRig && controller && rights && provenance;
}
