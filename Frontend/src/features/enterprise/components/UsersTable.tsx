import { useState } from "react";
import { isAxiosError } from "axios";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import type { DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ROLES, USER_STATUS_OPTIONS } from "../types/enterprise.constants";
import type {
    AssignableUserRole,
    EnterpriseUser,
} from "../types/enterprise.types";
import {
    getUsers,
    updateUserRole,
    updateUserStatus,
} from "../services/userService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { DetailsModal } from "./DetailsModal";
import { EntityTable, type EntityRowAction } from "./EntityTable";
import { SelectField } from "./formFields";
import { formatDate } from "./format";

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
    const [statusError, setStatusError] = useState<string | null>(null);
    const [savingStatusChange, setSavingStatusChange] = useState(false);
    const [pendingRoleChange, setPendingRoleChange] =
        useState<EnterpriseUser | null>(null);
    const [roleError, setRoleError] = useState<string | null>(null);
    const [savingRoleChange, setSavingRoleChange] = useState(false);

    const handleStatusChange = async () => {
        if (!pendingStatusChange || savingStatusChange) {
            return;
        }

        const status =
            pendingStatusChange.status === "Active" ? "Deactivated" : "Active";
        setSavingStatusChange(true);
        setStatusError(null);
        try {
            await updateUserStatus(pendingStatusChange.id, status);
            setPendingStatusChange(null);
            users.reload();
        } catch (error) {
            setStatusError(
                isAxiosError<{ detail?: string; title?: string }>(error)
                    ? error.response?.data?.detail ??
                          error.response?.data?.title ??
                          error.message
                    : error instanceof Error
                      ? error.message
                      : "The user status could not be updated.",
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

    const handleRoleChange = async () => {
        if (!pendingRoleChange || savingRoleChange) {
            return;
        }

        const role: AssignableUserRole =
            pendingRoleChange.role === ROLES.consumer
                ? "Zone Admin"
                : "Consumer";
        setSavingRoleChange(true);
        setRoleError(null);
        try {
            await updateUserRole(pendingRoleChange.id, role);
            setPendingRoleChange(null);
            users.reload();
        } catch (error) {
            setRoleError(
                isAxiosError<{ detail?: string; title?: string }>(error)
                    ? error.response?.data?.detail ??
                          error.response?.data?.title ??
                          error.message
                    : error instanceof Error
                      ? error.message
                      : "The user role could not be updated.",
            );
        } finally {
            setSavingRoleChange(false);
        }
    };

    const cancelRoleChange = () => {
        if (!savingRoleChange) {
            setPendingRoleChange(null);
            setRoleError(null);
        }
    };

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

    const rowActions = (user: EnterpriseUser) => {
        const actions: EntityRowAction<EnterpriseUser>[] = [
            { label: "View", onClick: () => setSelected(user) },
            {
                label: user.status === "Active" ? "Deactivate" : "Activate",
                danger: user.status === "Active",
                onClick: () => {
                    setStatusError(null);
                    setPendingStatusChange(user);
                },
            },
        ];

        if (user.role === ROLES.consumer) {
            actions.push({
                label: "Make Zone Admin",
                onClick: () => {
                    setRoleError(null);
                    setPendingRoleChange(user);
                },
            });
        } else if (user.role === ROLES.zoneAdmin) {
            actions.push({
                label: "Make Consumer",
                disabled: Boolean(user.zoneId),
                title: user.zoneId
                    ? "Unassign this administrator from their zone first."
                    : undefined,
                onClick: () => {
                    setRoleError(null);
                    setPendingRoleChange(user);
                },
            });
        }

        return actions;
    };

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
                    message={
                        statusError ??
                        "This change will update the user status."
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
            {pendingRoleChange ? (
                <ConfirmDialog
                    isOpen
                    title={`Change ${pendingRoleChange.name} to ${pendingRoleChange.role === ROLES.consumer ? ROLES.zoneAdmin : ROLES.consumer}?`}
                    message={
                        roleError ??
                        (pendingRoleChange.role === ROLES.consumer
                            ? "Consumers who own meters cannot be promoted to Zone Admin."
                            : "The user must be unassigned from their zone before becoming a Consumer.")
                    }
                    confirmText={savingRoleChange ? "Saving..." : "Change role"}
                    confirmDisabled={savingRoleChange}
                    onConfirm={() => void handleRoleChange()}
                    onCancel={cancelRoleChange}
                />
            ) : null}
        </>
    );
}
