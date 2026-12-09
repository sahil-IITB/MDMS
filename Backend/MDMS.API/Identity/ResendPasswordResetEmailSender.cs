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
        var safeEmail = HtmlEncoder.Default.Encode(email);
        var safeLink = HtmlEncoder.Default.Encode(resetLink);
        var message = CreateMessage(email);
        message.Subject = "Reset your MDMS password";
        message.HtmlBody = $"<p>We received a request to reset the password for {safeEmail}.</p><p><a href=\"{safeLink}\">Reset your password</a></p><p>This link expires in one hour. If you did not request a reset, you can ignore this email.</p>";
        message.TextBody = $"We received a request to reset the password for {email}.\n\nReset your password: {resetLink}\n\nThis link expires in one hour. If you did not request a reset, you can ignore this email.";
        await SendAsync(message, cancellationToken);
    }
    public async Task SendAccountSetupLinkAsync(
        string email, string setupLink, CancellationToken cancellationToken = default)
    {
        var message = CreateMessage(email);
        message.Subject = "Your MDMS account has been created";
        var safeLink = HtmlEncoder.Default.Encode(setupLink);
        message.HtmlBody = $"<p>Your zone administrator created an MDMS account for you.</p><p><a href=\"{safeLink}\">Set your MDMS password</a></p><p>This link expires in one hour. You can request a new link from the MDMS sign-in page.</p>";
        message.TextBody = $"Your zone administrator created an MDMS account for you. Set your password: {setupLink}\n\nThis link expires in one hour.";
        await SendAsync(message, cancellationToken);
    }

    public async Task SendCredentialsAsync(string email, string password)
    {
        var message = CreateMessage(email);
        message.Subject = "Your MDMS account";
        var safeEmail = HtmlEncoder.Default.Encode(email);
        var safePassword = HtmlEncoder.Default.Encode(password);
        message.HtmlBody = $"<p>Your MDMS account is ready.</p><p>Email: {safeEmail}<br>Password: {safePassword}</p><p>Change your password from your profile after signing in.</p>";
        message.TextBody = $"Your MDMS account is ready.\nEmail: {email}\nPassword: {password}\nChange your password from your profile after signing in.";
        await SendAsync(message, CancellationToken.None);
    }

    private async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var result = await resend.EmailSendAsync(message, cancellationToken);
        if (!result.Success)
        {
            throw new InvalidOperationException("Resend rejected the MDMS email.");
        }
    }

    private EmailMessage CreateMessage(string email)
    {
        var from = configuration["Email:Resend:From"];
        if (string.IsNullOrWhiteSpace(configuration["Email:Resend:ApiKey"])
            || string.IsNullOrWhiteSpace(from))
        {
            throw new InvalidOperationException(
                "Configure Email:Resend:ApiKey and Email:Resend:From before sending MDMS emails.");
        }

        var message = new EmailMessage { From = from };
        message.To.Add(email);
        return message;
    }
}
