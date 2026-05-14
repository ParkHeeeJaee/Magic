using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using backend.Infrastructure.Persistence;

namespace backend.Infrastructure.Configurations
{
    public class SoloRankingConfiguration : IEntityTypeConfiguration<SoloRanking>
    {
        public void Configure(EntityTypeBuilder<SoloRanking> builder)
        {
            builder.ToTable("solo_rankings");

            builder.HasKey(sr => sr.UserId);

            builder.Property(sr => sr.UserId)
                .HasColumnName("user_id")
                .HasComment("users.id 참조, PK");

            builder.Property(sr => sr.Score)
                .HasColumnName("score")
                .HasDefaultValue(1000)
                .HasComment("누적 점수");

            builder.Property(sr => sr.Wins)
                .HasColumnName("wins")
                .HasDefaultValue(0)
                .HasComment("총 승리 횟수");

            builder.Property(sr => sr.Losses)
                .HasColumnName("losses")
                .HasDefaultValue(0)
                .HasComment("총 패배 횟수");

            builder.Property(sr => sr.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.Property(sr => sr.UpdatedAt)
                .HasColumnName("updated_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP");

            // Foreign Key 설정
            builder.HasOne(sr => sr.User)
                .WithOne()
                .HasForeignKey<SoloRanking>(sr => sr.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
