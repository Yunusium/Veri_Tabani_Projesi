using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OtelRezervasyon.API.Middleware;
using OtelRezervasyon.API.Repositories;
using OtelRezervasyon.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Model doğrulama hataları da API'nin diğer hata biçimiyle aynı olsun: { hata, durumKodu, detaylar }
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var detaylar = ctx.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    x => x.Key,
                    x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            return new BadRequestObjectResult(new
            {
                hata = "Girdi doğrulaması başarısız.",
                durumKodu = 400,
                detaylar
            });
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Otel Rezervasyon ve Konaklama Yönetim Sistemi API",
        Version = "v1",
        Description = "MySQL Stored Procedure, View, Trigger ve Transaction destekli katmanlı .NET 8 REST API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Token girin (yalnızca token, 'Bearer ' öneki olmadan)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key eksik.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
// CORS: yalnızca yapılandırmadaki kaynaklara izin verilir (arayüz aynı kaynaktan sunulduğu için normalde gerekmez).
var izinliOriginler = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5000" };
builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(policy => policy.WithOrigins(izinliOriginler).AllowAnyHeader().AllowAnyMethod());
});

// Kaba kuvvet denemelerine karşı: giriş ve kayıt uçları IP başına dakikada 10 istekle sınırlı.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var yol = ctx.Request.Path;
        var girisVeyaKayit = HttpMethods.IsPost(ctx.Request.Method)
            && (yol.StartsWithSegments("/api/auth/login") || yol.StartsWithSegments("/api/auth/register"));

        if (girisVeyaKayit)
        {
            var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";
            return RateLimitPartition.GetFixedWindowLimiter("auth:" + ip, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        }
        return RateLimitPartition.GetNoLimiter("diger");
    });
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync(
            "{\"hata\":\"Çok fazla deneme. Bir dakika sonra tekrar deneyin.\",\"durumKodu\":429}", ct);
    };
});

builder.Services.AddSingleton<IDbConnectionFactory, MySqlConnectionFactory>();
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton<BildirimService>();

builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<OtelYonetimRepository>();
builder.Services.AddScoped<RezervasyonRepository>();
builder.Services.AddScoped<KonaklamaRepository>();
builder.Services.AddScoped<RaporRepository>();
builder.Services.AddScoped<MisafirGisheRepository>();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<OtelYonetimService>();
builder.Services.AddScoped<RezervasyonService>();
builder.Services.AddScoped<KonaklamaService>();
builder.Services.AddScoped<RaporService>();

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
        await authService.EnsureDemoPasswordsAsync();
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Demo şifre hash yükseltmesi atlandı (MySQL bağlantısı veya tablo henüz hazır değil olabilir).");
    }
}

app.UseMiddleware<ExceptionMiddleware>();
// Swagger yalnızca geliştirme ortamında açık (üretimde API şeması dışarı verilmez).
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Otel Rezervasyon API v1");
    });
}

app.UseCors();
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
