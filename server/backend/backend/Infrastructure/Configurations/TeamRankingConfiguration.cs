using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using backend.Infrastructure.Persistence;

namespace backend.Infrastructure.Configurations
{
    public class TeamRankingConfiguration : IEntityTypeConfiguration<TeamRanking>
    {
        public void Configure(EntityTypeBuilder<TeamRanking> builder)
        {
            builder.ToTable("team_rankings");

            builder.HasKey(tr => tr.UserId);

            builder.Property(tr => tr.UserId)
                .HasColumnName("user_id")
                .HasComment("users.id 참조, PK");

            builder.Property(tr => tr.Score)
                .HasColumnName("score")
                .HasDefaultValue(1000)
                .HasComment("누적 점수");

            builder.Property(tr => tr.Wins)
                .HasColumnName("wins")
                .HasDefaultValue(0)
                .HasComment("총 승리 횟수");

            builder.Property(tr => tr.Losses)
                .HasColumnName("losses")
                .HasDefaultValue(0)
                .HasComment("총 패배 횟수");

            builder.Property(tr => tr.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.Property(tr => tr.UpdatedAt)
                .HasColumnName("updated_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP");

            // Foreign Key 설정
            builder.HasOne(tr => tr.User)
                .WithOne()
                .HasForeignKey<TeamRanking>(tr => tr.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
