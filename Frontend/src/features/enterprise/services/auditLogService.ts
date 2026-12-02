import { ENDPOINTS } from "../types/enterprise.constants";
import type {
    AuditLog,
    ListParams,
    PagedResult,
} from "../types/enterprise.types";
import { fetchPaged } from "./query";

export const getAuditLogs = (
    params: ListParams,
): Promise<PagedResult<AuditLog>> =>
    fetchPaged<AuditLog>(ENDPOINTS.auditLogs, params);
