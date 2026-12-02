using System.Text.Encodings.Web;
using MDMS.Application.Features.Auth;
using Resend;

namespace MDMS.API.Identity;

internal sealed class ResendPasswordResetEmailSender(
    IResend resend,
    IConfiguration configuration) : IPasswordResetEmailSender
{
    public async Task SendPasswordResetLinkAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        var from = configuration["Email:Resend:From"];
        if (string.IsNullOrWhiteSpace(configuration["Email:Resend:ApiKey"])
            || string.IsNullOrWhiteSpace(from))
        {
            throw new InvalidOperationException(
                "Configure Email:Resend:ApiKey and Email:Resend:From before sending password reset emails.");
        }

        _ = cancellationToken; // The Resend SDK currently exposes this operation without a token parameter.

        var safeEmail = HtmlEncoder.Default.Encode(email);
        var safeLink = HtmlEncoder.Default.Encode(resetLink);
        var message = new EmailMessage();
        message.From = from;
        message.Subject = "Reset your MDMS password";
        message.HtmlBody = $"<p>We received a request to reset the password for {safeEmail}.</p><p><a href=\"{safeLink}\">Reset your password</a></p><p>This link expires in one hour. If you did not request a reset, you can ignore this email.</p>";
        message.TextBody = $"We received a request to reset the password for {email}.\n\nReset your password: {resetLink}\n\nThis link expires in one hour. If you did not request a reset, you can ignore this email.";
        message.To.Add(email);

        await resend.EmailSendAsync(message);
    }
}
