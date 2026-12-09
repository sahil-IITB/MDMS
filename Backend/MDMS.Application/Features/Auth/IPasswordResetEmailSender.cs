namespace MDMS.Application.Features.Auth;

public interface IPasswordResetEmailSender
{
    Task SendCredentialsAsync(string email, string password);

    Task SendAccountSetupLinkAsync(string email, string setupLink, CancellationToken cancellationToken = default);

    Task SendPasswordResetLinkAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default);
}
