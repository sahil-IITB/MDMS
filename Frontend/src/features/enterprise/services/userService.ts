import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import { ROLES } from "../types/enterprise.constants";
import type {
    AssignableUserRole,
    EnterpriseUser,
    ListParams,
    PagedResult,
} from "../types/enterprise.types";
import { toBackendListParams } from "./apiQuery";

export const getUsers = (
    params: ListParams,
): Promise<PagedResult<EnterpriseUser>> => {
    const zoneId = params.filters?.zoneId;
    const category =
        params.filters?.role === ROLES.consumer
            ? "Consumers"
            : params.filters?.role === ROLES.zoneAdmin
              ? "ZoneAdmins"
            : params.filters?.["role:ne"] === ROLES.consumer
              ? "Admins"
              : "All";

    return BackendAPI.get<PagedResult<EnterpriseUser>>("/users", {
        params: {
            ...toBackendListParams(params, "UserCode"),
            category,
            zoneId:
                zoneId === undefined || zoneId === "" || zoneId === "all"
                    ? undefined
                    : String(zoneId),
        },
    }).then((response) => response.data);
};

export const getZoneAdmins = (): Promise<EnterpriseUser[]> =>
    getUsers({
        page: 1,
        pageSize: 100,
        sortBy: "Name",
        sortOrder: "asc",
        filters: { role: ROLES.zoneAdmin },
    }).then((result) => result.items);

export const getAdminUsers = (): Promise<EnterpriseUser[]> =>
    getUsers({
        page: 1,
        pageSize: 100,
        sortBy: "Name",
        sortOrder: "asc",
        filters: { "role:ne": ROLES.consumer },
    }).then((result) => result.items);

export async function updateUserStatus(
    id: EnterpriseUser["id"],
    status: EnterpriseUser["status"],
): Promise<void> {
    const token = await getCsrfToken();
    await BackendAPI.patch(
        `/users/${encodeURIComponent(String(id))}/status`,
        { status },
        { headers: { "X-XSRF-TOKEN": token } },
    );
}

export async function updateUserRole(
    id: EnterpriseUser["id"],
    role: AssignableUserRole,
): Promise<void> {
    const token = await getCsrfToken();
    await BackendAPI.patch(
        `/users/${encodeURIComponent(String(id))}/role`,
        { role },
        { headers: { "X-XSRF-TOKEN": token } },
    );
}

export async function updateUserDetails(id: EnterpriseUser["id"], name: string, phone: string) {
    await BackendAPI.put(`/users/${encodeURIComponent(id)}`, { name, phone: phone || null }, {
        headers: { "X-XSRF-TOKEN": await getCsrfToken() },
    });
}
