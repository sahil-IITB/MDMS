namespace MDMS.Application.Features.Zones;

public sealed class ZoneUserAlreadyExistsException : Exception
{
    public ZoneUserAlreadyExistsException()
        : base("A user with this email address already exists.")
    {
    }
}
