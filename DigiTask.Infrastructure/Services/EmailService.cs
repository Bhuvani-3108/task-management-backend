using DigiTask.Application.Interfaces;
using DigiTask.Infrastructure.Helpers;
using DigiTask.Infrastructure.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace DigiTask.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;

        public EmailService(IOptions<EmailSettings> emailSettings)
        {
            _emailSettings = emailSettings.Value;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body)
        {
            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress("DigiTask", _emailSettings.Email));

            message.To.Add(
                MailboxAddress.Parse(toEmail));

            message.Subject = subject;

            message.Body = new TextPart("html")
            {
                Text = body
            };

            using var smtp = new SmtpClient();

            // Bypass SSL certificate validation errors (e.g. self-signed certs, antivirus inspection, proxy)
            smtp.ServerCertificateValidationCallback = (s, c, h, e) => true;
            smtp.CheckCertificateRevocation = false;

            await smtp.ConnectAsync(
                _emailSettings.Host,
                _emailSettings.Port,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(
                _emailSettings.Email,
                _emailSettings.Password);

            await smtp.SendAsync(message);

            await smtp.DisconnectAsync(true);
        }

        public async Task SendTaskAssignedEmailAsync(
            string toEmail,
            string assignerName,
            string taskName,
            string priority,
            DateTime dueDate,
            string taskUrl,
            string assignMessage)
        {
            var body = EmailTemplateHelper.GetTaskAssignedTemplate(
                assignerName,
                taskName,
                priority,
                dueDate,
                taskUrl,
                assignMessage);

            await SendEmailAsync(
                toEmail,
                taskName,
                body);
        }

        public async Task SendStatusUpdatedEmailAsync(
            string toEmail,
            string updatedBy,
            string title,
            string oldStatus,
            string newStatus,
            string taskUrl,
            string updateMessage)
        {
            var body = EmailTemplateHelper.GetStatusUpdatedTemplate(
                updatedBy,
                title,
                oldStatus,
                newStatus,
                taskUrl,
                updateMessage);

            await SendEmailAsync(
                toEmail,
                $"{title} Status Updated",
                body);
        }

        public async Task SendPasswordResetLinkEmailAsync(
            string toEmail,
            string userName,
            string resetLink,
            int expiryMinutes)
        {
            var body = EmailTemplateHelper.GetPasswordResetLinkTemplate(
                userName,
                resetLink,
                expiryMinutes);

            await SendEmailAsync(
                toEmail,
                "DigiTask - Reset Your Password",
                body);
        }



    }
}