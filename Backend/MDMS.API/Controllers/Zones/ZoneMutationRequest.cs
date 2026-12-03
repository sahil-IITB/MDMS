using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Zones;

namespace MDMS.API.Controllers.Zones;

public sealed class ZoneMutationRequest
{
    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; init; } = string.Empty;

    [Required]
    public Guid? AdminId { get; init; }

    [Required]
    [MaxLength(160)]
    public string Location { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^\\d{6}$")]
    public string Pincode { get; init; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    public ZoneMutationDto ToDto()
    {
        return new ZoneMutationDto(
            Name,
            AdminId ?? throw new InvalidOperationException("AdminId was not validated."),
            Location,
            Pincode,
            Description);
    }
}
