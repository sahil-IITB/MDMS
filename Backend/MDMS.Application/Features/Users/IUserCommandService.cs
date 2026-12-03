namespace MDMS.Application.Features.Users;

public interface IUserCommandService
{
    Task<UserRoleChangeError?> UpdateRoleAsync(
        Guid userId,
        AssignableUserRole role,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
