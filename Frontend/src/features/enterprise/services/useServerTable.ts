import { useCallback, useMemo } from "react";
import { useSearchParams } from "react-router-dom";
import { PAGE_SIZE } from "../types/enterprise.constants";
import type { ListParams, SortOrder } from "../types/enterprise.types";
import { useDebounce } from "./useEnterpriseData";

export interface ServerTableOptions {
    pageSize?: number;
    urlPrefix?: string;
    sortBy?: string;
    sortOrder?: SortOrder;
    filters?: Record<string, string>;
    fixedFilters?: Record<string, string>;
    searchFields?: string[];
}

export function useServerTable(options: ServerTableOptions = {}) {
    const [url, setUrl] = useSearchParams();
    const prefix = options.urlPrefix ?? "";
    const filterPrefix = `${prefix}filter.`;
    const requestedPage = Number(url.get(`${prefix}page`));
    const page = Number.isSafeInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;
    const pageSize = options.pageSize ?? PAGE_SIZE;
    const sortBy = url.get(`${prefix}sort`) ?? options.sortBy;
    const order = url.get(`${prefix}order`);
    const sortOrder = order === "asc" || order === "desc"
        ? order
        : options.sortOrder ?? "asc";
    const searchInput = url.get(`${prefix}search`) ?? "";
    const filtersKey = JSON.stringify({
        ...options.filters,
        ...Object.fromEntries([...url].filter(([key]) => key.startsWith(filterPrefix))
            .map(([key, value]) => [key.slice(filterPrefix.length), value])),
    });
    const filters = useMemo(() => JSON.parse(filtersKey) as Record<string, string>, [filtersKey]);
    const search = useDebounce(searchInput, 400);
    const fixedFiltersKey = JSON.stringify(options.fixedFilters ?? {});
    const searchFieldsKey = JSON.stringify(options.searchFields ?? []);

    const updateUrl = useCallback((updates: Record<string, string>) => {
        setUrl((previous) => {
            const next = new URLSearchParams(previous);
            for (const [key, value] of Object.entries(updates)) {
                if (value) next.set(prefix + key, value);
                else next.delete(prefix + key);
            }
            return next;
        }, { replace: true, preventScrollReset: true });
    }, [prefix, setUrl]);

    const setPage = (value: number) => updateUrl({ page: value > 1 ? String(value) : "" });
    const setSearch = (value: string) => updateUrl({ search: value, page: "" });
    const setFilter = (key: string, value: string) => updateUrl({ [`filter.${key}`]: value, page: "" });
    const setSort = (key: string, order: SortOrder) => updateUrl({ sort: key, order, page: "" });

    const params = useMemo<ListParams>(
        () => ({
            page,
            pageSize,
            sortBy,
            sortOrder,
            search,
            searchFields: JSON.parse(searchFieldsKey) as string[],
            filters: {
                ...filters,
                ...(JSON.parse(fixedFiltersKey) as Record<string, string>),
            },
        }),
        [page, pageSize, sortBy, sortOrder, search, searchFieldsKey, filters, fixedFiltersKey],
    );

    return {
        params,
        page,
        setPage,
        pageSize,
        sortBy,
        sortOrder,
        setSort,
        searchInput,
        setSearch,
        filters,
        setFilter,
    };
}

export type ServerTable = ReturnType<typeof useServerTable>;
