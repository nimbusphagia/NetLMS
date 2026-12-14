namespace NetLMS.Domain;

// The timestamps are filled on save; RowVersion makes a concurrent update fail instead of overwrite
public abstract class Entity
{
    public long Id { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];
}
