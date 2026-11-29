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
import "../components/enterprise.css";

export default function AuditLogsPage() {
    const table = useServerTable({
        sortBy: "timestamp",
        sortOrder: "desc",
        searchFields: ["logCode", "user", "action", "resource"],
    });
    const logs = useAsync(() => getAuditLogs(table.params), [table.params]);
    const actors = useAsync(getAdminUsers, []);
    const [from, setFrom] = useState("");
    const [to, setTo] = useState("");

    const columns: DataTableColumn<AuditLog>[] = [
        { key: "logCode", header: "Log ID", sortable: true },
        {
            key: "timestamp",
            header: "Timestamp",
            sortable: true,
            render: (log) => formatDateTime(log.timestamp),
        },
        { key: "user", header: "User", sortable: true },
        { key: "action", header: "Action", sortable: true },
        { key: "resource", header: "Resource", sortable: true },
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (log) => <StatusBadge status={log.status} />,
        },
    ];

    const onFromChange = (value: string) => {
        setFrom(value);
        table.setFilter(
            "timestamp:gte",
            value ? `${value}T00:00:00.000Z` : "",
        );
    };
    const onToChange = (value: string) => {
        setTo(value);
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
            />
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
