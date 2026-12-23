using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace Schuldenbuch.Core.Services
{
    public interface IMailService
    {
        Task SendAsync(string to, string subject, string body);
    }

    public class MailService : IMailService
    {
        private readonly IConfiguration _config;

        public MailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var smtp = _config.GetSection("Smtp");

            using var message = new MailMessage
            {
                From = new MailAddress(smtp["FromAddress"]!, smtp["FromName"]),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            message.To.Add(to);

            using var client = new SmtpClient(smtp["Host"], int.Parse(smtp["Port"] ?? "587"))
            {
                Credentials = new NetworkCredential(smtp["User"], smtp["Password"]),
                EnableSsl = true
            };

            await client.SendMailAsync(message);
        }
    }
}