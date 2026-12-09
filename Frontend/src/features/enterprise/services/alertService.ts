import { notificationsChangedEvent } from "../../end-user/services/notificationService";
import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import type {
    Alert,
    EnterpriseDashboard,
    ListParams,
    PagedResult,
} from "../types/enterprise.types";
import { toBackendListParams } from "./apiQuery";

export async function getAlerts(params: ListParams): Promise<PagedResult<Alert>> {
    const zoneId = params.filters?.zoneId;
    const response = await BackendAPI.get<PagedResult<Alert>>("/alerts", {
        params: {
            ...toBackendListParams(params, "CreatedAt"),
            severity:
                params.filters?.severity === undefined ||
                params.filters.severity === "all"
                    ? undefined
                    : String(params.filters.severity),
            zoneId:
                zoneId === undefined || zoneId === "" || zoneId === "all"
                    ? undefined
                    : String(zoneId),
        },
    });
    return response.data;
}

export async function updateAlertStatus(
    id: Alert["id"],
    status: Extract<Alert["status"], "Acknowledged" | "Resolved">,
): Promise<void> {
    const token = await getCsrfToken();
    await BackendAPI.patch(
        `/alerts/${encodeURIComponent(String(id))}/status`,
        { status },
        { headers: { "X-XSRF-TOKEN": token } },
    );
    window.dispatchEvent(new Event(notificationsChangedEvent));
}

export async function getOpenCriticalAlertCount(): Promise<number> {
    const response = await BackendAPI.get<EnterpriseDashboard>("/analytics/dashboard");
    return response.data.openCriticalAlertCount;
}

export async function getRecentCriticalAlerts(limit = 5): Promise<Alert[]> {
    if (!Number.isInteger(limit) || limit < 1 || limit > 100) {
        throw new RangeError("Alert limit must be between 1 and 100.");
    }

    const result = await BackendAPI.get<PagedResult<Alert>>("/alerts", {
        params: {
            page: 1,
            pageSize: limit,
            sortBy: "CreatedAt",
            sortOrder: "desc",
            severity: "Critical",
            status: "Unresolved",
        },
    });
    return result.data.items;
}
