using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Infrastructure.Configurations
{
    public class FriendRequestConfiguration : IEntityTypeConfiguration<FriendRequest>
    {
        public void Configure(EntityTypeBuilder<FriendRequest> builder)
        {
            builder.ToTable("friend_requests", t => t.HasCheckConstraint("chk_not_self_request", "from_user_id <> to_user_id"));

            builder.HasKey(fr => fr.Id);

            builder.Property(fr => fr.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            builder.Property(fr => fr.FromUserId)
                .HasColumnName("from_user_id")
                .IsRequired();

            builder.Property(fr => fr.ToUserId)
                .HasColumnName("to_user_id")
                .IsRequired();

            builder.Property(fr => fr.Status)
                .HasColumnName("status")
                .HasMaxLength(20)
                .HasDefaultValue("PENDING")
                .IsRequired();

            builder.Property(fr => fr.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            // Foreign key relationships
            builder.HasOne(fr => fr.FromUser)
                .WithMany()
                .HasForeignKey(fr => fr.FromUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(fr => fr.ToUser)
                .WithMany()
                .HasForeignKey(fr => fr.ToUserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique constraint to prevent duplicate requests
            builder.HasIndex(fr => new { fr.FromUserId, fr.ToUserId })
                .IsUnique()
                .HasDatabaseName("uk_friend_request");

        }
    }
}
