import type { ZoneFormValues } from "../components/zoneValidation";
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ZONE_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { Zone } from "../types/enterprise.types";
import { getZoneAdmins } from "../services/userService";
import {
    getZones,
    saveZone,
    updateZoneStatus,
} from "../services/zoneService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { EntityTable } from "../components/EntityTable";
import { SelectField } from "../components/formFields";
import { ZoneFormModal } from "../components/ZoneFormModal";
import "./ZoneManagementPage.css";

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
    const [notice, setNotice] = useState("");
    const [statusError, setStatusError] = useState<string | null>(null);

    const handleSaveZone = async (
        values: ZoneFormValues,
    ) => {
        const creatingAdmin = values.adminId === "new";
        const saved = await saveZone(form?.zone?.id ?? null, {
            ...values,
            adminId: creatingAdmin ? null : values.adminId,
            adminName: creatingAdmin ? values.adminName.trim() : undefined,
            adminEmail: creatingAdmin ? values.adminEmail.trim() : undefined,
            latitude: values.latitude.trim() ? Number(values.latitude) : null,
            longitude: values.longitude.trim() ? Number(values.longitude) : null,
        });
        setNotice(saved.credentialsSent === false
            ? "Zone saved. Credentials could not be emailed. The new admin can use Forgot password."
            : saved.credentialsSent ? "Zone saved and credentials emailed." : "Zone saved.");
        setForm(null);
        zones.reload();
        admins.reload();
    };

    const handleStatusChange = async () => {
        if (!pendingStatusChange) {
            return;
        }

        const status =
            pendingStatusChange.status === "Active" ? "Deactivated" : "Active";
        try {
            await updateZoneStatus(pendingStatusChange.id, status);
            setPendingStatusChange(null);
            setStatusError(null);
            zones.reload();
        } catch (error) {
            setStatusError(
                isAxiosError<{ detail?: string; title?: string }>(error)
                    ? error.response?.data?.detail ??
                          error.response?.data?.title ??
                          error.message
                    : error instanceof Error
                      ? error.message
                      : "The zone status could not be updated.",
            );
        }
    };

    const cancelStatusChange = () => {
        setPendingStatusChange(null);
        setStatusError(null);
    };

    const columns: DataTableColumn<Zone>[] = [
        { key: "zoneCode", header: "Zone ID", sortable: true },
        { key: "name", header: "Zone name", sortable: true },
        {
            key: "adminName",
            header: "Assigned admin",
            sortable: true,
            render: (zone) => zone.adminName ?? "Unassigned",
        },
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
            onClick: () => {
                setStatusError(null);
                setPendingStatusChange(zone);
            },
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

            {notice && <p className="ent-banner" role="status">{notice}</p>}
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
                    onSubmit={handleSaveZone}
                />
            ) : null}
            {pendingStatusChange ? (
                <ConfirmDialog
                    isOpen
                    title={`${pendingStatusChange.status === "Active" ? "Deactivate" : "Activate"} ${pendingStatusChange.name}?`}
                    message={
                        statusError ??
                        (pendingStatusChange.status === "Active"
                            ? `This zone contains ${pendingStatusChange.totalMeters} registered meters. Deactivate this zone?`
                            : "This change will activate the zone.")
                    }
                    confirmText={
                        pendingStatusChange.status === "Active"
                            ? "Deactivate"
                            : "Activate"
                    }
                    onConfirm={() => void handleStatusChange()}
                    onCancel={cancelStatusChange}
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
