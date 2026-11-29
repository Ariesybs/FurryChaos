using UnityEngine;

public static class GameplayAuthority
{
    public static bool CanMove(MatchPhase phase, PlayerMatchStatus status, bool restrained)
    {
        return phase == MatchPhase.Playing && status == PlayerMatchStatus.Free && !restrained;
    }

    public static bool CanInteract(MatchPhase phase, PlayerMatchStatus status, bool allowAboard = false)
    {
        return phase == MatchPhase.Playing &&
               (status == PlayerMatchStatus.Free || (allowAboard && status == PlayerMatchStatus.Aboard));
    }

    public static bool IsWithinRange(Vector3 from, Vector3 target, float distance)
    {
        return IsFinite(distance) && distance > 0f &&
               (from - target).sqrMagnitude <= distance * distance;
    }

    public static bool IsNewerSequence(uint sequence, uint previous)
    {
        return unchecked((int)(sequence - previous)) > 0;
    }

    public static bool TrySanitizeInput(ref InputCmd command)
    {
        if (!IsFinite(command.Direction.x) || !IsFinite(command.Direction.y) || !IsFinite(command.CameraYaw))
            return false;
        command.Direction = Vector2.ClampMagnitude(command.Direction, 1f);
        command.CameraYaw = Mathf.Repeat(command.CameraYaw, 360f);
        command.PressedActions &= InputAction.Jump | InputAction.Sit | InputAction.Lie;
        command.HeldActions &= InputAction.Crouch | InputAction.Run;
        return true;
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
