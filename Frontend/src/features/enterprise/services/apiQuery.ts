import type { ListParams } from "../types/enterprise.types";

export function toBackendListParams(
    params: ListParams,
    defaultSortBy: string,
): Record<string, string | number | undefined> {
    const status = params.filters?.status;

    return {
        page: params.page,
        pageSize: params.pageSize,
        search: params.search?.trim() || undefined,
        status:
            status === undefined || status === "all"
                ? undefined
                : String(status),
        sortBy: params.sortBy ?? defaultSortBy,
        sortOrder: params.sortOrder ?? "asc",
    };
}
