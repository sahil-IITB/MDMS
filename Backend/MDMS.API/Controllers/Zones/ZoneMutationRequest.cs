using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Zones;

namespace MDMS.API.Controllers.Zones;

public sealed class ZoneMutationRequest : IValidatableObject
{
    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; init; } = string.Empty;

    public Guid? AdminId { get; init; }

    [Required]
    [MaxLength(160)]
    public string Location { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^\\d{6}$")]
    public string Pincode { get; init; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    [Range(-90, 90)]
    public double? Latitude { get; init; }

    [Range(-180, 180)]
    public double? Longitude { get; init; }

    [StringLength(140)]
    public string? AdminName { get; init; }

    [EmailAddress, StringLength(256)]
    public string? AdminEmail { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdminId is null && (string.IsNullOrWhiteSpace(AdminName) || string.IsNullOrWhiteSpace(AdminEmail)))
        {
            yield return new ValidationResult("Select a Zone Admin or enter a name and email for a new account.", [nameof(AdminId)]);
        }
        if (AdminId.HasValue && (!string.IsNullOrWhiteSpace(AdminName) || !string.IsNullOrWhiteSpace(AdminEmail)))
        {
            yield return new ValidationResult("Choose either an existing admin or a new account.", [nameof(AdminId)]);
        }
        if (Latitude.HasValue != Longitude.HasValue ||
            (Latitude is double latitude && !double.IsFinite(latitude)) ||
            (Longitude is double longitude && !double.IsFinite(longitude)))
        {
            yield return new ValidationResult("Provide both valid map coordinates or leave both empty.", [nameof(Latitude), nameof(Longitude)]);
        }
    }

    public ZoneMutationDto ToDto()
    {
        return new ZoneMutationDto(
            Name,
            AdminId ?? Guid.Empty,
            Location,
            Pincode,
            Description,
            Latitude,
            Longitude,
            AdminName,
            AdminEmail);
    }
}
