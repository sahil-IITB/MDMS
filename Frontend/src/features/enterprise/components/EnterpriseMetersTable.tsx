import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { METER_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { Meter, Zone } from "../types/enterprise.types";
import {
    createMeter,
    getMeters,
    updateMeter,
    updateMeterStatus,
} from "../services/meterService";
import { getAllZones } from "../services/zoneService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { DetailsModal } from "./DetailsModal";
import { EntityTable } from "./EntityTable";
import { SelectField } from "./formFields";
import { formatDate, formatDateTime } from "./format";
import { MeterFormModal, type MeterFormValues } from "./MeterFormModal";

interface EnterpriseMetersTableProps {
    zoneId?: string;
    showZoneColumn?: boolean;
    showZoneFilter?: boolean;
}

export function EnterpriseMetersTable({
    zoneId,
    showZoneColumn = false,
    showZoneFilter = false,
}: EnterpriseMetersTableProps) {
    const { locale } = useAppLanguage();
    const table = useServerTable({
        urlPrefix: zoneId ? "meters." : undefined,
        sortBy: "meterNo",
        searchFields: ["meterNo", "ownerName"],
        fixedFilters: zoneId ? { zoneId } : undefined,
    });
    const meters = useAsync(() => getMeters(table.params), [table.params]);
    const zones = useAsync<Zone[]>(
        () => (showZoneFilter ? getAllZones() : Promise.resolve([])),
        [showZoneFilter],
    );
    const [selected, setSelected] = useState<Meter | null>(null);
    const [pendingStatusChange, setPendingStatusChange] = useState<Meter | null>(
        null,
    );
    const [statusError, setStatusError] = useState<string | null>(null);
    const [savingStatusChange, setSavingStatusChange] = useState(false);
    const [meterForm, setMeterForm] = useState<{ meter: Meter | null } | null>(
        null,
    );

    const handleSaveMeter = async (values: MeterFormValues) => {
        if (meterForm?.meter) {
            await updateMeter(meterForm.meter.id, {
                address: values.address.trim(),
                tariff: values.tariff.trim(),
            });
        } else {
            await createMeter({
                meterNo: values.meterNo.trim(),
                ownerId: values.ownerId,
                zoneId: values.zoneId,
                address: values.address.trim(),
                installedOn: values.installedOn,
                tariff: values.tariff.trim(),
            });
        }

        setMeterForm(null);
        meters.reload();
    };

    const handleStatusChange = async () => {
        if (!pendingStatusChange || pendingStatusChange.status === "Pending") {
            return;
        }

        const status =
            pendingStatusChange.status === "Active" ? "Deactivated" : "Active";
        setSavingStatusChange(true);
        setStatusError(null);
        try {
            await updateMeterStatus(pendingStatusChange.id, status);
            setPendingStatusChange(null);
            meters.reload();
        } catch (error) {
            setStatusError(
                isAxiosError<{ detail?: string; title?: string }>(error)
                    ? error.response?.data?.detail ??
                          error.response?.data?.title ??
                          error.message
                    : error instanceof Error
                      ? error.message
                      : "The meter status could not be updated.",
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

    const columns: DataTableColumn<Meter>[] = [
        { key: "meterNo", header: "Meter ID", sortable: true },
        { key: "ownerName", header: "Owner", sortable: true },
        ...(showZoneColumn
            ? [
                  {
                      key: "zoneName",
                      header: "Zone",
                      sortable: true,
                  } satisfies DataTableColumn<Meter>,
              ]
            : []),
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (meter) => <StatusBadge status={meter.status} />,
        },
        {
            key: "lastReading",
            header: "Last reading",
            sortable: true,
            render: (meter) => formatDateTime(meter.lastReading, locale),
        },
    ];

    const rowActions = (meter: Meter) => [
        { label: "View details", onClick: () => setSelected(meter) },
        { label: "Edit", onClick: () => setMeterForm({ meter }) },
        ...(meter.status === "Pending"
            ? []
            : [
                  {
                      label: meter.status === "Active" ? "Deactivate" : "Activate",
                      danger: meter.status === "Active",
                      onClick: () => {
                          setStatusError(null);
                          setPendingStatusChange(meter);
                      },
                  },
              ]),
    ];

    const filters = (
        <div className="ent-filters">
            <SelectField
                label="Status"
                value={table.filters.status ?? "all"}
                onChange={(value) => table.setFilter("status", value)}
                options={METER_STATUS_OPTIONS}
            />
            {showZoneFilter
                ? zones.error
                    ? (
                          <div role="alert" className="ent-error-box">
                              <span>Could not load zones: {zones.error}</span>
                              <Button variant="secondary" onClick={zones.reload}>
                                  Retry
                              </Button>
                          </div>
                      )
                    : (
                          <SelectField
                              label="Zone"
                              value={table.filters.zoneId ?? "all"}
                              onChange={(value) =>
                                  table.setFilter("zoneId", value)
                              }
                              options={[
                                  { value: "all", label: "All zones" },
                                  ...(zones.data ?? []).map((zone) => ({
                                      value: String(zone.id),
                                      label: zone.name,
                                  })),
                              ]}
                          />
                      )
                : null}
        </div>
    );

    return (
        <>
            {showZoneFilter ? (
                <div className="ent-modal-actions">
                    <Button
                        variant="primary"
                        onClick={() => setMeterForm({ meter: null })}
                    >
                        Add meter
                    </Button>
                </div>
            ) : null}
            <EntityTable<Meter>
                columns={columns}
                table={table}
                result={meters.data}
                loading={meters.loading}
                error={meters.error}
                onRetry={meters.reload}
                filters={filters}
                rowActions={rowActions}
                searchPlaceholder="Search meters or owners"
                emptyTitle="No meters found"
            />
            {meterForm ? (
                <MeterFormModal
                    meter={meterForm.meter}
                    onClose={() => setMeterForm(null)}
                    onSubmit={handleSaveMeter}
                />
            ) : null}
            {selected ? (
                <DetailsModal
                    title={`Meter ${selected.meterNo}`}
                    onClose={() => setSelected(null)}
                    items={[
                        { label: "Meter ID", value: selected.meterNo },
                        { label: "Owner", value: selected.ownerName },
                        { label: "Zone", value: selected.zoneName },
                        {
                            label: "Status",
                            value: <StatusBadge status={selected.status} />,
                        },
                        {
                            label: "Address",
                            value: selected.address ?? "Not provided",
                        },
                        {
                            label: "Installed on",
                            value: formatDate(selected.installedOn, locale),
                        },
                        {
                            label: "Tariff category",
                            value: selected.tariff ?? "Not provided",
                        },
                        {
                            label: "Last reading",
                            value: formatDateTime(selected.lastReading, locale),
                        },
                    ]}
                />
            ) : null}
            {pendingStatusChange ? (
                <ConfirmDialog
                    isOpen
                    title={`${pendingStatusChange.status === "Active" ? "Deactivate" : "Activate"} meter ${pendingStatusChange.meterNo}?`}
                    message={
                        statusError ??
                        "This change will update the meter status."
                    }
                    confirmText={
                        savingStatusChange
                            ? "Saving..."
                            : pendingStatusChange.status === "Active"
                            ? "Deactivate"
                            : "Activate"
                    }
                    confirmDisabled={savingStatusChange}
                    onConfirm={() => void handleStatusChange()}
                    onCancel={cancelStatusChange}
                    variant={
                        pendingStatusChange.status === "Active" ? "danger" : "primary"
                    }
                />
            ) : null}
        </>
    );
}
