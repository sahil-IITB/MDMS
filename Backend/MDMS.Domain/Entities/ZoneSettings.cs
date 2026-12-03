namespace MDMS.Domain.Entities;

public sealed class ZoneSettings
{
    public Guid ZoneId { get; set; }
    public decimal HighConsumptionThresholdKwh { get; set; }
    public decimal LowConsumptionThresholdKwh { get; set; }
    public int AbnormalReadingFrequencyMinutes { get; set; }
    public int InactiveMeterDurationHours { get; set; }
    public bool EmailNotificationsEnabled { get; set; }
    public bool SmsNotificationsEnabled { get; set; }
}
