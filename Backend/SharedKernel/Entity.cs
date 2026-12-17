namespace SharedKernel;

public abstract class Entity : AuditableEntity
{
    protected Entity(Guid id) => Id = id;

    protected Entity()
    {
    }

    public Guid Id { get; protected set; }
}
