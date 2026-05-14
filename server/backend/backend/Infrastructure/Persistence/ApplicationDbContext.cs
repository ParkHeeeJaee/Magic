using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence
{
    public sealed class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<SoloRanking> SoloRankings => Set<SoloRanking>();
        public DbSet<TeamRanking> TeamRankings => Set<TeamRanking>();
        public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
        public DbSet<Friend> Friends => Set<Friend>();
        public DbSet<Match> Matches => Set<Match>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }

    public enum AuthProvider { SSAFY, LOCAL, GOOGLE }
    public enum UserRole { USER, ADMIN }

    public sealed class User
    {
        public long Id { get; set; }
        public string Email { get; set; } = default!;
        public string Nickname { get; set; } = default!;
        public string Password { get; set; } = default!;
        public string Uuid { get; set; } = default!;
        public AuthProvider Provider { get; set; }
        public string? ProviderId { get; set; }
        public UserRole Role { get; set; }
        public int? Character { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}