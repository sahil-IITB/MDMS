namespace MDMS.Application.Features.Settings;

public interface IEnterpriseSettingsService
{
    Task<EnterpriseSettingsDto?> GetAsync(
        CancellationToken cancellationToken = default);

    Task<EnterpriseSettingsDto?> UpdateAsync(
        EnterpriseSettingsDto settings,
        CancellationToken cancellationToken = default);
}
