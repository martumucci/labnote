namespace Labnote.Tasks.Infrastructure.Persistence;

/// <summary>
/// A row of the users table, reduced to its key. The table belongs to the Auth API; it is mapped here
/// only so the database can keep the foreign key from a task to its owner.
/// </summary>
internal sealed class UserReference
{
    public Guid Id { get; private init; }
}
