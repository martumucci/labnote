using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Labnote.Tasks.Infrastructure.Persistence.Configurations;

internal sealed class UserReferenceConfiguration : IEntityTypeConfiguration<UserReference>
{
    // Named by ASP.NET Core Identity in the Auth API's database schema.
    private const string UsersTable = "AspNetUsers";

    public void Configure(EntityTypeBuilder<UserReference> builder)
    {
        // The Auth API's migrations create and change this table, so they must run before this context's.
        builder.ToTable(UsersTable, table => table.ExcludeFromMigrations());

        builder.HasKey(user => user.Id);
    }
}
