import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { METER_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { Meter, Zone } from "../types/enterprise.types";
import { getMeters } from "../services/meterService";
import { getAllZones } from "../services/zoneService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { DetailsModal } from "./DetailsModal";
import { EntityTable } from "./EntityTable";
import { SelectField } from "./formFields";
import { formatDate, formatDateTime } from "./format";
import "./enterprise.css";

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
    const table = useServerTable({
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
            render: (meter) => formatDateTime(meter.lastReading),
        },
    ];

    const rowActions = (meter: Meter) => [
        { label: "View details", onClick: () => setSelected(meter) },
        {
            label: meter.status === "Active" ? "Deactivate" : "Activate",
            danger: meter.status === "Active",
            onClick: () => setPendingStatusChange(meter),
        },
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
                        { label: "Address", value: selected.address },
                        {
                            label: "Installed on",
                            value: formatDate(selected.installedOn),
                        },
                        { label: "Tariff category", value: selected.tariff },
                        {
                            label: "Last reading",
                            value: formatDateTime(selected.lastReading),
                        },
                    ]}
                />
            ) : null}
            {pendingStatusChange ? (
                <ConfirmDialog
                    isOpen
                    title={`${pendingStatusChange.status === "Active" ? "Deactivate" : "Activate"} meter ${pendingStatusChange.meterNo}?`}
                    message="This confirmation is a preview. Changes are not saved in Phase 1."
                    confirmText={
                        pendingStatusChange.status === "Active"
                            ? "Deactivate"
                            : "Activate"
                    }
                    onConfirm={() => setPendingStatusChange(null)}
                    onCancel={() => setPendingStatusChange(null)}
                    variant={
                        pendingStatusChange.status === "Active" ? "danger" : "primary"
                    }
                />
            ) : null}
        </>
    );
}
