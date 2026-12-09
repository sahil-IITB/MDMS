import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState, type FormEvent } from "react";
import { isAxiosError } from "axios";
import { CheckCircle2, Clock3, Users } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import Pagination from "../../../shared/components/Pagination/Pagination";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import FormField from "../../../shared/components/FormField/FormField";
import Modal from "../../../shared/components/Modal/Modal";
import { saveZoneConsumer, setZoneConsumerStatus, type ZoneConsumerInput } from "../services/zoneAdminService";
import type { ZoneConsumer } from "../types/zoneAdmin";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneToasts } from "../components/ZoneHooks";
import { PAGE_SIZE } from "../components/ZoneUtils";
import { useZoneTable } from "../components/useZoneTable";
import ZoneConsumerImport from "../components/ZoneConsumerImport";
import "./ZoneUsers.css";

function ConsumerForm({ consumer, save, cancel }: {
    consumer?: ZoneConsumer;
    save: (input: ZoneConsumerInput) => Promise<void>;
    cancel: () => void;
}) {
    const [name, setName] = useState(consumer?.name ?? "");
    const [email, setEmail] = useState(consumer?.email ?? "");
    const [phone, setPhone] = useState(consumer?.phone ?? "");
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setSaving(true);
        setError("");
        try {
            await save({ name: name.trim(), email: email.trim(), phone: phone.trim() });
        } catch (failure) {
            const data = isAxiosError<{ title?: string; errors?: Record<string, string[]> }>(failure)
                ? failure.response?.data : undefined;
            setError(data?.errors ? Object.values(data.errors).flat().join(" ") : data?.title ?? "Could not save the customer.");
        } finally {
            setSaving(false);
        }
    };

    return <form className="za-form" onSubmit={(event) => void submit(event)}>
        <FormField name="name" label="Name" value={name} onChange={setName} required />
        <FormField name="email" label="Email" type="email" value={email} onChange={setEmail} required disabled={!!consumer} />
        <FormField name="phone" label="Phone" type="tel" value={phone} onChange={setPhone} required />
        {error && <p role="alert">{error}</p>}
        <div className="za-form__actions">
            <Button type="button" variant="secondary" onClick={cancel} disabled={saving}>Cancel</Button>
            <Button type="submit" disabled={saving}>{saving ? "Saving…" : "Save customer"}</Button>
        </div>
    </form>;
}

export function ZoneUsers() {
    const { t } = useAppLanguage();
    const table = useZoneTable<ZoneConsumer>("consumers", "name");
    const { data, loading, error } = table;
    const { search, status } = table.query;
    const { notify, container } = useZoneToasts();
    const [form, setForm] = useState<{ consumer?: ZoneConsumer } | null>(null);
    const [selected, setSelected] = useState<string[]>([]);
    const [pending, setPending] = useState<{ ids: string[]; active: boolean } | null>(null);
    const [statusSaving, setStatusSaving] = useState(false);
    const [statusError, setStatusError] = useState("");
    const [importOpen, setImportOpen] = useState(false);
    const updateStatus = async () => {
        if (!pending) return;
        setStatusSaving(true);
        try {
            const saved: ZoneConsumer[] = [];
            for (const id of pending.ids) {
                const consumer = await setZoneConsumerStatus(id, pending.active);
                saved.push(consumer);
            }
            const changes = new Map(saved.map((consumer) => [consumer.id, consumer]));
            table.refresh();
            setSelected((current) => current.filter((id) => !changes.has(id)));
            setPending(null);
            notify(`${saved.length} customer(s) ${pending.active ? "activated" : "deactivated"}.`);
        } catch {
            setStatusError("Could not update customer status.");
        } finally {
            setStatusSaving(false);
        }
    };
    const rows = data?.items ?? [];
    const pageCount = Math.max(1, Math.ceil((data?.total ?? 0) / PAGE_SIZE));
    const active = data?.counts.Active ?? 0;
    const inactive = data?.counts.Inactive ?? 0;
    const columns: DataTableColumn<ZoneConsumer>[] = [
        { key: "select", header: "Select", render: (consumer) => <input type="checkbox"
            aria-label={`Select ${consumer.name}`} checked={selected.includes(consumer.id)}
            onClick={(event) => event.stopPropagation()}
            onChange={(event) => setSelected((current) => event.target.checked ? [...current, consumer.id] : current.filter((id) => id !== consumer.id))} /> },
        {
            key: "name",
            header: "User",
            accessor: "name",
            sortable: true,
            render: (consumer) => (
                <span className="za-primary-cell">
                    <strong>{consumer.name}</strong>
                    <small>{consumer.email}</small>
                </span>
            )
        },
        { key: "phone", header: "Phone", render: (consumer) => consumer.phone || "—" },
        { key: "accountType", header: "Account type", render: () => "Consumer" },
        { key: "meterCount", header: "Meters", accessor: "meterCount", sortable: true },
        {
            key: "status",
            header: "Status",
            render: (consumer) => (
                <StatusBadge
                    status={consumer.status}
                    variant={consumer.status === "Active" ? "success" : "neutral"}
                />
            )
        },
        { key: "actions", header: "Actions", align: "right", render: (consumer) => <div onClick={(event) => event.stopPropagation()}>
            <Button size="sm" variant="outline" onClick={() => setForm({ consumer })}>Edit</Button>
            <Button size="sm" variant="outline" onClick={() => {
                setStatusError("");
                setPending({ ids: [consumer.id], active: consumer.status !== "Active" });
            }}>{consumer.status === "Active" ? "Deactivate" : "Activate"}</Button>
        </div> }
    ];

    return (
        <ZoneShell>
            {container}
            <PageHeader
                title="User management"
                description="Manage consumer accounts assigned to your zone"
                actions={<><Button onClick={() => setForm({})}>Add customer</Button><Button variant="outline" onClick={() => setImportOpen(true)}>Import CSV</Button></>}
            />
            <div className="za-metrics za-metrics--compact">
                <Metric label="Users in zone" value={active + inactive} icon={<Users size={20} />} />
                <Metric
                    label="Active accounts"
                    value={active}
                    icon={<CheckCircle2 size={20} />}
                    tone="green"
                />
                <Metric
                    label="Inactive accounts"
                    value={inactive}
                    icon={<Clock3 size={20} />}
                    tone="amber"
                />
            </div>
            <Panel title="Zone users" subtitle="Consumer accounts assigned to your zone">
                {selected.length > 0 && <Button variant="outline" onClick={() => setPending({ ids: selected, active: false })}>Deactivate selected ({selected.length})</Button>}
                <SearchFilter
                    searchValue={search}
                    onSearchChange={(value) => table.filter("search", value)}
                    placeholder="Search name, email, or phone"
                    filters={[{
                        name: "user-status",
                        label: "Status",
                        value: status,
                        onChange: (value) => table.filter("status", value),
                        options: [
                            { value: "Active", label: "Active" },
                            { value: "Inactive", label: "Inactive" }
                        ]
                    }]}
                />
                {error ? (
                    <EmptyState title="Could not load users" description={error} />
                ) : loading ? (
                    <p>Loading users…</p>
                ) : rows.length ? (
                    <>
                        <DataTable columns={columns} data={rows} rowKey="id" serverSort={table.sort} />
                        <div className="za-table-footer">
                            <span>{data?.total} users</span>
                            <Pagination
                                currentPage={data?.page ?? 1}
                                totalPages={pageCount}
                                onPageChange={table.setPage}
                            />
                        </div>
                    </>
                ) : (
                    <EmptyState
                        title="No users found"
                        description="Adjust the search or status filter to see more people."
                    />
                )}
            </Panel>
            {form && <Modal isOpen onClose={() => setForm(null)} title={form.consumer ? "Edit customer" : "Add customer"}>
                <ConsumerForm consumer={form.consumer} cancel={() => setForm(null)} save={async (input) => {
                    const { consumer, credentialsSent } = await saveZoneConsumer(input, form.consumer?.id);
                    table.refresh();
                    setForm(null);
                    if (credentialsSent) notify(t(form.consumer ? "{name} was saved." : "{name} was added and a setup email was sent.", { name: consumer.name }));
                    else notify("Customer added. Email delivery failed. Ask the customer to use Forgot password.", "error");
                }} />
            </Modal>}
            {pending && <ConfirmDialog isOpen title={pending.active ? "Activate customers?" : "Deactivate customers?"}
                message={statusError || `${pending.active ? "Activate" : "Deactivate"} ${pending.ids.length} selected customer(s)?`}
                onConfirm={() => void updateStatus()} onCancel={() => setPending(null)}
                confirmDisabled={statusSaving} variant={pending.active ? "primary" : "danger"} />}
            {importOpen && <Modal isOpen onClose={() => setImportOpen(false)} title="Import customers from CSV">
                <ZoneConsumerImport consumers={rows} onSaved={table.refresh} close={() => setImportOpen(false)} />
            </Modal>}
        </ZoneShell>
    );
}
