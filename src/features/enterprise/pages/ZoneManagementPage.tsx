import { useState } from "react";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ZONE_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { Zone } from "../types/enterprise.types";
import { getZoneAdmins } from "../services/userService";
import { getZones } from "../services/zoneService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { EntityTable } from "../components/EntityTable";
import { SelectField } from "../components/formFields";
import { ZoneFormModal } from "../components/ZoneFormModal";
import "../components/enterprise.css";

export default function ZoneManagementPage() {
    const navigate = useNavigate();
    const table = useServerTable({
        sortBy: "zoneCode",
        searchFields: ["zoneCode", "name", "adminName"],
    });
    const zones = useAsync(() => getZones(table.params), [table.params]);
    const admins = useAsync(getZoneAdmins, []);
    const [form, setForm] = useState<{ zone: Zone | null } | null>(null);
    const [pendingStatusChange, setPendingStatusChange] = useState<Zone | null>(
        null,
    );

    const columns: DataTableColumn<Zone>[] = [
        { key: "zoneCode", header: "Zone ID", sortable: true },
        { key: "name", header: "Zone name", sortable: true },
        { key: "adminName", header: "Assigned admin", sortable: true },
        { key: "totalMeters", header: "Total meters", sortable: true },
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (zone) => <StatusBadge status={zone.status} />,
        },
    ];

    const rowActions = (zone: Zone) => [
        {
            label: "View",
            onClick: () => navigate(`/enterprise/zones/${zone.id}`),
        },
        {
            label: "Edit",
            onClick: () => setForm({ zone }),
        },
        {
            label: zone.status === "Active" ? "Deactivate" : "Activate",
            danger: zone.status === "Active",
            onClick: () => setPendingStatusChange(zone),
        },
    ];

    return (
        <div className="ent-page">
            <PageHeader
                title="Zone management"
                description="Create and manage the zones of your organisation"
                actions={
                    <Button
                        variant="primary"
                        onClick={() => setForm({ zone: null })}
                    >
                        Add zone
                    </Button>
                }
            />

            {admins.error ? (
                <div className="ent-error-box" role="alert">
                    <span>Could not load zone admins: {admins.error}</span>
                    <Button variant="secondary" onClick={admins.reload}>
                        Retry
                    </Button>
                </div>
            ) : null}

            <EntityTable<Zone>
                columns={columns}
                table={table}
                result={zones.data}
                loading={zones.loading}
                error={zones.error}
                onRetry={zones.reload}
                rowActions={rowActions}
                searchPlaceholder="Search zones"
                emptyTitle="No zones found"
                filters={
                    <div className="ent-filters">
                        <SelectField
                            label="Status"
                            value={table.filters.status ?? "all"}
                            onChange={(value) =>
                                table.setFilter("status", value)
                            }
                            options={ZONE_STATUS_OPTIONS}
                        />
                    </div>
                }
            />

            {form ? (
                <ZoneFormModal
                    zone={form.zone}
                    admins={admins.data ?? []}
                    onClose={() => setForm(null)}
                />
            ) : null}
            {pendingStatusChange ? (
                <ConfirmDialog
                    isOpen
                    title={`${pendingStatusChange.status === "Active" ? "Deactivate" : "Activate"} ${pendingStatusChange.name}?`}
                    message="This confirmation is a preview. Changes are not saved in Phase 1."
                    confirmText={
                        pendingStatusChange.status === "Active"
                            ? "Deactivate"
                            : "Activate"
                    }
                    onConfirm={() => setPendingStatusChange(null)}
                    onCancel={() => setPendingStatusChange(null)}
                    variant={
                        pendingStatusChange.status === "Active"
                            ? "danger"
                            : "primary"
                    }
                />
            ) : null}
        </div>
    );
}
