using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using backend.Infrastructure.Persistence;

namespace backend.Infrastructure.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users");
            builder.HasKey(u => u.Id);
            
            builder.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(255)
                .HasColumnName("email");
                
            builder.Property(u => u.Nickname)
                .IsRequired()
                .HasMaxLength(50)
                .HasColumnName("nickname");
                
            builder.Property(u => u.Password)
                .IsRequired()
                .HasMaxLength(255)
                .HasColumnName("password");
                
            builder.Property(u => u.Uuid)
                .IsRequired()
                .HasMaxLength(36)
                .HasColumnName("uuid");
                
            builder.Property(u => u.Provider)
                .IsRequired()
                .HasConversion<string>()
                .HasColumnName("provider");
                
            builder.Property(u => u.ProviderId)
                .HasMaxLength(255)
                .HasColumnName("provider_id");
                
            builder.Property(u => u.Role)
                .IsRequired()
                .HasConversion<string>()
                .HasDefaultValue(UserRole.USER)
                .HasColumnName("role");
                
            builder.Property(u => u.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
                
            builder.Property(u => u.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
                
            builder.Property(u => u.Character)
                .HasColumnName("character");

            // 인덱스 설정
            builder.HasIndex(u => u.Email).IsUnique();
            builder.HasIndex(u => u.Uuid).IsUnique();
            builder.HasIndex(u => u.Nickname).IsUnique();
        }
    }
}
