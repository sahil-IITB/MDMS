namespace MDMS.Application.Features.Auth;

public interface IPasswordResetEmailSender
{
    Task SendCredentialsAsync(string email, string password);

    Task SendPasswordResetLinkAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default);
}
