namespace MDMS.Application.Features.Users;

public enum UserRoleChangeError
{
    UserNotFound,
    RoleChangeNotAllowed,
    ConsumerOwnsMeters,
    ZoneAdminAssignedToZone,
    TargetRoleUnavailable
}
