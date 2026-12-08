using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

/// <summary>The <c>refresh_tokens</c> table of ADR-0003.</summary>
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(token => token.Id).HasName("pk_refresh_tokens");

        builder.Property(token => token.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(token => token.UserId).HasColumnName("user_id");
        builder.Property(token => token.TokenHash).HasColumnName("token_hash").HasMaxLength(RefreshToken.TokenHashLength);
        builder.Property(token => token.CreatedAt).HasColumnName("created_at");
        builder.Property(token => token.ExpiresAt).HasColumnName("expires_at");
        builder.Property(token => token.RevokedAt).HasColumnName("revoked_at");
        builder.Property(token => token.ReplacedById).HasColumnName("replaced_by_id");

        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId)
            .HasConstraintName("fk_refresh_tokens_users_user_id").OnDelete(DeleteBehavior.Cascade);

        // Every refresh looks a token up by its hash; reuse detection revokes by user.
        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("ix_refresh_tokens_token_hash");
        builder.HasIndex(token => token.UserId).HasDatabaseName("ix_refresh_tokens_user_id");
    }
}
