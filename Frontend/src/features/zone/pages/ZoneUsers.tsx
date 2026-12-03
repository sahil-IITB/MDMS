import { useMemo, useState, type FormEvent } from "react";
import { CheckCircle2, CircleHelp, Clock3, Gauge, Plus, ShieldCheck, Users } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import Pagination from "../../../shared/components/Pagination/Pagination";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import Modal from "../../../shared/components/Modal/Modal";
import FormField from "../../../shared/components/FormField/FormField";
import type { ZoneUser, ZoneUserStatus } from "../types/zoneAdmin";
import { createZoneRecord, updateZoneRecord } from "../services/zoneAdminService";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import { PAGE_SIZE } from "../components/ZoneUtils";
import "./ZoneUsers.css";

function UserForm({ onSubmit, onCancel }: { onSubmit: (user: ZoneUser) => void; onCancel: () => void }) {
    const [name, setName] = useState(""); const [email, setEmail] = useState(""); const [phone, setPhone] = useState(""); const [role, setRole] = useState<ZoneUser["role"]>("Field Operator");
    const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); onSubmit({ id: `zu-${Date.now()}`, name, email, phone, role, status: "Invited", lastActive: "Invite pending", joinedOn: new Date().toISOString().slice(0, 10) }); };
    return <form className="za-form" onSubmit={submit}><FormField label="Full name" name="zone-user-name" value={name} onChange={setName} required /><FormField label="Work email" name="zone-user-email" type="email" value={email} onChange={setEmail} required /><FormField label="Phone" name="zone-user-phone" type="tel" value={phone} onChange={setPhone} required /><label className="za-field"><span>Role</span><select value={role} onChange={(event) => setRole(event.target.value as ZoneUser["role"])}><option>Field Operator</option><option>Customer Support</option><option>Zone Admin</option></select></label><p className="za-form-note"><ShieldCheck size={16} /> The invitation includes the permissions attached to this role.</p><div className="za-form__actions"><Button variant="secondary" onClick={onCancel}>Cancel</Button><Button type="submit">Send invitation</Button></div></form>;
}
export function ZoneUsers() {
    const { data: users, setData: setUsers, loading, error } = useZoneData<ZoneUser>("zoneUsers");
    const [search, setSearch] = useState(""); const [role, setRole] = useState(""); const [status, setStatus] = useState(""); const [page, setPage] = useState(1); const [inviting, setInviting] = useState(false);
    const { notify, container } = useZoneToasts();
    const filtered = useMemo(() => users.filter((user) => { const term = search.trim().toLowerCase(); return (!term || [user.name, user.email, user.phone].some((value) => value.toLowerCase().includes(term))) && (!role || user.role === role) && (!status || user.status === status); }), [users, search, role, status]);
    const columns: DataTableColumn<ZoneUser>[] = [
        { key: "name", header: "Team member", accessor: "name", sortable: true, render: (user) => <span className="za-primary-cell"><strong>{user.name}</strong><small>{user.email}</small></span> },
        { key: "phone", header: "Phone", accessor: "phone" },
        { key: "role", header: "Role", accessor: "role", sortable: true },
        { key: "lastActive", header: "Last active", accessor: "lastActive" },
        { key: "status", header: "Status", render: (user) => <StatusBadge status={user.status} variant={user.status === "Active" ? "success" : user.status === "Invited" ? "info" : "danger"} /> },
        { key: "actions", header: "Access", align: "right", render: (user) => <Button size="sm" variant="outline" onClick={async () => { const next: ZoneUserStatus = user.status === "Active" ? "Suspended" : "Active"; try { const updated = await updateZoneRecord("zoneUsers", { ...user, status: next }); setUsers((current) => current.map((entry) => entry.id === user.id ? updated : entry)); notify(`${user.name}'s access is now ${next.toLowerCase()}.`, next === "Active" ? "success" : "warning"); } catch { notify("Could not update team access. Please try again.", "error"); } }}>{user.status === "Active" ? "Suspend" : user.status === "Invited" ? "Activate" : "Restore"}</Button> },
    ];
    const pageCount = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    return <ZoneShell>{container}<PageHeader title="User management" description="Manage team access and responsibilities in your zone" actions={<Button onClick={() => setInviting(true)}><Plus size={17} /> Invite team member</Button>} />
        <div className="za-metrics za-metrics--compact"><Metric label="Team members" value={users.length} icon={<Users size={20} />} /><Metric label="Active accounts" value={users.filter((user) => user.status === "Active").length} icon={<CheckCircle2 size={20} />} tone="green" /><Metric label="Invitations pending" value={users.filter((user) => user.status === "Invited").length} icon={<Clock3 size={20} />} tone="amber" /></div>
        <Panel title="Zone team" subtitle="Control access for staff assigned to this zone"><SearchFilter searchValue={search} onSearchChange={(value) => { setSearch(value); setPage(1); }} placeholder="Search name, email, or phone" filters={[{ name: "role", label: "Role", value: role, onChange: (value) => { setRole(value); setPage(1); }, options: [{ value: "Zone Admin", label: "Zone Admin" }, { value: "Field Operator", label: "Field Operator" }, { value: "Customer Support", label: "Customer Support" }] }, { name: "user-status", label: "Status", value: status, onChange: (value) => { setStatus(value); setPage(1); }, options: [{ value: "Active", label: "Active" }, { value: "Invited", label: "Invited" }, { value: "Suspended", label: "Suspended" }] }]} />
            {error ? <EmptyState title="Could not load team members" description={error} /> : loading ? <p>Loading team members…</p> : filtered.length ? <><DataTable columns={columns} data={rows} rowKey="id" /><div className="za-table-footer"><span>{filtered.length} team members</span><Pagination currentPage={page} totalPages={pageCount} onPageChange={setPage} /></div></> : <EmptyState title="No team members found" description="Adjust the search or filters to see more people." />}
        </Panel>
        <Panel title="Role permissions" subtitle="Default access granted to each role"><div className="za-permission-grid"><div><ShieldCheck size={19} /><strong>Zone Admin</strong><p>Manage meters, users, reports, alerts, and zone settings.</p></div><div><Gauge size={19} /><strong>Field Operator</strong><p>View meter details, perform syncs, and update service visits.</p></div><div><CircleHelp size={19} /><strong>Customer Support</strong><p>View customer and meter information and respond to alerts.</p></div></div></Panel>
        <Modal isOpen={inviting} onClose={() => setInviting(false)} title="Invite team member"><UserForm onCancel={() => setInviting(false)} onSubmit={async (user) => { try { const saved = await createZoneRecord("zoneUsers", user); setUsers((current) => [saved, ...current]); setInviting(false); setPage(1); notify(`Invitation sent to ${saved.email}.`); } catch { notify("Could not send the invitation. Please try again.", "error"); } }} /></Modal>
    </ZoneShell>;
}
