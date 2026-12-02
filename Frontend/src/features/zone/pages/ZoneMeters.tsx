import { useMemo, useState, type FormEvent } from "react";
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
import type { ZoneMeter, ZoneProfile } from "../types/zoneAdmin";
import { createZoneRecord } from "../services/zoneAdminService";
import { ZoneShell, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import { PAGE_SIZE, formatNumber, downloadCsv } from "../components/ZoneUtils";
import "./ZoneMeters.css";

function MeterForm({ onSubmit, onCancel }: { onSubmit: (meter: ZoneMeter) => void; onCancel: () => void }) {
    const [meterNumber, setMeterNumber] = useState("");
    const [customer, setCustomer] = useState("");
    const [email, setEmail] = useState("");
    const [address, setAddress] = useState("");
    const [meterType, setMeterType] = useState<ZoneMeter["meterType"]>("Smart meter");
    const { data: tariffPlans } = useZoneData<{ id: string; name: string }>("zoneTariffPlans");
    const [tariffPlan, setTariffPlan] = useState("");
    const submit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        onSubmit({ id: meterNumber.toLowerCase(), meterNumber, customer, email, address, meterType, status: "Active", lastReading: 0, lastSync: "Not synced yet", monthlyUsage: 0, installedOn: new Date().toISOString().slice(0, 10), tariffPlan });
    };
    return <form className="za-form" onSubmit={submit}>
        <FormField label="Meter number" name="meter-number" value={meterNumber} onChange={setMeterNumber} placeholder="e.g. MNG-20430" required />
        <FormField label="Customer name" name="meter-customer" value={customer} onChange={setCustomer} placeholder="Full name" required />
        <FormField label="Customer email" name="meter-email" type="email" value={email} onChange={setEmail} placeholder="name@example.com" required />
        <FormField label="Service address" name="meter-address" value={address} onChange={setAddress} placeholder="Street, area, city" required />
        <label className="za-field"><span>Meter type</span><select value={meterType} onChange={(event) => setMeterType(event.target.value as ZoneMeter["meterType"])}><option>Smart meter</option><option>Prepaid meter</option></select></label>
        <label className="za-field"><span>Tariff plan</span><select value={tariffPlan} onChange={(event) => setTariffPlan(event.target.value)} required><option value="">Select tariff plan</option>{tariffPlans.map((plan) => <option key={plan.id} value={plan.name}>{plan.name}</option>)}</select></label>
        <div className="za-form__actions"><Button variant="secondary" onClick={onCancel}>Cancel</Button><Button type="submit"><Plus size={16} /> Add meter</Button></div>
    </form>;
}
export function ZoneMeters() {
    const navigate = useNavigate();
    const { data: meters, setData: setMeters, loading, error } = useZoneData<ZoneMeter>("zoneMeters");
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const zoneName = profiles[0]?.name ?? "Zone";
    const [search, setSearch] = useState("");
    const [status, setStatus] = useState("");
    const [meterType, setMeterType] = useState("");
    const [page, setPage] = useState(1);
    const [adding, setAdding] = useState(false);
    const { notify, container } = useZoneToasts();
    const filtered = useMemo(() => meters.filter((meter) => {
        const term = search.trim().toLowerCase();
        return (!term || [meter.meterNumber, meter.customer, meter.email, meter.address].some((value) => value.toLowerCase().includes(term))) && (!status || meter.status === status) && (!meterType || meter.meterType === meterType);
    }), [meters, search, status, meterType]);
    const pageCount = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    const columns: DataTableColumn<ZoneMeter>[] = [
        { key: "meterNumber", header: "Meter", accessor: "meterNumber", sortable: true, render: (meter) => <span className="za-primary-cell"><strong>{meter.meterNumber}</strong><small>{meter.meterType}</small></span> },
        { key: "customer", header: "Customer", accessor: "customer", sortable: true, render: (meter) => <span className="za-primary-cell"><strong>{meter.customer}</strong><small>{meter.email}</small></span> },
        { key: "address", header: "Service address", accessor: "address" },
        { key: "lastReading", header: "Last reading", accessor: "lastReading", sortable: true, render: (meter) => `${formatNumber(meter.lastReading)} kWh` },
        { key: "lastSync", header: "Last sync", accessor: "lastSync" },
        { key: "status", header: "Status", render: (meter) => <StatusBadge status={meter.status} variant={meter.status === "Active" ? "success" : meter.status === "Offline" ? "warning" : "neutral"} /> },
        { key: "action", header: "", align: "right", render: (meter) => <button className="za-icon-button" type="button" aria-label={`Open ${meter.meterNumber}`} onClick={(event) => { event.stopPropagation(); navigate(`/zone/meters/${meter.id}`); }}><ArrowRight size={17} /></button> },
    ];
    return <ZoneShell>
        {container}
        <PageHeader title="Meter management" description={`${zoneName} · Review connectivity, readings, and customer assignments`} actions={<><Button variant="outline" onClick={() => { downloadCsv("zone-meter-inventory.csv", ["Meter number", "Customer", "Email", "Address", "Type", "Status", "Last reading (kWh)", "Last sync"], filtered.map((meter) => [meter.meterNumber, meter.customer, meter.email, meter.address, meter.meterType, meter.status, meter.lastReading, meter.lastSync])); notify("Meter inventory exported as CSV.", "info"); }}><ArrowDownToLine size={16} /> Export</Button><Button onClick={() => setAdding(true)}><Plus size={17} /> Add meter</Button></>} />
        <div className="za-summary-strip"><span><strong>{meters.length.toLocaleString("en-IN")}</strong> meters shown</span><span><i className="za-dot za-dot--green" />{meters.filter((meter) => meter.status === "Active").length} active</span><span><i className="za-dot za-dot--amber" />{meters.filter((meter) => meter.status === "Offline").length} offline</span><span><i className="za-dot za-dot--slate" />{meters.filter((meter) => meter.status === "Maintenance").length} in maintenance</span></div>
        <Panel title="Meter inventory" subtitle="Search and filter meters assigned to your zone">
            <SearchFilter searchValue={search} onSearchChange={(value) => { setSearch(value); setPage(1); }} placeholder="Search meter, customer, or address" filters={[
                { name: "meter-status", label: "Status", value: status, onChange: (value) => { setStatus(value); setPage(1); }, options: [{ value: "Active", label: "Active" }, { value: "Offline", label: "Offline" }, { value: "Maintenance", label: "Maintenance" }] },
                { name: "meter-type", label: "Type", value: meterType, onChange: (value) => { setMeterType(value); setPage(1); }, options: [{ value: "Smart meter", label: "Smart meter" }, { value: "Prepaid meter", label: "Prepaid meter" }] },
            ]} />
            {error ? <EmptyState title="Could not load meters" description={error} /> : loading ? <p>Loading meters…</p> : filtered.length ? <><DataTable columns={columns} data={rows} rowKey="id" onRowClick={(meter) => navigate(`/zone/meters/${meter.id}`)} /><div className="za-table-footer"><span>Showing {filtered.length ? (page - 1) * PAGE_SIZE + 1 : 0}–{Math.min(page * PAGE_SIZE, filtered.length)} of {filtered.length} meters</span><Pagination currentPage={page} totalPages={pageCount} onPageChange={setPage} /></div></> : <EmptyState title="No meters match these filters" description="Try a different search or clear one of the filters." action={<Button variant="outline" onClick={() => { setSearch(""); setStatus(""); setMeterType(""); }}>Clear filters</Button>} />}
        </Panel>
        <Modal isOpen={adding} onClose={() => setAdding(false)} title="Add meter"><MeterForm onCancel={() => setAdding(false)} onSubmit={async (meter) => { try { const saved = await createZoneRecord("zoneMeters", meter); setMeters((current) => [saved, ...current]); setAdding(false); setPage(1); notify(`${saved.meterNumber} was added to ${zoneName}.`); } catch { notify("Could not save the meter. Please try again.", "error"); } }} /></Modal>
    </ZoneShell>;
}
