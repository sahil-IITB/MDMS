namespace MDMS.Application.Features.Users;

public interface IUserCommandService
{
    Task<bool> UpdateDetailsAsync(Guid userId, string name, string? phone, Guid actorId, CancellationToken cancellationToken);

    Task<UserRoleChangeError?> UpdateRoleAsync(
        Guid userId,
        AssignableUserRole role,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
