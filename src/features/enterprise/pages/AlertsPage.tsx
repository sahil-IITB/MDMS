import Button from "../../../shared/components/Button/Button";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { EntityTable } from "../components/EntityTable";
import { formatDateTime } from "../components/format";
import { SelectField } from "../components/formFields";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { getAlerts } from "../services/alertService";
import { getAllZones } from "../services/zoneService";
import {
    ALERT_STATUS_OPTIONS,
    SEVERITY_OPTIONS,
} from "../types/enterprise.constants";
import type { Alert } from "../types/enterprise.types";
import "../components/enterprise.css";

export default function AlertsPage() {
    const table = useServerTable({
        sortBy: "createdAt",
        sortOrder: "desc",
        searchFields: ["alertCode", "type", "meterNo", "zoneName", "message"],
    });
    const alerts = useAsync(() => getAlerts(table.params), [table.params]);
    const zones = useAsync(getAllZones, []);

    const columns: DataTableColumn<Alert>[] = [
        { key: "alertCode", header: "Alert ID", sortable: true },
        {
            key: "severity",
            header: "Severity",
            sortable: true,
            render: (alert) => (
                <StatusBadge
                    status={alert.severity}
                    variant={
                        alert.severity === "Critical"
                            ? "danger"
                            : alert.severity === "Warning"
                              ? "warning"
                              : "info"
                    }
                />
            ),
        },
        { key: "type", header: "Type", sortable: true },
        { key: "meterNo", header: "Meter", sortable: true },
        { key: "zoneName", header: "Zone", sortable: true },
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (alert) => <StatusBadge status={alert.status} />,
        },
        {
            key: "createdAt",
            header: "Raised at",
            sortable: true,
            render: (alert) => formatDateTime(alert.createdAt),
        },
    ];

    const filters = (
        <div className="ent-filters">
            {zones.error ? (
                <div role="alert" className="ent-error-box">
                    <span>Could not load zones: {zones.error}</span>
                    <Button variant="secondary" onClick={zones.reload}>
                        Retry
                    </Button>
                </div>
            ) : (
                <SelectField
                    label="Zone"
                    value={table.filters.zoneId ?? "all"}
                    onChange={(value) => table.setFilter("zoneId", value)}
                    options={[
                        { value: "all", label: "All zones" },
                        ...(zones.data ?? []).map((zone) => ({
                            value: String(zone.id),
                            label: zone.name,
                        })),
                    ]}
                />
            )}
            <SelectField
                label="Severity"
                value={table.filters.severity ?? "all"}
                onChange={(value) => table.setFilter("severity", value)}
                options={SEVERITY_OPTIONS}
            />
            <SelectField
                label="Status"
                value={table.filters.status ?? "all"}
                onChange={(value) => table.setFilter("status", value)}
                options={ALERT_STATUS_OPTIONS}
            />
        </div>
    );

    return (
        <div className="ent-page">
            <PageHeader title="Alerts" description="Alerts from all zones" />
            <EntityTable<Alert>
                columns={columns}
                table={table}
                result={alerts.data}
                loading={alerts.loading}
                error={alerts.error}
                onRetry={alerts.reload}
                filters={filters}
                searchPlaceholder="Search alerts"
                emptyTitle="No alerts match these filters"
            />
        </div>
    );
}
