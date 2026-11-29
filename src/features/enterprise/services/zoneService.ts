import API from "../../../services/http";
import { ENDPOINTS, ROLES } from "../types/enterprise.constants";
import type {
    Id,
    ListParams,
    PagedResult,
    Zone,
    ZoneSummary,
} from "../types/enterprise.types";
import { fetchCount, fetchList, fetchPaged } from "./query";

export const getZones = (
    params: ListParams,
): Promise<PagedResult<Zone>> =>
    fetchPaged<Zone>(ENDPOINTS.enterpriseZones, params);

export const getAllZones = (): Promise<Zone[]> =>
    fetchList<Zone>(ENDPOINTS.enterpriseZones, { _sort: "name" });

export async function getZoneById(id: Id): Promise<Zone> {
    const response = await API.get<Zone>(`${ENDPOINTS.enterpriseZones}/${id}`);
    return response.data;
}

export const getZoneCount = (): Promise<number> =>
    fetchCount(ENDPOINTS.enterpriseZones);

export async function getZoneSummary(zoneId: Id): Promise<ZoneSummary> {
    const zone = String(zoneId);
    const [totalMeters, activeMeters, consumers, openAlerts] = await Promise.all([
        fetchCount(ENDPOINTS.meters, { zoneId: zone }),
        fetchCount(ENDPOINTS.meters, { zoneId: zone, status: "Active" }),
        fetchCount(ENDPOINTS.users, {
            zoneId: zone,
            role: ROLES.consumer,
        }),
        fetchCount(ENDPOINTS.alerts, { zoneId: zone, "status:ne": "Resolved" }),
    ]);

    return { totalMeters, activeMeters, consumers, openAlerts };
}
