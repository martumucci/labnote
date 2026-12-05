using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace Labnote.Auth.Infrastructure.UnitTests.Support;

/// <summary>
/// An in-memory list that accepts EF Core's async query operators (<c>FirstOrDefaultAsync</c> and the like),
/// which otherwise only work on a database-backed query. Stands in for <c>UserManager.Users</c>.
/// </summary>
internal sealed class AsyncQueryable<T> : EnumerableQuery<T>, IQueryable<T>
{
    public AsyncQueryable(IEnumerable<T> items)
        : base(items)
    {
    }

    public AsyncQueryable(Expression expression)
        : base(expression)
    {
    }

    IQueryProvider IQueryable.Provider => new AsyncQueryProvider(this);

    private sealed class AsyncQueryProvider(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression) => inner.CreateQuery(expression);

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
            new AsyncQueryable<TElement>(expression);

        public object? Execute(Expression expression) => inner.Execute(expression);

        public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

        // TResult is Task<TValue>: run the query in memory and wrap its result in a completed task.
        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var valueType = typeof(TResult).GetGenericArguments()[0];
            var value = inner.Execute(expression);

            return (TResult)typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(valueType)
                .Invoke(null, [value])!;
        }
    }
}
