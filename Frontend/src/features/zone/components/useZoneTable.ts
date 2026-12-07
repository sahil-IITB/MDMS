import { useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import type { TableSort } from "../../../shared/components/DataTable/DataTable";
import { getZoneListPage, type ZoneListPage } from "../services/zoneAdminService";
import { PAGE_SIZE } from "./ZoneUtils";

export function useZoneTable<T>(resource: "meters" | "consumers" | "alerts", defaultSort: string, defaultDescending = false) {
    const [params, setParams] = useSearchParams();
    const requestedPage = Number(params.get("page"));
    const search = params.get("search") ?? "";
    const status = params.get("status") ?? "";
    const type = params.get("type") ?? "";
    const sort = params.get("sort") ?? defaultSort;
    const descending = (params.get("order") ?? (defaultDescending ? "desc" : "asc")) === "desc";
    const query = useMemo(() => ({
        page: Number.isSafeInteger(requestedPage) && requestedPage > 0 ? Math.min(requestedPage, 2_147_483_647) : 1,
        pageSize: PAGE_SIZE, search, status, type, sort, descending,
    }), [requestedPage, search, status, type, sort, descending]);
    const [revision, setRevision] = useState(0);
    const [result, setResult] = useState<{
        query: typeof query; revision: number; data?: ZoneListPage<T>; error?: string;
    }>();

    useEffect(() => {
        const controller = new AbortController();
        const timer = window.setTimeout(() => {
            getZoneListPage<T>(resource, query, controller.signal).then((data) => {
                if (!controller.signal.aborted) setResult({ query, revision, data });
            }).catch(() => {
                if (!controller.signal.aborted) setResult({ query, revision, error: "Check your connection and zone access." });
            });
        }, 200);
        return () => {
            window.clearTimeout(timer);
            controller.abort();
        };
    }, [query, resource, revision]);

    const update = (changes: Record<string, string>) => setParams((previous) => {
        const next = new URLSearchParams(previous);
        for (const [key, value] of Object.entries(changes)) {
            if (value) next.set(key, value);
            else next.delete(key);
        }
        return next;
    }, { replace: true });
    const loading = result?.query !== query || result.revision !== revision;

    return {
        query,
        data: result?.data,
        loading,
        error: loading ? undefined : result?.error,
        filter: (key: string, value: string) => update({ [key]: value, page: "" }),
        setPage: (page: number) => update({ page: String(page) }),
        sort: {
            value: { key: sort, direction: descending ? "desc" : "asc" } as TableSort,
            onChange: (next: TableSort) => update({ sort: next.key, order: next.direction, page: "" }),
        },
        clear: () => setParams({}, { replace: true }),
        refresh: () => setRevision((current) => current + 1),
    };
}
