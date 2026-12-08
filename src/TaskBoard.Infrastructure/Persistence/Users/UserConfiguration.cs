using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

/// <summary>The <c>users</c> table of ADR-0003.</summary>
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailIndex = "ix_users_email";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id).HasName("pk_users");

        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(User.EmailMaxLength);
        builder.Property(user => user.Name).HasColumnName("name").HasMaxLength(User.NameMaxLength);
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash");
        builder.Property(user => user.CreatedAt).HasColumnName("created_at");

        // Stored lower-case by the entity, so a plain unique index is case-insensitive in practice.
        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName(EmailIndex);
    }
}
