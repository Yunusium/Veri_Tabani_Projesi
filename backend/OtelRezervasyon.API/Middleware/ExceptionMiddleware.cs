using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using MySqlConnector;

namespace OtelRezervasyon.API.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        HttpStatusCode status;
        string message;

        switch (ex)
        {
            case UnauthorizedAccessException uex:
                status = HttpStatusCode.Unauthorized;
                message = uex.Message;
                break;
            case ForbiddenException fex:
                status = HttpStatusCode.Forbidden;
                message = fex.Message;
                break;
            case KeyNotFoundException kex:
                status = HttpStatusCode.NotFound;
                message = kex.Message;
                break;
            case InvalidOperationException iex:
                status = HttpStatusCode.BadRequest;
                message = iex.Message;
                break;
            case MySqlException mex:
                (status, message) = MapMySqlException(mex);
                _logger.LogWarning(mex, "MySQL Hatası ({SqlState} / {Number}): {Message}", mex.SqlState, mex.Number, mex.Message);
                break;
            default:
                status = HttpStatusCode.InternalServerError;
                // Ayrıntı yalnızca geliştirme ortamında kullanıcıya gösterilir; log'a her zaman yazılır.
                message = _env.IsDevelopment()
                    ? "Sunucu hatası oluştu: " + ex.Message
                    : "Sunucu hatası oluştu.";
                _logger.LogError(ex, "Beklenmeyen hata");
                break;
        }

        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = (int)status;

        var payload = JsonSerializer.Serialize(new
        {
            hata = message,
            durumKodu = (int)status
        });
        await context.Response.WriteAsync(payload);
    }

    private static (HttpStatusCode, string) MapMySqlException(MySqlException mex)
    {
       
        if (mex.Number == 1644 || mex.SqlState == "45000")
        {
            // Oda çakışması (trigger) → 409. Diğer SIGNAL hataları (geçersiz girdi) → 400.
            return mex.Message.Contains("zaten rezerve", StringComparison.OrdinalIgnoreCase)
                ? (HttpStatusCode.Conflict, $"Veritabanı Kuralı / Trigger: {mex.Message}")
                : (HttpStatusCode.BadRequest, $"Veritabanı Kuralı / Trigger: {mex.Message}");
        }

        return mex.Number switch
        {
            1062 => (HttpStatusCode.Conflict, $"Tekrarlanan kayıt (UNIQUE ihlali): {mex.Message}"),
            1451 or 1452 => (HttpStatusCode.Conflict, $"İlişkisel bütünlük (FOREIGN KEY) hatası: {mex.Message}"),
            3819 => (HttpStatusCode.BadRequest, $"CHECK kısıtı ihlali (Transaction ROLLBACK uygulandıysa değişiklikler geri alındı): {mex.Message}"),
            _ => (HttpStatusCode.BadRequest, $"Veritabanı hatası (#{mex.Number}): {mex.Message}")
        };
    }
}
