namespace MDMS.Domain.Entities;

public sealed class ZoneTeamMember
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public Guid? ApplicationUserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Role { get; set; } = "Field Operator";

    public string Status { get; set; } = "Invited";

    public DateTimeOffset? LastActiveAt { get; set; }

    public DateOnly JoinedOn { get; set; }

    public Zone Zone { get; set; } = null!;
}
