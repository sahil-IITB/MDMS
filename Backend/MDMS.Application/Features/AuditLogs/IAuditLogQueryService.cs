using MDMS.Application.Features.Zones;

namespace MDMS.Application.Features.AuditLogs;

public interface IAuditLogQueryService
{
    Task<PagedResultDto<AuditLogDto>> GetAuditLogsAsync(
        AuditLogListQuery query,
        CancellationToken cancellationToken = default);
}
