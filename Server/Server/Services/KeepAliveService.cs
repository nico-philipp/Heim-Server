/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 23.12.2026 22:49:43
 * Projekt: Server.Services
 * Datei: KeepAliveService
*/


using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Schuldenbuch.Core.Services;
using System.Globalization;

namespace Server.Services
{
    // Schickt alle 60 Tage eine Mail, damit der Brevo-SMTP-Schlüssel nicht wegen Inaktivität verfällt
    public class KeepAliveService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromDays(60);
        private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(12);

        private readonly IMailService _mail;
        private readonly IConfiguration _config;
        private readonly ILogger<KeepAliveService> _logger;
        private readonly string _stampFile;

        public KeepAliveService(
            IMailService mail,
            IConfiguration config,
            ILogger<KeepAliveService> logger,
            IWebHostEnvironment env)
        {
            _mail = mail;
            _config = config;
            _logger = logger;
            _stampFile = Path.Combine(env.ContentRootPath, "Data", "keepalive.txt");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Kurz warten, bis die App vollständig gestartet ist
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SendIfDueAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Keepalive-Mail konnte nicht gesendet werden.");
                }

                await Task.Delay(CheckEvery, stoppingToken);
            }
        }

        private async Task SendIfDueAsync()
        {
            var to = _config["Smtp:KeepAliveTo"];
            if (string.IsNullOrWhiteSpace(to))
            {
                _logger.LogWarning("Smtp:KeepAliveTo ist nicht gesetzt, Keepalive wird übersprungen.");
                return;
            }

            if (File.Exists(_stampFile) &&
                DateTimeOffset.TryParse(File.ReadAllText(_stampFile), CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var last) &&
                DateTimeOffset.UtcNow - last < Interval)
            {
                return; // noch nicht fällig
            }

            await _mail.SendAsync(
                to,
                "Keepalive Finanzmanager",
                "Automatische Aktivitätsmail, damit der SMTP-Schlüssel aktiv bleibt. Keine Aktion nötig.");

            Directory.CreateDirectory(Path.GetDirectoryName(_stampFile)!);
            File.WriteAllText(_stampFile, DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            _logger.LogInformation("Keepalive-Mail gesendet.");
        }
    }
}