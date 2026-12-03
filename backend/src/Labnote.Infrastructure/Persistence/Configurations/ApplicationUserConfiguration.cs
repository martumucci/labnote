using Labnote.Application.Features.Authentication;
using Labnote.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Labnote.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        // The email doubles as the user name, so all four columns share the application's email limit.
        builder.Property(user => user.Email).HasMaxLength(AuthConstraints.EmailMaxLength);
        builder.Property(user => user.NormalizedEmail).HasMaxLength(AuthConstraints.EmailMaxLength);
        builder.Property(user => user.UserName).HasMaxLength(AuthConstraints.EmailMaxLength);
        builder.Property(user => user.NormalizedUserName).HasMaxLength(AuthConstraints.EmailMaxLength);

        // Identity's default email index is not unique; this makes the database itself reject duplicates.
        builder.HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex")
            .IsUnique();
    }
}
