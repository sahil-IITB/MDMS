import type { ReactNode } from "react";
import DataTable, {
    type DataTableColumn,
} from "../../../shared/components/DataTable/DataTable";
import Pagination from "../../../shared/components/Pagination/Pagination";
import Button from "../../../shared/components/Button/Button";
import type { PagedResult } from "../types/enterprise.types";
import type { ServerTable } from "../services/useServerTable";

export interface EntityRowAction<T> {
    label: string;
    onClick: (row: T) => void;
    danger?: boolean;
    disabled?: boolean;
    title?: string;
}

export interface EntityTableProps<T extends { id: string | number }> {
    columns: DataTableColumn<T>[];
    table: ServerTable;
    result: PagedResult<T> | null;
    loading: boolean;
    error?: string | null;
    onRetry?: () => void;
    filters?: ReactNode;
    rowActions?: (row: T) => EntityRowAction<T>[];
    searchPlaceholder?: string;
    emptyTitle?: string;
}

export function EntityTable<T extends { id: string | number }>({
    columns,
    table,
    result,
    loading,
    error,
    onRetry,
    filters,
    rowActions,
    searchPlaceholder = "Search...",
    emptyTitle = "No records found",
}: EntityTableProps<T>) {
    if (error) {
        return (
            <div className="ent-error-box" role="alert">
                <span>{error}</span>
                {onRetry ? (
                    <Button variant="secondary" onClick={onRetry}>
                        Retry
                    </Button>
                ) : null}
            </div>
        );
    }

    const serverColumns = columns.map((column): DataTableColumn<T> => ({
        ...column,
        sortable: false,
        header: column.sortable ? (
            <button
                type="button"
                className="ent-sort-button"
                aria-label={`Sort by ${column.key}`}
                onClick={() => {
                    const order =
                        table.sortBy === column.key && table.sortOrder === "asc"
                            ? "desc"
                            : "asc";
                    table.setSort(column.key, order);
                }}
            >
                {column.header}
                <span aria-hidden="true">
                    {table.sortBy === column.key
                        ? table.sortOrder === "asc"
                            ? "↑"
                            : "↓"
                        : "↕"}
                </span>
            </button>
        ) : (
            column.header
        ),
        render:
            column.render ??
            (column.accessor
                ? undefined
                : (row) => String(row[column.key as keyof T] ?? "")),
    }));

    if (rowActions) {
        serverColumns.push({
            key: "actions",
            header: "Actions",
            render: (row) => (
                <div className="ent-actions">
                    {rowActions(row).map((action) => (
                        <Button
                            key={action.label}
                            size="sm"
                            variant={action.danger ? "danger" : "outline"}
                            disabled={action.disabled}
                            title={action.title}
                            onClick={() => action.onClick(row)}
                        >
                            {action.label}
                        </Button>
                    ))}
                </div>
            ),
        });
    }

    const total = result?.total ?? 0;
    const totalPages = Math.max(1, Math.ceil(total / table.pageSize));

    return (
        <section>
            <div className="ent-table-toolbar">
                <label className="ent-table-search">
                    <span>{searchPlaceholder}</span>
                    <input
                        type="search"
                        value={table.searchInput}
                        onChange={(event) => table.setSearch(event.target.value)}
                        placeholder={searchPlaceholder}
                    />
                </label>
                {filters}
            </div>
            <DataTable<T>
                columns={serverColumns}
                data={result?.items ?? []}
                rowKey="id"
                loading={loading}
                emptyMessage={emptyTitle}
            />
            <div className="ent-table-footer">
                <span className="ent-muted">
                    {total === 0
                        ? "No records"
                        : `Showing ${(table.page - 1) * table.pageSize + 1}–${Math.min(
                              table.page * table.pageSize,
                              total,
                          )} of ${total}`}
                </span>
                <Pagination
                    currentPage={table.page}
                    totalPages={totalPages}
                    onPageChange={table.setPage}
                />
            </div>
        </section>
    );
}
