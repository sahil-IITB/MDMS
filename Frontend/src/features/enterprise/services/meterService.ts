import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import { ENDPOINTS } from "../types/enterprise.constants";
import type {
    ListParams,
    Meter,
    MeterMutation,
    MeterUpdate,
    PagedResult,
} from "../types/enterprise.types";
import { toBackendListParams } from "./apiQuery";
import { fetchCount } from "./query";

export async function getMeters(params: ListParams): Promise<PagedResult<Meter>> {
    const zoneId = params.filters?.zoneId;
    const response = await BackendAPI.get<PagedResult<Meter>>("/meters", {
        params: {
            ...toBackendListParams(params, "MeterNo"),
            zoneId:
                zoneId === undefined || zoneId === "" || zoneId === "all"
                    ? undefined
                    : String(zoneId),
        },
    });
    return response.data;
}

export const getMeterCount = (): Promise<number> => fetchCount(ENDPOINTS.meters);

export async function createMeter(meter: MeterMutation): Promise<Meter> {
    const token = await getCsrfToken();
    const response = await BackendAPI.post<Meter>("/meters", meter, {
        headers: { "X-XSRF-TOKEN": token },
    });
    return response.data;
}

export async function updateMeter(
    id: Meter["id"],
    meter: MeterUpdate,
): Promise<Meter> {
    const token = await getCsrfToken();
    const response = await BackendAPI.put<Meter>(
        `/meters/${encodeURIComponent(String(id))}`,
        meter,
        { headers: { "X-XSRF-TOKEN": token } },
    );
    return response.data;
}

export async function updateMeterStatus(
    id: Meter["id"],
    status: Exclude<Meter["status"], "Pending">,
): Promise<void> {
    const token = await getCsrfToken();
    await BackendAPI.patch(
        `/meters/${encodeURIComponent(String(id))}/status`,
        { status },
        { headers: { "X-XSRF-TOKEN": token } },
    );
}
