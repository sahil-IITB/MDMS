import { useSearchParams } from "react-router-dom";
import type { TableSort } from "../../../shared/components/DataTable/DataTable";

export function useEndUserTableUrl(defaultSort: string) {
    const [params, setParams] = useSearchParams();
    const rawPage = Number(params.get("page"));
    const page = Number.isSafeInteger(rawPage) && rawPage > 0 && rawPage <= 1_000_000 ? rawPage : 1;
    const sort = params.get("sort") ?? defaultSort;
    const descending = params.get("order") !== "asc";

    const update = (values: Record<string, string>) => setParams((previous) => {
        const next = new URLSearchParams(previous);
        for (const [key, value] of Object.entries(values)) {
            if (value || key === "start" || key === "end") next.set(key, value);
            else next.delete(key);
        }
        return next;
    }, { replace: true });

    return {
        params, page, sort, descending,
        setPage: (value: number) => update({ page: value === 1 ? "" : String(value) }),
        filter: (key: string, value: string) => update({ [key]: value, page: "" }),
        serverSort: {
            value: { key: sort, direction: descending ? "desc" : "asc" } as TableSort,
            onChange: (value: TableSort) => update({ sort: value.key, order: value.direction, page: "" }),
        },
    };
}
