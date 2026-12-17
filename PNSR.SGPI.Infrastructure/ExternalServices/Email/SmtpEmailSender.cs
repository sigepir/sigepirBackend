using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices.Email;

/// <summary>
/// Adaptador de envío de correos institucionales MVCS/PNSR.
/// Soporta SMTP real (STARTTLS/SSL), FILE_PREVIEW (guarda .html para inspección en Dev/QA) y LOG_ONLY.
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<EmailOptions> optionsAccessor,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public string ProviderMode => (optionsAccessor.Value.Provider ?? "SMTP").Trim().ToUpperInvariant();

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var opts = optionsAccessor.Value;
        var mode = ProviderMode;

        if (!opts.Enabled)
        {
            logger.LogInformation("Envío de correo omitido (EmailSettings:Enabled=false). Destinatario: {To}, Asunto: {Subject}",
                message.ToAddress, message.Subject);
            return new EmailSendResult(false, "DISABLED", ErrorMessage: "El servicio de correo electrónico está deshabilitado en la configuración.");
        }

        if (string.IsNullOrWhiteSpace(message.ToAddress) || !IsValidEmail(message.ToAddress))
        {
            return new EmailSendResult(false, mode, ErrorMessage: $"Dirección de correo destino inválida: '{message.ToAddress}'.");
        }

        if (mode == "LOG_ONLY")
        {
            logger.LogInformation(
                "[EMAIL LOG_ONLY] Para={To} ({Name}) | Asunto={Subject} | HtmlBytes={Bytes}",
                message.ToAddress, message.ToDisplayName, message.Subject, Encoding.UTF8.GetByteCount(message.HtmlBody));
            return new EmailSendResult(true, "LOG_ONLY");
        }

        if (mode == "FILE_PREVIEW")
        {
            return await SavePreviewFileAsync(opts, message, ct);
        }

        return await SendViaSmtpAsync(opts, message, ct);
    }

    private async Task<EmailSendResult> SavePreviewFileAsync(EmailOptions opts, EmailMessage message, CancellationToken ct)
    {
        try
        {
            var baseDir = Path.IsPathRooted(opts.PreviewOutputDirectory)
                ? opts.PreviewOutputDirectory
                : Path.Combine(AppContext.BaseDirectory, opts.PreviewOutputDirectory);

            Directory.CreateDirectory(baseDir);

            var safeRecipient = SanitizeFileName(message.ToAddress);
            var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{safeRecipient}.html";
            var fullPath = Path.Combine(baseDir, fileName);

            await File.WriteAllTextAsync(fullPath, message.HtmlBody, Encoding.UTF8, ct);

            logger.LogInformation(
                "[EMAIL FILE_PREVIEW] Correo MVCS guardado en {Path} | Para={To} | Asunto={Subject}",
                fullPath, message.ToAddress, message.Subject);

            return new EmailSendResult(true, "FILE_PREVIEW", PreviewFilePath: fullPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al guardar vista previa de correo HTML en disco.");
            return new EmailSendResult(false, "FILE_PREVIEW", ErrorMessage: ex.Message);
        }
    }

    private async Task<EmailSendResult> SendViaSmtpAsync(EmailOptions opts, EmailMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(opts.SmtpHost))
        {
            return new EmailSendResult(false, "SMTP", ErrorMessage: "EmailSettings:SmtpHost no está configurado.");
        }

        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(opts.FromAddress, opts.FromDisplayName, Encoding.UTF8),
                Subject = message.Subject,
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };

            mail.To.Add(new MailAddress(message.ToAddress, message.ToDisplayName, Encoding.UTF8));

            if (!string.IsNullOrWhiteSpace(opts.ReplyToAddress) && IsValidEmail(opts.ReplyToAddress))
            {
                mail.ReplyToList.Add(new MailAddress(opts.ReplyToAddress));
            }

            if (message.CcAddresses is not null)
            {
                foreach (var cc in message.CcAddresses.Where(IsValidEmail))
                {
                    mail.CC.Add(new MailAddress(cc));
                }
            }

            // Multipart/alternative: texto plano + HTML MVCS para mejor entregabilidad (SPF/DKIM/DMARC)
            var plainView = AlternateView.CreateAlternateViewFromString(
                message.PlainTextBody, Encoding.UTF8, MediaTypeNames.Text.Plain);
            var htmlView = AlternateView.CreateAlternateViewFromString(
                message.HtmlBody, Encoding.UTF8, MediaTypeNames.Text.Html);

            mail.AlternateViews.Add(plainView);
            mail.AlternateViews.Add(htmlView);

            using var smtp = new SmtpClient(opts.SmtpHost, opts.SmtpPort)
            {
                EnableSsl = opts.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = Math.Clamp(opts.TimeoutSeconds, 5, 120) * 1000
            };

            var hasCredentials = !string.IsNullOrWhiteSpace(opts.Username)
                && !opts.Username.Contains("CONFIGURAR_EN_", StringComparison.OrdinalIgnoreCase);

            if (hasCredentials)
            {
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(opts.Username, opts.Password);
            }

            await smtp.SendMailAsync(mail, ct);

            logger.LogInformation(
                "[EMAIL SMTP] Correo enviado correctamente a {To} vía {Host}:{Port} | Asunto={Subject}",
                message.ToAddress, opts.SmtpHost, opts.SmtpPort, message.Subject);

            return new EmailSendResult(true, "SMTP");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error al enviar correo SMTP a {To} vía {Host}:{Port}.",
                message.ToAddress, opts.SmtpHost, opts.SmtpPort);
            return new EmailSendResult(false, "SMTP", ErrorMessage: ex.Message);
        }
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            var addr = new MailAddress(email.Trim());
            return addr.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string SanitizeFileName(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            sb.Append(char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.' ? ch : '_');
        }
        return sb.ToString();
    }
}
