namespace MDMS.Application.Features.Meters;

public enum MeterCommandError
{
    MeterNotFound,
    MeterNumberAlreadyExists,
    ZoneNotFound,
    ZoneInactive,
    ConsumerNotFound,
    ConsumerInactive,
    ConsumerMustBelongToSelectedZone
}
