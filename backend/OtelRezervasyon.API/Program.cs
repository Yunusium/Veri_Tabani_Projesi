using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OtelRezervasyon.API.Middleware;
using OtelRezervasyon.API.Repositories;
using OtelRezervasyon.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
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
        Description = "JWT Token girin. Örnek: eyJhbGciOiJIUzI1NiIs..."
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
builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Katmanlı Mimari DI Kayıtları (Repository -> Service)
builder.Services.AddSingleton<IDbConnectionFactory, MySqlConnectionFactory>();
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton<BildirimService>();

builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<OtelYonetimRepository>();
builder.Services.AddScoped<RezervasyonRepository>();
builder.Services.AddScoped<KonaklamaRepository>();
builder.Services.AddScoped<RaporRepository>();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<OtelYonetimService>();
builder.Services.AddScoped<RezervasyonService>();
builder.Services.AddScoped<KonaklamaService>();
builder.Services.AddScoped<RaporService>();

var app = builder.Build();

// Örnek veri SQL'indeki yer tutucu şifreleri başlangıçta gerçek BCrypt hash'ine yükselt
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
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Otel Rezervasyon API v1");
});

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
