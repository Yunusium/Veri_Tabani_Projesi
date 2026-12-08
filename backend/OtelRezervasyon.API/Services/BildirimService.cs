using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Services;

public class BildirimService
{
    private readonly IConfiguration _config;
    private readonly ILogger<BildirimService> _logger;
    private readonly ConcurrentQueue<BildirimLog> _logs = new();
    private int _nextId;

    public BildirimService(IConfiguration config, ILogger<BildirimService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task GonderAsync(string aliciEposta, string konu, string icerik)
    {
        var enabled = _config.GetValue<bool>("Email:Enabled");
        var durum = "SimuleEdildi";

        if (enabled)
        {
            try
            {
                var host = _config["Email:SmtpHost"] ?? "";
                var port = _config.GetValue<int>("Email:SmtpPort", 587);
                var senderEmail = _config["Email:SenderEmail"] ?? "";
                var senderName = _config["Email:SenderName"] ?? "Otel Rezervasyon";
                var username = _config["Email:Username"] ?? "";
                var password = _config["Email:Password"] ?? "";

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(username, password)
                };
                using var mail = new MailMessage(
                    new MailAddress(senderEmail, senderName),
                    new MailAddress(aliciEposta))
                {
                    Subject = konu,
                    Body = icerik
                };
                await client.SendMailAsync(mail);
                durum = "Gonderildi (SMTP)";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SMTP e-posta gönderilemedi, simülasyon kaydı tutuluyor.");
                durum = $"SMTP Hatasi (Kayit Tutuldu): {ex.Message}";
            }
        }

        _logger.LogInformation("E-posta Bildirimi [{Durum}] -> {Alici}: {Konu}", durum, aliciEposta, konu);
        _logs.Enqueue(new BildirimLog
        {
            Id = Interlocked.Increment(ref _nextId),
            AliciEposta = aliciEposta,
            Konu = konu,
            Icerik = icerik,
            Durum = durum,
            GonderimZamani = DateTime.Now
        });

        while (_logs.Count > 100 && _logs.TryDequeue(out _)) { }
    }

    public List<BildirimLog> GetBildirimler() => _logs.Reverse().ToList();
}
