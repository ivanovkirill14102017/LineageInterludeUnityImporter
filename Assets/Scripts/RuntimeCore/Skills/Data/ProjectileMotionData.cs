using System;

public enum ProjectileMotionKind
{
    Timed,
    AcceleratedHoming
}

[Serializable]
public sealed class ProjectileMotionData
{
    public ProjectileMotionKind Kind;
    public float Duration;
    // Distances are already converted to Unity units by AdapterDomain.
    public float InitialSpeed;
    public float Acceleration;
    public float MaximumSpeed;
}
