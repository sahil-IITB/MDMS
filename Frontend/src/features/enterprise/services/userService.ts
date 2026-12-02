import { ENDPOINTS, ROLES } from "../types/enterprise.constants";
import type {
    EnterpriseUser,
    ListParams,
    PagedResult,
} from "../types/enterprise.types";
import { fetchList, fetchPaged } from "./query";

const ENTERPRISE_ROLES = [
    ROLES.enterpriseAdmin,
    ROLES.zoneAdmin,
    ROLES.consumer,
].join(",");

export const getUsers = (
    params: ListParams,
): Promise<PagedResult<EnterpriseUser>> =>
    fetchPaged<EnterpriseUser>(ENDPOINTS.users, {
        ...params,
        filters: {
            ...params.filters,
            "role:in": ENTERPRISE_ROLES,
        },
    });

export const getZoneAdmins = (): Promise<EnterpriseUser[]> =>
    fetchList<EnterpriseUser>(ENDPOINTS.users, {
        role: ROLES.zoneAdmin,
        _sort: "name",
    });

export const getAdminUsers = (): Promise<EnterpriseUser[]> =>
    fetchList<EnterpriseUser>(ENDPOINTS.users, {
        "role:in": [ROLES.enterpriseAdmin, ROLES.zoneAdmin].join(","),
        _sort: "name",
    });
