import { useAppLanguage } from "../../layout/LanguageContext";
import { useMemo, useState, type ReactNode } from "react";
import "./DataTable.css";

export interface DataTableColumn<T> {
    key: string;
    header: ReactNode;
    accessor?: keyof T;
    render?: (row: T, index: number) => ReactNode;
    align?: "left" | "center" | "right";
    width?: string | number;
    sortable?: boolean;
}

export type TableSort = { key: string; direction: "asc" | "desc" };

interface DataTableProps<T> {
    columns: DataTableColumn<T>[];
    data: T[];
    rowKey?: keyof T | ((row: T, index: number) => string | number);
    caption?: string;
    emptyMessage?: ReactNode;
    loading?: boolean;
    loadingMessage?: string;
    onRowClick?: (row: T, index: number) => void;
    className?: string;
    serverSort?: { value: TableSort; onChange: (sort: TableSort) => void };
}

function getSortableValue<T>(row: T, column: DataTableColumn<T>): unknown {
    if (!column.accessor) return undefined;
    return row[column.accessor];
}

function DataTable<T>({
    columns,
    data,
    rowKey,
    caption,
    emptyMessage = "No records found.",
    loading = false,
    loadingMessage = "Loading...",
    onRowClick,
    className = "",
    serverSort,
}: DataTableProps<T>) {
    const { t } = useAppLanguage();
    const [localSort, setLocalSort] = useState<TableSort | null>(null);
    const sort = serverSort?.value ?? localSort;

    const sortedData = useMemo(() => {
        if (!localSort || serverSort) return data;

        const column = columns.find((item) => item.key === localSort.key);
        if (!column) return data;

        return [...data].sort((firstRow, secondRow) => {
            const firstValue = getSortableValue(firstRow, column);
            const secondValue = getSortableValue(secondRow, column);

            if (firstValue == null && secondValue == null) return 0;
            if (firstValue == null) return 1;
            if (secondValue == null) return -1;

            const firstText = String(firstValue).toLowerCase();
            const secondText = String(secondValue).toLowerCase();
            const comparison = firstText.localeCompare(secondText, undefined, {
                numeric: true,
                sensitivity: "base",
            });

            return localSort.direction === "asc" ? comparison : -comparison;
        });
    }, [columns, data, localSort, serverSort]);

    const getRowKey = (row: T, index: number): string | number => {
        if (typeof rowKey === "function") return rowKey(row, index);
        if (rowKey) {
            const value = row[rowKey];
            if (typeof value === "string" || typeof value === "number") {
                return value;
            }
        }
        return index;
    };

    const handleSort = (column: DataTableColumn<T>) => {
        if (!column.sortable) return;

        const next: TableSort = {
            key: column.key,
            direction: sort?.key === column.key && sort.direction === "asc" ? "desc" : "asc",
        };
        if (serverSort) serverSort.onChange(next);
        else setLocalSort(next);
    };

    return (
        <div className={`data-table ${className}`.trim()}>
            <div className="data-table__wrapper">
                <table className="data-table__table">
                    {caption && <caption className="data-table__caption">{t(caption)}</caption>}

                    <thead>
                        <tr>
                            {columns.map((column) => {
                                const isSorted = sort?.key === column.key;
                                const ariaSort = isSorted
                                    ? sort.direction === "asc"
                                        ? "ascending"
                                        : "descending"
                                    : undefined;

                                return (
                                    <th
                                        key={column.key}
                                        scope="col"
                                        className={`data-table__head data-table__head--${column.align ?? "left"}`}
                                        style={{ width: column.width }}
                                        aria-sort={ariaSort}
                                    >
                                        {column.sortable ? (
                                            <button
                                                type="button"
                                                className="data-table__sort"
                                                onClick={() => handleSort(column)}
                                            >
                                                <span>{typeof column.header === "string" ? t(column.header) : column.header}</span>
                                                <span
                                                    className={`data-table__sort-icon ${
                                                        isSorted ? "data-table__sort-icon--active" : ""
                                                    }`}
                                                    aria-hidden="true"
                                                >
                                                    {isSorted
                                                        ? sort.direction === "asc"
                                                            ? "↑"
                                                            : "↓"
                                                        : "↕"}
                                                </span>
                                            </button>
                                        ) : (
                                            typeof column.header === "string" ? t(column.header) : column.header
                                        )}
                                    </th>
                                );
                            })}
                        </tr>
                    </thead>

                    <tbody>
                        {loading ? (
                            <tr>
                                <td
                                    className="data-table__status"
                                    colSpan={columns.length}
                                    role="status"
                                >
                                    {t(loadingMessage)}
                                </td>
                            </tr>
                        ) : sortedData.length === 0 ? (
                            <tr>
                                <td
                                    className="data-table__status"
                                    colSpan={columns.length}
                                >
                                    {typeof emptyMessage === "string" ? t(emptyMessage) : emptyMessage}
                                </td>
                            </tr>
                        ) : (
                            sortedData.map((row, index) => (
                                <tr
                                    key={getRowKey(row, index)}
                                    className={onRowClick ? "data-table__row--clickable" : undefined}
                                    onClick={
                                        onRowClick
                                            ? () => onRowClick(row, index)
                                            : undefined
                                    }
                                >
                                    {columns.map((column) => (
                                        <td
                                            key={column.key}
                                            className={`data-table__cell data-table__cell--${column.align ?? "left"}`}
                                        >
                                            {column.render
                                                ? column.render(row, index)
                                                : column.accessor
                                                  ? String(row[column.accessor] ?? "")
                                                  : ""}
                                        </td>
                                    ))}
                                </tr>
                            ))
                        )}
                    </tbody>
                </table>
            </div>
        </div>
    );
}

export default DataTable; 