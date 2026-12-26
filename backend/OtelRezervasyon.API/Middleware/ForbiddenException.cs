namespace OtelRezervasyon.API.Middleware;

/// <summary>Kullanıcı giriş yapmış ama bu işlem için yetkisi yok (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
