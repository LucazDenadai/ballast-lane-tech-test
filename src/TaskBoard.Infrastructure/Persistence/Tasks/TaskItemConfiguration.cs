using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Tasks;

/// <summary>The <c>tasks</c> table of ADR-0003.</summary>
internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    /// <summary>Long enough for every status name, stored as text so the database reads like the board.</summary>
    private const int StatusMaxLength = 20;

    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("tasks");
        builder.HasKey(task => task.Id).HasName("pk_tasks");

        builder.Property(task => task.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(task => task.OwnerId).HasColumnName("owner_id");
        builder.Property(task => task.Title).HasColumnName("title").HasMaxLength(TaskItem.TitleMaxLength);
        builder.Property(task => task.Description).HasColumnName("description").HasMaxLength(TaskItem.DescriptionMaxLength);
        builder.Property(task => task.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(StatusMaxLength);
        builder.Property(task => task.DueDate).HasColumnName("due_date");
        builder.Property(task => task.CreatedAt).HasColumnName("created_at");
        builder.Property(task => task.UpdatedAt).HasColumnName("updated_at");

        builder.HasOne<User>().WithMany().HasForeignKey(task => task.OwnerId)
            .HasConstraintName("fk_tasks_users_owner_id").OnDelete(DeleteBehavior.Cascade);

        // Every query is scoped to one owner (ADR-0001).
        builder.HasIndex(task => task.OwnerId).HasDatabaseName("ix_tasks_owner_id");
    }
}
