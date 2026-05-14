using backend.Infrastructure.Persistence;
using backend.Repository;
using backend.Repository.Interfaces;
using backend.Services;
using backend.Services.Interfaces;
using DotNetEnv;
using Google.Cloud.Speech.V1;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using System.Text;
using static Google.Cloud.Speech.V1.LanguageCodes;

// .env 파일 로드
Env.Load(); //env파일 위치 변경시 상대 경로 지정 가능 ex) Env.Load("config/.env");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// 데이터베이스 설정
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("Default"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("Default"))
    ));

// Repository 패턴 등록
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRankingRepository, RankingRepository>();
builder.Services.AddScoped<IFriendRepository, FriendRepository>();
builder.Services.AddScoped<IMatchRepository, MatchRepository>();

// Redis 설정
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    try
    {
        if (string.IsNullOrEmpty(redisConnectionString))
        {
            throw new InvalidOperationException("Redis 연결 문자열이 설정되지 않았습니다.");
        }
        return ConnectionMultiplexer.Connect(redisConnectionString);
    }
    catch (Exception ex)
    {
        // Redis 연결 실패 시 로그 출력 (서비스 컨테이너 빌드 후에 로깅
        Console.WriteLine($"Redis 연결 실패: {ex.Message}");
        throw; // 연결 실패 시 예외를 다시 던져서 애플리케이션 시작을 중단
    }
});

// JWT 설정
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"];
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

if (string.IsNullOrEmpty(secretKey))
{
    throw new InvalidOperationException("JWT SecretKey가 설정되지 않았습니다.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddSingleton<SpeechClient>(sp =>
{
    var path = Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");
    if (!string.IsNullOrWhiteSpace(path))
        return new SpeechClientBuilder { CredentialsPath = path }.Build();

    return SpeechClient.Create();
});
builder.Services.AddHttpClient();

// Service 등록
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IRedisService, RedisService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRankingService, RankingService>();
builder.Services.AddScoped<IFriendService, FriendService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<IVoiceService, VoiceService>();

// 점수 산정 서비스 싱글톤 등록
builder.Services.AddSingleton<IScoreService, ScoreService>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseWebSockets();

// 개발에서만 DB EnsureCreated 하는 건 그대로 두고 OK
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        try
        {
            context.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "데이터베이스 생성 중 오류가 발생했습니다.");
        }
    }
}

// --- Nginx 뒤에서 원격 IP/프로토콜 보존 (리다이렉트/링크 이슈 방지) ---
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

/////////////
// swagger //
/////////////

// 스위치(설정값) 읽기: 기본 true, 환경변수나 appsettings로 제어
var swaggerEnabled = builder.Configuration.GetValue<bool>("Swagger:Enabled", true);

// Swagger: 개발 한정 X → 스위치로 제어
if (swaggerEnabled)
{
    app.UseSwagger(); // /swagger/v1/swagger.json
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
        c.RoutePrefix = "swagger"; // https://<도메인>/swagger
    });
}

// 데이터베이스 마이그레이션 자동 실행 (개발 환경에서만)
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        try
        {
            context.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "데이터베이스 생성 중 오류가 발생했습니다.");
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
