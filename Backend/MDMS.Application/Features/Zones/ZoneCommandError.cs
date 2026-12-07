namespace MDMS.Application.Features.Zones;

public enum ZoneCommandError
{
    ZoneNotFound,
    AdminNotFound,
    AdminInactive,
    AdminMustHaveZoneAdminRole,
    AdminAlreadyAssigned,
    AdminEmailInUse,
    AdminCreationFailed
}
