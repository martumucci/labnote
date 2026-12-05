using System.Data;
using System.Data.Common;
using Labnote.Tasks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Labnote.Tasks.Infrastructure.UnitTests.Support;

/// <summary>
/// Runs a <see cref="TasksDbContext"/> on the real Npgsql provider without a database. The connection is
/// never opened: each query is recorded and answered with an empty result, and each save is recorded
/// instead of executed. Tests then assert on what the code under test asked the database to do.
/// </summary>
internal sealed class DatabaseStub : DbCommandInterceptor, IDbConnectionInterceptor, ISaveChangesInterceptor
{
    public List<RecordedQuery> Queries { get; } = [];

    public List<IReadOnlyList<PendingChange>> Saves { get; } = [];

    public TasksDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<TasksDbContext>()
            .UseNpgsql("Host=never-contacted.invalid;Database=none")
            .AddInterceptors(this)
            .Options);

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        var parameters = command.Parameters
            .Cast<DbParameter>()
            .ToDictionary(parameter => parameter.ParameterName.TrimStart('@'), parameter => parameter.Value);

        Queries.Add(new RecordedQuery(command.CommandText, parameters));

        return ValueTask.FromResult(
            InterceptionResult<DbDataReader>.SuppressWithResult(new DataTable().CreateDataReader()));
    }

    public ValueTask<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(InterceptionResult.Suppress());

    public ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var changes = eventData.Context!.ChangeTracker.Entries()
            .Select(entry => new PendingChange(entry.Entity, entry.State))
            .ToList();

        Saves.Add(changes);

        return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(changes.Count));
    }
}

internal sealed record RecordedQuery(string Sql, IReadOnlyDictionary<string, object?> Parameters);

internal sealed record PendingChange(object Entity, EntityState State);
