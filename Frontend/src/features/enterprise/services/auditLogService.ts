import BackendAPI from "../../../services/backendApi";
import type {
    AuditLog,
    ListParams,
    PagedResult,
} from "../types/enterprise.types";
import { toBackendListParams } from "./apiQuery";

export async function getAuditLogs(
    params: ListParams,
): Promise<PagedResult<AuditLog>> {
    const user = params.filters?.user;
    const response = await BackendAPI.get<PagedResult<AuditLog>>("/audit-logs", {
        params: {
            ...toBackendListParams(params, "Timestamp"),
            user: user === undefined || user === "" || user === "all" ? undefined : user,
            from: params.filters?.["timestamp:gte"],
            to: params.filters?.["timestamp:lte"],
        },
    });
    return response.data;
}
