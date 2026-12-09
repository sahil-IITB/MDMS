import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { isAxiosError } from "axios";
import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowDownToLine, ArrowRight, Plus } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import Pagination from "../../../shared/components/Pagination/Pagination";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import Modal from "../../../shared/components/Modal/Modal";
import FormField from "../../../shared/components/FormField/FormField";
import type { ZoneConsumer, ZoneMeter, ZoneProfile } from "../types/zoneAdmin";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import { getZoneListPage, saveZoneMeter, setZoneMeterStatus, type ZoneMeterInput } from "../services/zoneAdminService";
import { ZoneShell, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import { PAGE_SIZE, formatNumber, downloadCsv } from "../components/ZoneUtils";
import ZoneMeterImport from "../components/ZoneMeterImport";
import { useZoneTable } from "../components/useZoneTable";
import "./ZoneMeters.css";

function meterError(error: unknown) {
    const data = isAxiosError<{ title?: string; errors?: Record<string, string[]> }>(error)
        ? error.response?.data : undefined;
    return data?.errors ? Object.values(data.errors).flat().join(" ") : data?.title ?? "Could not save the meter changes.";
}

function MeterForm({ meter, onSave, onCancel }: {
    meter?: ZoneMeter; onSave: (input: ZoneMeterInput) => Promise<void>; onCancel: () => void;
}) {
    const { t } = useAppLanguage();
    const [meterNumber, setMeterNumber] = useState(meter?.meterNumber ?? "");
    const [email, setEmail] = useState(meter?.email ?? "");
    const [address, setAddress] = useState(meter?.address ?? "");
    const [meterType, setMeterType] = useState<ZoneMeter["meterType"]>(meter?.meterType ?? "Smart meter");
    const { data: tariffPlans } = useZoneData<{ id: string; name: string }>("zoneTariffPlans");
    const { data: customers, loading, error } = useZoneData<ZoneConsumer>("zoneConsumers");
    const [tariffPlan, setTariffPlan] = useState(meter?.tariffPlan ?? "");
    const [saving, setSaving] = useState(false);
    const [saveError, setSaveError] = useState("");
    const owners = customers.filter((customer) => customer.status === "Active" || customer.email === meter?.email);

    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const owner = owners.find((customer) => customer.email === email);
        if (!owner) {
            setSaveError("Select an active customer from your zone.");
            return;
        }
        setSaving(true);
        setSaveError("");
        try {
            await onSave({ meterNumber, customer: owner.name, email, address, meterType, tariffPlan });
        } catch (failure) {
            setSaveError(meterError(failure));
        } finally {
            setSaving(false);
        }
    };
    return <form className="za-form" onSubmit={submit}>
        <FormField label="Meter number" name="meter-number" value={meterNumber} onChange={setMeterNumber} placeholder="e.g. MNG-20430" required />
        <FormField
            label="Customer"
            name="customer"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            required
            options={[
                { value: "", label: t("Select customer") },
                ...owners.map((owner) => ({ value: owner.email, label: `${owner.name} (${owner.email})` })),
            ]}
        />
        {error && <p role="alert">{error}</p>}
        <FormField label="Service address" name="meter-address" value={address} onChange={setAddress} placeholder="Street, area, city" required />
        <FormField
            label="Meter type"
            name="meter-type"
            value={meterType}
            onChange={(event) => setMeterType(event.target.value as ZoneMeter["meterType"])}
            options={[
                { value: "Smart meter", label: t("Smart meter") },
                { value: "Prepaid meter", label: t("Prepaid meter") },
            ]}
        />
        <FormField
            label="Tariff plan"
            name="tariff-plan"
            value={tariffPlan}
            onChange={(event) => setTariffPlan(event.target.value)}
            required
            options={[
                { value: "", label: "Select tariff plan" },
                ...(meter?.tariffPlan && !tariffPlans.some((plan) => plan.name === meter.tariffPlan)
                    ? [{ value: meter.tariffPlan, label: meter.tariffPlan }]
                    : []),
                ...tariffPlans.map((plan) => ({ value: plan.name, label: plan.name })),
            ]}
        />
        {saveError && <p role="alert">{saveError}</p>}
        <div className="za-form__actions"><Button type="button" variant="secondary" onClick={onCancel} disabled={saving}>Cancel</Button><Button type="submit" disabled={saving || loading || !!error}>{saving ? "Saving…" : "Save meter"}</Button></div>
    </form>;
}

export function ZoneMeters() {
    const { t } = useAppLanguage();
    const navigate = useNavigate();
    const table = useZoneTable<ZoneMeter>("meters", "meterNumber");
    const { data, loading, error } = table;
    const { search, status, type: meterType } = table.query;
    const [exporting, setExporting] = useState(false);
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const [importOpen, setImportOpen] = useState(false);
    const { data: customers, loading: customersLoading, error: customersError } = useZoneData<ZoneConsumer>("zoneConsumers");
    const { data: plans, loading: plansLoading, error: plansError } = useZoneData<{ id: string; name: string }>("zoneTariffPlans");
    const zoneName = profiles[0]?.name ?? "Zone";
    const [form, setForm] = useState<{ meter?: ZoneMeter } | null>(null);
    const [selected, setSelected] = useState<string[]>([]);
    const [pending, setPending] = useState<{ ids: string[]; active: boolean } | null>(null);
    const [statusSaving, setStatusSaving] = useState(false);
    const [statusError, setStatusError] = useState("");
    const { notify, container } = useZoneToasts();
    const rows = data?.items ?? [];
    const filteredTotal = data?.total ?? 0;
    const pageCount = Math.max(1, Math.ceil(filteredTotal / PAGE_SIZE));
    const page = data?.page ?? 1;
    const exportMeters = async () => {
        setExporting(true);
        try {
            const query = { ...table.query, page: 1, pageSize: 100 };
            const first = await getZoneListPage<ZoneMeter>("meters", query);
            const meters = [...first.items];
            for (let index = 2; index <= Math.ceil(first.total / 100); index++) {
                const result = await getZoneListPage<ZoneMeter>("meters", { ...query, page: index });
                if (result.page !== index) break;
                meters.push(...result.items);
            }
            downloadCsv("zone-meter-inventory.csv", ["Meter number", "Customer", "Email", "Address", "Type", "Status", "Last reading (kWh)", "Last sync"],
                meters.map((meter) => [meter.meterNumber, meter.customer, meter.email, meter.address, meter.meterType, meter.status, meter.lastReading, meter.lastSync]));
            notify("Meter inventory exported as CSV.", "info");
        } catch {
            notify("Could not export the meter inventory.", "error");
        } finally {
            setExporting(false);
        }
    };
    const updateStatus = async () => {
        if (!pending) return;
        setStatusSaving(true);
        setStatusError("");
        try {
            const saved = await setZoneMeterStatus(pending.ids, pending.active);
            const changes = new Map(saved.map((meter) => [meter.id, meter]));
            table.refresh();
            setSelected((current) => current.filter((id) => !changes.has(id)));
            setPending(null);
            notify(`${saved.length} meter(s) ${pending.active ? "activated" : "deactivated"}.`);
        } catch (failure) {
            setStatusError(meterError(failure));
        } finally {
            setStatusSaving(false);
        }
    };
    const confirmStatus = (ids: string[], active: boolean) => {
        setStatusError("");
        setPending({ ids, active });
    };
    const columns: DataTableColumn<ZoneMeter>[] = [
        { key: "select", header: "Select", render: (meter) => <input type="checkbox"
            aria-label={`Select ${meter.meterNumber}`} checked={selected.includes(meter.id)}
            disabled={meter.status === "Deactivated" || (selected.length >= 100 && !selected.includes(meter.id))}
            onClick={(event) => event.stopPropagation()}
            onChange={(event) => setSelected((current) => event.target.checked ? [...current, meter.id] : current.filter((id) => id !== meter.id))} /> },
        { key: "meterNumber", header: "Meter", accessor: "meterNumber", sortable: true, render: (meter) => <span className="za-primary-cell"><strong>{meter.meterNumber}</strong><small>{meter.meterType}</small></span> },
        { key: "customer", header: "Customer", accessor: "customer", sortable: true, render: (meter) => <span className="za-primary-cell"><strong>{meter.customer}</strong><small>{meter.email}</small></span> },
        { key: "address", header: "Service address", accessor: "address" },
        { key: "lastReading", header: "Last reading", accessor: "lastReading", sortable: true, render: (meter) => `${formatNumber(meter.lastReading)} kWh` },
        { key: "lastSync", header: "Last sync", accessor: "lastSync" },
        { key: "status", header: "Status", render: (meter) => <StatusBadge status={meter.status} variant={meter.status === "Active" ? "success" : meter.status === "Offline" ? "warning" : "neutral"} /> },
        { key: "action", header: "Actions", align: "right", render: (meter) => <div onClick={(event) => event.stopPropagation()}>
            <Button size="sm" variant="outline" onClick={() => setForm({ meter })}>Edit</Button>
            <Button size="sm" variant="outline" onClick={() => confirmStatus([meter.id], meter.status === "Deactivated")}>
                {meter.status === "Deactivated" ? "Activate" : "Deactivate"}
            </Button>
            <button className="za-icon-button" type="button" aria-label={`Open ${meter.meterNumber}`} onClick={() => navigate(`/zone/meters/${meter.id}`)}><ArrowRight size={17} /></button>
        </div> },
    ];
    return <ZoneShell>
        {container}
        <PageHeader title="Meter management" description={`${zoneName} · Review connectivity, readings, and customer assignments`} actions={<><Button variant="outline" disabled={exporting || loading} onClick={() => void exportMeters()}>
            <ArrowDownToLine size={16} /> {exporting ? "Exporting…" : "Export"}
        </Button><Button variant="outline" disabled={loading || customersLoading || plansLoading || !!(error || customersError || plansError)} onClick={() => setImportOpen(true)}>Import CSV</Button><Button onClick={() => setForm({})}><Plus size={17} /> {t("Add meter")}</Button></>} />
        <div className="za-summary-strip"><span><strong>{filteredTotal.toLocaleString("en-IN")}</strong> meters shown</span><span><i className="za-dot za-dot--green" />{data?.counts.Active ?? 0} active</span><span><i className="za-dot za-dot--amber" />{data?.counts.Offline ?? 0} offline</span><span><i className="za-dot za-dot--slate" />{data?.counts.Maintenance ?? 0} in maintenance</span></div>
        <Panel title="Meter inventory" subtitle="Search and filter meters assigned to your zone">
            {selected.length > 0 && <Button variant="outline" onClick={() => confirmStatus(selected, false)}>Deactivate selected ({selected.length})</Button>}
            <SearchFilter searchValue={search} onSearchChange={(value) => table.filter("search", value)} placeholder="Search meter, customer, or address" filters={[
                { name: "meter-status", label: "Status", value: status, onChange: (value) => table.filter("status", value), options: [{ value: "Active", label: "Active" }, { value: "Offline", label: "Offline" }, { value: "Maintenance", label: "Maintenance" }, { value: "Deactivated", label: "Deactivated" }] },
                { name: "meter-type", label: "Type", value: meterType, onChange: (value) => table.filter("type", value), options: [{ value: "Smart meter", label: "Smart meter" }, { value: "Prepaid meter", label: "Prepaid meter" }] },
            ]} />
            {error ? <EmptyState title="Could not load meters" description={error} /> : loading ? <p>Loading meters…</p> : filteredTotal ? <><DataTable columns={columns} data={rows} rowKey="id" serverSort={table.sort} onRowClick={(meter) => navigate(`/zone/meters/${meter.id}`)} /><div className="za-table-footer"><span>Showing {filteredTotal ? (page - 1) * PAGE_SIZE + 1 : 0}–{Math.min(page * PAGE_SIZE, filteredTotal)} of {filteredTotal} meters</span><Pagination currentPage={page} totalPages={pageCount} onPageChange={table.setPage} /></div></> : <EmptyState title="No meters match these filters" description="Try a different search or clear one of the filters." action={<Button variant="outline" onClick={table.clear}>Clear filters</Button>} />}
        </Panel>
        {importOpen && <Modal isOpen onClose={() => setImportOpen(false)} title="Import meters from CSV">
            <ZoneMeterImport customers={customers} tariffPlans={plans.map((plan) => plan.name)}
                onSaved={table.refresh}
                close={() => setImportOpen(false)} />
        </Modal>}
        {form && <Modal isOpen onClose={() => setForm(null)} title={form.meter ? "Edit meter" : "Add meter"}>
            <MeterForm meter={form.meter} onCancel={() => setForm(null)} onSave={async (input) => {
                const saved = await saveZoneMeter(input, form.meter?.id);
                table.refresh();
                setForm(null);
                notify(`${saved.meterNumber} was saved.`);
            }} />
        </Modal>}
        {pending && <ConfirmDialog isOpen title={pending.active ? "Activate meter?" : "Deactivate meters?"}
            message={statusError || `${pending.active ? "Activate" : "Deactivate"} ${pending.ids.length} selected meter(s)?`}
            confirmText={pending.active ? "Activate" : "Deactivate"} onConfirm={() => void updateStatus()}
            onCancel={() => { if (!statusSaving) setPending(null); }} confirmDisabled={statusSaving} />}
    </ZoneShell>;
}
