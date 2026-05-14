using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using backend.Infrastructure.Persistence;

namespace backend.Infrastructure.Configurations
{
    public class MatchConfiguration : IEntityTypeConfiguration<Match>
    {
        public void Configure(EntityTypeBuilder<Match> builder)
        {
            builder.ToTable("matches");
            builder.HasKey(m => m.Id);
            
            builder.Property(m => m.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
                
            builder.Property(m => m.UserId)
                .IsRequired()
                .HasColumnName("user_id");
                
            builder.Property(m => m.Result)
                .IsRequired()
                .HasConversion<string>()
                .HasColumnName("result");
                
            builder.Property(m => m.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");

            // 인덱스 설정
            builder.HasIndex(m => m.UserId)
                .HasDatabaseName("idx_matches_user_id");
                
            builder.HasIndex(m => m.CreatedAt)
                .HasDatabaseName("idx_matches_created_at");

            // 외래키 관계 설정
            builder.HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .HasConstraintName("fk_matches_user_id")
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
