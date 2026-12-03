namespace MDMS.Domain.Entities;

public sealed class EndUserNotification
{
    public Guid Id { get; set; }

    public Guid CustomerAccountId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public bool IsRead { get; set; }

    public string? ActionLabel { get; set; }

    public string? ActionTo { get; set; }

    public CustomerAccount CustomerAccount { get; set; } = null!;
}
