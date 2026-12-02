namespace MDMS.Application.Features.Auth;

public interface IPasswordResetEmailSender
{
    Task SendPasswordResetLinkAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default);
}
