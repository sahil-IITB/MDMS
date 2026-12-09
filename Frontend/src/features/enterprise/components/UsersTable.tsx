import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import Modal from "../../../shared/components/Modal/Modal";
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
    updateUserDetails,
    updateUserRole,
    updateUserStatus,
} from "../services/userService";
import { useAsync } from "../services/useEnterpriseData";
import { useServerTable } from "../services/useServerTable";
import { DetailsModal } from "./DetailsModal";
import { EntityTable, type EntityRowAction } from "./EntityTable";
import { SelectField, TextField } from "./formFields";
import { formatDate } from "./format";

interface UsersTableProps {
    scope: "admins" | "consumers" | "all";
    zoneId?: string;
}

export function UsersTable({ scope, zoneId }: UsersTableProps) {
    const { locale } = useAppLanguage();
    const fixedFilters: Record<string, string> = {};
    if (scope === "admins") fixedFilters["role:ne"] = ROLES.consumer;
    if (scope === "consumers") fixedFilters.role = ROLES.consumer;
    if (zoneId) fixedFilters.zoneId = zoneId;

    const table = useServerTable({
        urlPrefix: zoneId ? "users." : undefined,
        sortBy: "userCode",
        searchFields: ["userCode", "name", "email"],
        fixedFilters,
    });
    const users = useAsync(() => getUsers(table.params), [table.params]);
    const [editing, setEditing] = useState<EnterpriseUser | null>(null);
    const [notice, setNotice] = useState("");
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
            { label: "Edit details", onClick: () => setEditing(user) },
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
                            value: formatDate(selected.createdOn, locale),
                        },
                    ]}
                />
            ) : null}
            {notice && <p role="status">{notice}</p>}
            {editing && <UserDetailsForm user={editing} close={() => setEditing(null)} onSaved={() => {
                setEditing(null);
                setNotice("User details saved.");
                users.reload();
            }} />}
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

function UserDetailsForm({ user, close, onSaved }: { user: EnterpriseUser; close: () => void; onSaved: () => void }) {
    const [name, setName] = useState(user.name);
    const [phone, setPhone] = useState(user.phone);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const submit = async () => {
        setSaving(true);
        setError("");
        try {
            await updateUserDetails(user.id, name.trim(), phone.trim());
            onSaved();
        } catch (failure) {
            const data = isAxiosError<{ errors?: Record<string, string[]> }>(failure) ? failure.response?.data : undefined;
            setError(data?.errors ? Object.values(data.errors).flat().join(" ") : "Could not save user details.");
        } finally {
            setSaving(false);
        }
    };

    return <Modal isOpen title="Edit user details" onClose={() => { if (!saving) close(); }}>
        <form onSubmit={(event) => { event.preventDefault(); void submit(); }}>
            <div className="ent-form-grid">
                <TextField label="Name" value={name} onChange={setName} maxLength={140} />
                <TextField label="Phone" value={phone} onChange={setPhone} maxLength={40} />
            </div>
            {error && <p role="alert">{error}</p>}
            <div className="ent-modal-actions">
                <Button type="button" variant="secondary" onClick={close} disabled={saving}>Cancel</Button>
                <Button type="submit" disabled={saving || !name.trim()}>{saving ? "Saving…" : "Save details"}</Button>
            </div>
        </form>
    </Modal>;
}
