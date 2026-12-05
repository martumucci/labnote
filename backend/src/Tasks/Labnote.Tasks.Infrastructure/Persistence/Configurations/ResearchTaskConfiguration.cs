using Labnote.Tasks.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Labnote.Tasks.Infrastructure.Persistence.Configurations;

public sealed class ResearchTaskConfiguration : IEntityTypeConfiguration<ResearchTask>
{
    public void Configure(EntityTypeBuilder<ResearchTask> builder)
    {
        builder.ToTable("ResearchTasks");

        builder.HasKey(task => task.Id);

        // Ids are created by the application, never by the database.
        builder.Property(task => task.Id)
            .ValueGeneratedNever();

        builder.Property(task => task.Title)
            .HasMaxLength(ResearchTask.TitleMaxLength)
            .IsRequired();

        builder.Property(task => task.Description)
            .HasMaxLength(ResearchTask.DescriptionMaxLength);

        // Enums are stored by name so rows stay readable and survive renumbering.
        builder.Property(task => task.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(task => task.Category)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Every task belongs to a registered user; the foreign key also indexes UserId for per-user queries.
        builder.HasOne<UserReference>()
            .WithMany()
            .HasForeignKey(task => task.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
