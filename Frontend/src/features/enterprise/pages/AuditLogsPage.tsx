import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { EntityTable } from "../components/EntityTable";
import { formatDateTime } from "../components/format";
import { SelectField, TextField } from "../components/formFields";
import { getAuditLogs } from "../services/auditLogService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { getAdminUsers } from "../services/userService";
import { LOG_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { AuditLog } from "../types/enterprise.types";
import { downloadTextPdf } from "../../../shared/utils/downloadTextPdf";
import { downloadCsv } from "../../../shared/utils/downloadCsv";
import "./AuditLogsPage.css";

export default function AuditLogsPage() {
    const { locale, t } = useAppLanguage();
    const table = useServerTable({
        sortBy: "timestamp",
        sortOrder: "desc",
        searchFields: ["logCode", "user", "action", "resource"],
    });
    const logs = useAsync(() => getAuditLogs(table.params), [table.params]);
    const actors = useAsync(getAdminUsers, []);
    const from = table.filters["timestamp:gte"]?.slice(0, 10) ?? "";
    const to = table.filters["timestamp:lte"]?.slice(0, 10) ?? "";
    const [exporting, setExporting] = useState(false);
    const [exportError, setExportError] = useState("");

    const exportLogs = async (format: "csv" | "pdf") => {
        setExporting(true);
        setExportError("");
        try {
            const pageSize = table.pageSize;
            const first = await getAuditLogs({ ...table.params, page: 1, pageSize });
            const rows = [...first.items];
            const pageCount = Math.ceil(first.total / pageSize);
            for (let page = 2; page <= pageCount; page++) {
                const result = await getAuditLogs({ ...table.params, page, pageSize });
                rows.push(...result.items);
            }
            if (format === "csv") {
                downloadCsv("audit-logs.csv", ["Log ID", "Timestamp", "User", "Action", "Resource", "Status"],
                    rows.map((log) => [log.logCode, log.timestamp, log.user, log.action, log.resource, log.status]));
            } else {
                const lines = rows.flatMap((log) => [
                    `${log.logCode} | ${formatDateTime(log.timestamp, locale)} | ${log.status}`,
                    ...[log.user, log.action, log.resource].flatMap((value) =>
                        value.replace(/\s+/g, " ").match(/.{1,72}/gu) ?? []),
                    "",
                ]);
                const linesPerPage = 30;
                const pageCount = Math.max(1, Math.ceil(lines.length / linesPerPage));
                const pages = Array.from({ length: pageCount }, (_, index) => [
                    `MDMS - Audit logs | Page ${index + 1} of ${pageCount}`,
                    ...lines.slice(index * linesPerPage, (index + 1) * linesPerPage),
                ]);
                downloadTextPdf("audit-logs.pdf", pages);
            }
        } catch {
            setExportError("Could not export audit logs. Try again.");
        } finally {
            setExporting(false);
        }
    };

    const columns: DataTableColumn<AuditLog>[] = [
        { key: "logCode", header: "Log ID", sortable: true },
        {
            key: "timestamp",
            header: "Timestamp",
            sortable: true,
            render: (log) => formatDateTime(log.timestamp, locale),
        },
        { key: "user", header: "User", sortable: true },
        { key: "action", header: "Action", sortable: true, render: (log) => t(log.action) },
        { key: "resource", header: "Resource", sortable: true },
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (log) => <StatusBadge status={log.status} />,
        },
    ];

    const onFromChange = (value: string) => {
        table.setFilter(
            "timestamp:gte",
            value ? `${value}T00:00:00.000Z` : "",
        );
    };
    const onToChange = (value: string) => {
        table.setFilter(
            "timestamp:lte",
            value ? `${value}T23:59:59.999Z` : "",
        );
    };

    const filters = (
        <div className="ent-filters">
            {actors.error ? (
                <div role="alert" className="ent-error-box">
                    <span>Could not load users: {actors.error}</span>
                    <Button variant="secondary" onClick={actors.reload}>
                        Retry
                    </Button>
                </div>
            ) : (
                <SelectField
                    label="User"
                    value={table.filters.user ?? "all"}
                    onChange={(value) => table.setFilter("user", value)}
                    options={[
                        { value: "all", label: "All users" },
                        ...(actors.data ?? []).map((actor) => ({
                            value: actor.name,
                            label: actor.name,
                        })),
                    ]}
                />
            )}
            <SelectField
                label="Status"
                value={table.filters.status ?? "all"}
                onChange={(value) => table.setFilter("status", value)}
                options={LOG_STATUS_OPTIONS}
            />
            <TextField
                label="From"
                type="date"
                value={from}
                onChange={onFromChange}
            />
            <TextField
                label="To"
                type="date"
                value={to}
                onChange={onToChange}
            />
        </div>
    );

    return (
        <div className="ent-page">
            <PageHeader
                title="Audit logs"
                description="Who did what, and when"
                actions={<>
                    <Button onClick={() => void exportLogs("csv")} disabled={exporting || logs.loading}>Export CSV</Button>
                    <Button onClick={() => void exportLogs("pdf")} disabled={exporting || logs.loading}>Export PDF</Button>
                    {exporting && <span role="status">Exporting…</span>}
                </>}
            />
            {exportError && <p role="alert" className="ent-error-box">{exportError}</p>}
            <EntityTable<AuditLog>
                columns={columns}
                table={table}
                result={logs.data}
                loading={logs.loading}
                error={logs.error}
                onRetry={logs.reload}
                filters={filters}
                searchPlaceholder="Search logs"
                emptyTitle="No log entries match these filters"
            />
        </div>
    );
}
