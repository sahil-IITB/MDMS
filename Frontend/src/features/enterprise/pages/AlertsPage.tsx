import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { EntityTable } from "../components/EntityTable";
import { formatDateTime } from "../components/format";
import { SelectField } from "../components/formFields";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { getAlerts, updateAlertStatus } from "../services/alertService";
import { getAllZones } from "../services/zoneService";
import {
    ALERT_STATUS_OPTIONS,
    SEVERITY_OPTIONS,
} from "../types/enterprise.constants";
import type { Alert } from "../types/enterprise.types";
import "./AlertsPage.css";

export default function AlertsPage() {
    const { locale, t } = useAppLanguage();
    const table = useServerTable({
        sortBy: "createdAt",
        sortOrder: "desc",
        searchFields: ["alertCode", "type", "meterNo", "zoneName", "message"],
    });
    const alerts = useAsync(() => getAlerts(table.params), [table.params]);
    const zones = useAsync(getAllZones, []);
    const [pendingStatusChange, setPendingStatusChange] = useState<{
        alert: Alert;
        status: "Acknowledged" | "Resolved";
    } | null>(null);
    const [statusError, setStatusError] = useState<string | null>(null);
    const [savingStatusChange, setSavingStatusChange] = useState(false);

    const handleStatusChange = async () => {
        if (!pendingStatusChange || savingStatusChange) {
            return;
        }

        setSavingStatusChange(true);
        setStatusError(null);
        try {
            await updateAlertStatus(
                pendingStatusChange.alert.id,
                pendingStatusChange.status,
            );
            setPendingStatusChange(null);
            alerts.reload();
        } catch (error) {
            setStatusError(
                isAxiosError<{ detail?: string; title?: string }>(error)
                    ? error.response?.data?.detail ??
                          error.response?.data?.title ??
                          error.message
                    : error instanceof Error
                      ? error.message
                      : "The alert status could not be updated.",
            );
        } finally {
            setSavingStatusChange(false);
        }
    };

    const cancelStatusChange = () => {
        if (!savingStatusChange) {
            setPendingStatusChange(null);
            setStatusError(null);
        }
    };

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
        { key: "type", header: "Type", sortable: true, render: (alert) => t(alert.type) },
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
            render: (alert) => formatDateTime(alert.createdAt, locale),
        },
    ];

    const rowActions = (alert: Alert) => {
        if (alert.status === "Resolved") {
            return [];
        }

        const actions = [];
        if (alert.status === "Open") {
            actions.push({
                label: "Acknowledge",
                onClick: () => {
                    setStatusError(null);
                    setPendingStatusChange({ alert, status: "Acknowledged" });
                },
            });
        }
        actions.push({
            label: "Resolve",
            danger: true,
            onClick: () => {
                setStatusError(null);
                setPendingStatusChange({ alert, status: "Resolved" });
            },
        });
        return actions;
    };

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
                rowActions={rowActions}
                searchPlaceholder="Search alerts"
                emptyTitle="No alerts match these filters"
            />
            {pendingStatusChange ? (
                <ConfirmDialog
                    isOpen
                    title={`${pendingStatusChange.status} alert ${pendingStatusChange.alert.alertCode}?`}
                    message={
                        statusError ??
                        `This will change the alert status to ${pendingStatusChange.status}.`
                    }
                    confirmText={
                        savingStatusChange
                            ? "Saving..."
                            : pendingStatusChange.status
                    }
                    confirmDisabled={savingStatusChange}
                    onConfirm={() => void handleStatusChange()}
                    onCancel={cancelStatusChange}
                    variant={
                        pendingStatusChange.status === "Resolved"
                            ? "danger"
                            : "primary"
                    }
                />
            ) : null}
        </div>
    );
}
