import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import { AlertTriangle, Check, CheckCircle2, Clock3, RefreshCw } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import Modal from "../../../shared/components/Modal/Modal";
import type { ZoneAlert, ZoneAlertStatus } from "../types/zoneAdmin";
import { updateZoneRecord } from "../services/zoneAdminService";
import { ZoneShell, Panel } from "../components/ZoneShared";
import { useZoneToasts } from "../components/ZoneHooks";
import Pagination from "../../../shared/components/Pagination/Pagination";
import { useZoneTable } from "../components/useZoneTable";
import "./ZoneAlerts.css";

export function ZoneAlerts() {
    const { t } = useAppLanguage();
    const table = useZoneTable<ZoneAlert>("alerts", "createdAt", true);
    const { data, loading, error, refresh } = table;
    const { search, status, type: severity } = table.query;
    const [selected, setSelected] = useState<ZoneAlert | null>(null);
    const { notify, container } = useZoneToasts();
    const alerts = data?.items ?? [];
    const updateStatus = async (alert: ZoneAlert, next: ZoneAlertStatus) => { try { const updated = await updateZoneRecord("zoneAlerts", { ...alert, status: next }); refresh(); setSelected((current) => current?.id === alert.id ? updated : current); notify(`Alert ${alert.id} marked ${next.toLowerCase()}.`, next === "Resolved" ? "success" : "info"); } catch { notify("Could not update the alert. Please try again.", "error"); } };
    const columns: DataTableColumn<ZoneAlert>[] = [
        { key: "title", header: "Alert", accessor: "title", sortable: true, render: (alert) => <button className="za-alert-link" type="button" onClick={() => setSelected(alert)}><strong>{alert.title}</strong><small>{alert.detail}</small></button> },
        { key: "meterNumber", header: "Meter / location", render: (alert) => <span className="za-primary-cell"><strong>{alert.meterNumber}</strong><small>{alert.location}</small></span> },
        { key: "severity", header: "Severity", render: (alert) => <StatusBadge status={alert.severity} variant={alert.severity === "Critical" ? "danger" : alert.severity === "Warning" ? "warning" : "info"} /> },
        { key: "createdAt", header: "Received", accessor: "createdAt", sortable: true },
        { key: "status", header: "Status", render: (alert) => <StatusBadge status={alert.status} variant={alert.status === "Open" ? "danger" : alert.status === "Acknowledged" ? "warning" : "success"} /> },
        { key: "actions", header: "", align: "right", render: (alert) => alert.status === "Open" ? <Button size="sm" variant="outline" onClick={() => updateStatus(alert, "Acknowledged")}>Acknowledge</Button> : alert.status === "Acknowledged" ? <Button size="sm" variant="outline" onClick={() => updateStatus(alert, "Resolved")}>Resolve</Button> : <span className="za-resolved-mark"><Check size={15} /> {t("Done")}</span> },
    ];
    const openCount = data?.counts.Open ?? 0;
    return <ZoneShell>{container}<PageHeader title="Alerts" description="Monitor incidents and coordinate follow-up across your zone" actions={<Button variant="outline" onClick={() => { refresh(); notify("Refreshing zone alerts.", "info"); }}><RefreshCw size={16} /> Refresh alerts</Button>} />
        <div className="za-alert-summary"><div><span className="za-alert-summary__icon za-alert-summary__icon--critical"><AlertTriangle size={20} /></span><span><strong>{openCount}</strong><small>{t("Open alerts")}</small></span></div><div><span className="za-alert-summary__icon za-alert-summary__icon--warning"><Clock3 size={20} /></span><span><strong>{data?.counts.Acknowledged ?? 0}</strong><small>{t("Acknowledged")}</small></span></div><div><span className="za-alert-summary__icon za-alert-summary__icon--success"><CheckCircle2 size={20} /></span><span><strong>{data?.counts.Resolved ?? 0}</strong><small>{t("Resolved")}</small></span></div><div className="za-alert-summary__meta"><span>Connected to zone alerts</span><small>Refresh on demand</small></div></div>
        <Panel title="Zone alert center" subtitle="Review, acknowledge, and resolve operational events"><SearchFilter searchValue={search} onSearchChange={(value) => table.filter("search", value)} placeholder="Search alert, meter, or location" filters={[{ name: "severity", label: "Severity", value: severity, onChange: (value) => table.filter("type", value), options: [{ value: "Critical", label: "Critical" }, { value: "Warning", label: "Warning" }, { value: "Info", label: "Info" }] }, { name: "alert-status", label: "Status", value: status, onChange: (value) => table.filter("status", value), options: [{ value: "Open", label: "Open" }, { value: "Acknowledged", label: "Acknowledged" }, { value: "Resolved", label: "Resolved" }] }]} />
            {error ? <EmptyState title="Could not load alerts" description={error} /> : loading ? <p>Loading alerts…</p> : alerts.length ? <>
                <DataTable columns={columns} data={alerts} rowKey="id" serverSort={table.sort} />
                <Pagination currentPage={data?.page ?? 1} totalPages={Math.max(1, Math.ceil((data?.total ?? 0) / table.query.pageSize))} onPageChange={table.setPage} />
            </> : <EmptyState title="No alerts found" description="There are no alerts matching your search or filters." action={<Button variant="outline" onClick={table.clear}>Clear filters</Button>} />}
        </Panel>
        <Modal isOpen={selected !== null} onClose={() => setSelected(null)} title={selected?.title ?? "Alert details"}>{selected && <div className="za-alert-detail"><div className="za-alert-detail__badges"><StatusBadge status={selected.severity} variant={selected.severity === "Critical" ? "danger" : selected.severity === "Warning" ? "warning" : "info"} /><StatusBadge status={selected.status} /></div><p>{selected.detail}</p><dl className="za-detail-list"><div><dt>{t("Meter")}</dt><dd>{selected.meterNumber}</dd></div><div><dt>{t("Location")}</dt><dd>{selected.location}</dd></div><div><dt>{t("Received")}</dt><dd>{selected.createdAt}</dd></div></dl><div className="za-form__actions"><Button variant="secondary" onClick={() => setSelected(null)}>Close</Button>{selected.status === "Open" && <Button onClick={() => { updateStatus(selected, "Acknowledged"); setSelected(null); }}>Acknowledge</Button>}{selected.status === "Acknowledged" && <Button onClick={() => { updateStatus(selected, "Resolved"); setSelected(null); }}>Mark resolved</Button>}</div></div>}</Modal>
    </ZoneShell>;
}
