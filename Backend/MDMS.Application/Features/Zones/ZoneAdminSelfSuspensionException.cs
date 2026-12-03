namespace MDMS.Application.Features.Zones;

public sealed class ZoneAdminSelfSuspensionException : Exception
{
    public ZoneAdminSelfSuspensionException()
        : base("A zone administrator cannot suspend their own account.")
    {
    }
}
