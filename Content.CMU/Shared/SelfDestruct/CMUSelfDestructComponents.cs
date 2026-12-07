namespace Content.Shared.CMU14.SelfDestruct;

[RegisterComponent]
public sealed partial class CMUSelfDestructConsoleComponent : Component;

[RegisterComponent]
public sealed partial class CMUSelfDestructOriginComponent : Component;

[RegisterComponent]
public sealed partial class CMUSelfDestructPodlockComponent : Component
{
    public bool Locked;
}
