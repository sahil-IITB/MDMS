import { useState } from "react";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ROLES, USER_STATUS_OPTIONS } from "../types/enterprise.constants";
import type { EnterpriseUser } from "../types/enterprise.types";
import { getUsers } from "../services/userService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { DetailsModal } from "./DetailsModal";
import { EntityTable } from "./EntityTable";
import { SelectField } from "./formFields";
import { formatDate } from "./format";
import "./enterprise.css";

interface UsersTableProps {
    scope: "admins" | "consumers" | "all";
    zoneId?: string;
}

export function UsersTable({ scope, zoneId }: UsersTableProps) {
    const fixedFilters: Record<string, string> = {};
    if (scope === "admins") fixedFilters["role:ne"] = ROLES.consumer;
    if (scope === "consumers") fixedFilters.role = ROLES.consumer;
    if (zoneId) fixedFilters.zoneId = zoneId;

    const table = useServerTable({
        sortBy: "userCode",
        searchFields: ["userCode", "name", "email"],
        fixedFilters,
    });
    const users = useAsync(() => getUsers(table.params), [table.params]);
    const [selected, setSelected] = useState<EnterpriseUser | null>(null);
    const [pendingStatusChange, setPendingStatusChange] =
        useState<EnterpriseUser | null>(null);

    const columns: DataTableColumn<EnterpriseUser>[] = [
        { key: "userCode", header: "ID", sortable: true },
        { key: "name", header: "Name", sortable: true },
        { key: "email", header: "Email", sortable: true },
        { key: "role", header: "Role", sortable: true },
        {
            key: "zoneName",
            header: "Zone",
            sortable: true,
            render: (user) => user.zoneName ?? "All zones",
        },
        {
            key: "status",
            header: "Status",
            sortable: true,
            render: (user) => <StatusBadge status={user.status} />,
        },
    ];

    const rowActions = (user: EnterpriseUser) => [
        { label: "View", onClick: () => setSelected(user) },
        {
            label: user.status === "Active" ? "Deactivate" : "Activate",
            danger: user.status === "Active",
            onClick: () => setPendingStatusChange(user),
        },
    ];

    const filters = (
        <div className="ent-filters">
            <SelectField
                label="Status"
                value={table.filters.status ?? "all"}
                onChange={(value) => table.setFilter("status", value)}
                options={USER_STATUS_OPTIONS}
            />
        </div>
    );

    return (
        <>
            <EntityTable<EnterpriseUser>
                columns={columns}
                table={table}
                result={users.data}
                loading={users.loading}
                error={users.error}
                onRetry={users.reload}
                filters={filters}
                rowActions={rowActions}
                searchPlaceholder="Search users"
                emptyTitle="No users found"
            />
            {selected ? (
                <DetailsModal
                    title={selected.name}
                    onClose={() => setSelected(null)}
                    items={[
                        { label: "User ID", value: selected.userCode },
                        { label: "Email", value: selected.email },
                        { label: "Phone", value: selected.phone },
                        { label: "Role", value: selected.role },
                        {
                            label: "Zone",
                            value: selected.zoneName ?? "All zones",
                        },
                        {
                            label: "Status",
                            value: <StatusBadge status={selected.status} />,
                        },
                        {
                            label: "Created on",
                            value: formatDate(selected.createdOn),
                        },
                    ]}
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
                        pendingStatusChange.status === "Active" ? "danger" : "primary"
                    }
                />
            ) : null}
        </>
    );
}
