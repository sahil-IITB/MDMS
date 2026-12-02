import { ENDPOINTS } from "../types/enterprise.constants";
import type { Alert, ListParams, PagedResult } from "../types/enterprise.types";
import { fetchCount, fetchPaged } from "./query";

export const getAlerts = (
    params: ListParams,
): Promise<PagedResult<Alert>> => fetchPaged<Alert>(ENDPOINTS.alerts, params);

export const getOpenCriticalAlertCount = (): Promise<number> =>
    fetchCount(ENDPOINTS.alerts, {
        severity: "Critical",
        "status:ne": "Resolved",
    });

export async function getRecentCriticalAlerts(limit = 5): Promise<Alert[]> {
    const result = await fetchPaged<Alert>(ENDPOINTS.alerts, {
        page: 1,
        pageSize: limit,
        sortBy: "createdAt",
        sortOrder: "desc",
        filters: {
            severity: "Critical",
            "status:ne": "Resolved",
        },
    });
    return result.items;
}
