using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Meters;

namespace MDMS.API.Controllers.Enterprise;

public sealed class MeterUpdateRequest
{
    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Address { get; init; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 1)]
    public string Tariff { get; init; } = string.Empty;

    public MeterUpdateDto ToDto() => new(Address, Tariff);
}
