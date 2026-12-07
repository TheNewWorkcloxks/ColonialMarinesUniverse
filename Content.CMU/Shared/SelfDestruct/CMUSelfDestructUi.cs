using Robust.Shared.Serialization;

namespace Content.Shared.CMU14.SelfDestruct;

[Serializable, NetSerializable]
public enum CMUSelfDestructUi : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum CMUSelfDestructStatus : byte
{
    Ready,
    CountingDown,
    Detonated,
}

[Serializable, NetSerializable]
public sealed class CMUSelfDestructUiState(CMUSelfDestructStatus status) : BoundUserInterfaceState
{
    public CMUSelfDestructStatus Status = status;
}

[Serializable, NetSerializable]
public sealed class CMUSelfDestructStartMessage : BoundUserInterfaceMessage;
