using MDMS.Application.Features.Zones;

namespace MDMS.Application.Features.Users;

public interface IUserQueryService
{
    Task<PagedResultDto<EnterpriseUserDto>> GetUsersAsync(
        EnterpriseUserListQuery query,
        CancellationToken cancellationToken = default);
}
