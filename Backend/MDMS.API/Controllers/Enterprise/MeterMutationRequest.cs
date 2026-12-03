using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Meters;

namespace MDMS.API.Controllers.Enterprise;

public sealed class MeterMutationRequest
{
    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string MeterNo { get; init; } = string.Empty;

    [Required]
    public Guid? OwnerId { get; init; }

    [Required]
    public Guid? ZoneId { get; init; }

    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Address { get; init; } = string.Empty;

    [Required]
    public DateOnly? InstalledOn { get; init; }

    [Required]
    [StringLength(60, MinimumLength = 1)]
    public string Tariff { get; init; } = string.Empty;

    public MeterMutationDto ToDto()
    {
        return new MeterMutationDto(
            MeterNo,
            OwnerId ?? throw new InvalidOperationException("OwnerId was not validated."),
            ZoneId ?? throw new InvalidOperationException("ZoneId was not validated."),
            Address,
            InstalledOn ?? throw new InvalidOperationException("InstalledOn was not validated."),
            Tariff);
    }
}
