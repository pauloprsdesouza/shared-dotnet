namespace Paulo.Shared.Domain;

/// <summary>Minimal tenant-scoped marker for shared helpers.</summary>
public interface ITenantScoped
{
    Guid TenantId { get; }
}

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; protected set; } = DateTimeOffset.UtcNow;

    protected void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
