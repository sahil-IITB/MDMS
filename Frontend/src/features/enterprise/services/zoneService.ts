import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import { ENDPOINTS } from "../types/enterprise.constants";
import type {
    Id,
    ListParams,
    PagedResult,
    Zone,
    ZoneMutation,
    ZoneSummary,
} from "../types/enterprise.types";
import { fetchCount } from "./query";
import { toBackendListParams } from "./apiQuery";

export async function getZones(params: ListParams): Promise<PagedResult<Zone>> {
    const response = await BackendAPI.get<PagedResult<Zone>>("/zones", {
        params: toBackendListParams(params, "ZoneCode"),
    });

    return response.data;
}

export const getAllZones = (): Promise<Zone[]> =>
    getZones({ page: 1, pageSize: 100, sortBy: "Name", sortOrder: "asc" }).then(
        (result) => result.items,
    );

export async function getZoneById(id: Id): Promise<Zone> {
    const response = await BackendAPI.get<Zone>(`/zones/${encodeURIComponent(String(id))}`);
    return response.data;
}

export async function saveZone(
    id: Id | null,
    zone: ZoneMutation,
): Promise<Zone> {
    const token = await getCsrfToken();
    const response = id === null
        ? await BackendAPI.post<Zone>("/zones", zone, {
              headers: { "X-XSRF-TOKEN": token },
          })
        : await BackendAPI.put<Zone>(`/zones/${encodeURIComponent(String(id))}`, zone, {
              headers: { "X-XSRF-TOKEN": token },
          });
    return response.data;
}

export async function updateZoneStatus(
    id: Id,
    status: Zone["status"],
): Promise<Zone> {
    const token = await getCsrfToken();
    const response = await BackendAPI.patch<Zone>(
        `/zones/${encodeURIComponent(String(id))}/status`,
        { status },
        { headers: { "X-XSRF-TOKEN": token } },
    );
    return response.data;
}

export const getZoneCount = (): Promise<number> =>
    fetchCount(ENDPOINTS.enterpriseZones);

export async function getZoneSummary(zoneId: Id): Promise<ZoneSummary> {
    const response = await BackendAPI.get<ZoneSummary>(
        `/zones/${encodeURIComponent(String(zoneId))}/summary`,
    );
    return response.data;
}
