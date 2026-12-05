using System.Text.RegularExpressions;
using Labnote.Tasks.Domain.Entities;
using Labnote.Tasks.Domain.Enums;
using Labnote.Tasks.Infrastructure.Persistence;
using Labnote.Tasks.Infrastructure.Repositories;
using Labnote.Tasks.Infrastructure.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace Labnote.Tasks.Infrastructure.UnitTests.Repositories;

// No database is involved: the tests assert on the SQL the repository sends and on the changes it saves.
public sealed class ResearchTaskRepositoryTests : IDisposable
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly DatabaseStub _database = new();
    private readonly TasksDbContext _dbContext;
    private readonly ResearchTaskRepository _repository;

    public ResearchTaskRepositoryTests()
    {
        _dbContext = _database.CreateDbContext();
        _repository = new ResearchTaskRepository(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    private static ResearchTask CreateTask() =>
        ResearchTask.Create(Guid.NewGuid(), UserId, "Run assay", null, ResearchTaskCategory.Experiment, dueDate: null);

    /// <summary>
    /// Asserts the query compares <paramref name="column"/> with a parameter holding <paramref name="expectedValue"/>.
    /// </summary>
    private static void AssertFiltersBy(RecordedQuery query, string column, Guid expectedValue)
    {
        var filter = Regex.Match(query.Sql, $"\"{column}\" = @(\\w+)");

        Assert.True(filter.Success, $"Expected a filter on {column} in: {query.Sql}");
        Assert.Equal(expectedValue, query.Parameters[filter.Groups[1].Value]);
    }

    [Fact]
    public async Task GetByIdAsync_AnyTask_QueriesByTaskIdAndOwner()
    {
        var taskId = Guid.NewGuid();

        await _repository.GetByIdAsync(taskId, UserId);

        var query = Assert.Single(_database.Queries);
        AssertFiltersBy(query, "Id", taskId);
        AssertFiltersBy(query, "UserId", UserId);
    }

    [Fact]
    public async Task GetByIdAsync_NoMatchingRow_ReturnsNull()
    {
        var task = await _repository.GetByIdAsync(Guid.NewGuid(), UserId);

        Assert.Null(task);
    }

    [Fact]
    public async Task GetByUserIdAsync_AnyUser_QueriesOnlyThatUsersTasksNewestFirst()
    {
        await _repository.GetByUserIdAsync(UserId);

        var query = Assert.Single(_database.Queries);
        AssertFiltersBy(query, "UserId", UserId);
        Assert.Matches("""ORDER BY \w+\."CreatedAt" DESC""", query.Sql);
    }

    [Fact]
    public async Task AddAsync_NewTask_SavesItAsInserted()
    {
        var task = CreateTask();

        await _repository.AddAsync(task);

        Assert.Equal([new PendingChange(task, EntityState.Added)], Assert.Single(_database.Saves));
    }

    [Fact]
    public async Task UpdateAsync_ExistingTask_SavesItAsModified()
    {
        var task = CreateTask();

        await _repository.UpdateAsync(task);

        Assert.Equal([new PendingChange(task, EntityState.Modified)], Assert.Single(_database.Saves));
    }

    [Fact]
    public async Task DeleteAsync_ExistingTask_SavesItAsDeleted()
    {
        var task = CreateTask();

        await _repository.DeleteAsync(task);

        Assert.Equal([new PendingChange(task, EntityState.Deleted)], Assert.Single(_database.Saves));
    }
}
