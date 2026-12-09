import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { Link, useParams } from "react-router-dom";
import { Activity, ArrowLeft, ArrowRight, CheckCircle2, Clock3, Gauge, MapPin, RefreshCw, Users } from "lucide-react";
import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { tooltipProps } from "../../../shared/components/charts";
import type { ZoneMeter, ZoneMeterReading, ZoneProfile, ZoneConsumptionPoint } from "../types/zoneAdmin";
import { createZoneServiceRequest, requestZoneMeterSync } from "../services/zoneAdminService";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import { formatNumber } from "../components/ZoneUtils";
import "./ZoneMeterDetails.css";

export function ZoneMeterDetails() {
    const { t } = useAppLanguage();
    const { meterId = "" } = useParams();
    const { data: meters, loading: metersLoading } = useZoneData<ZoneMeter>("zoneMeters");
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const { data: allReadings } = useZoneData<ZoneMeterReading>("zoneMeterReadings");
    const { data: hourlyDemand } = useZoneData<ZoneConsumptionPoint>(`zoneHourlyDemand/${meterId}`);
    const meter = meters.find((item) => item.id === meterId || item.meterNumber === meterId);
    const { notify, container } = useZoneToasts();
    if (metersLoading) return <ZoneShell>{container}<PageHeader title="Meter details" /><p>Loading meter details…</p></ZoneShell>;
    if (!meter) return <ZoneShell>{container}<PageHeader title="Meter details" /><EmptyState title="Meter not found" description="This meter may have been removed or assigned to another zone." action={<Link className="za-back-link" to="/zone/meters"><ArrowLeft size={16} /> Back to meter management</Link>} /></ZoneShell>;
    const readings = allReadings.filter((reading) => reading.meterId === meter.id);
    const columns: DataTableColumn<ZoneMeterReading>[] = [
        { key: "day", header: "Date", accessor: "day", sortable: true, render: (reading) => new Date(`${reading.day}T00:00:00`).toLocaleDateString("en-IN", { day: "numeric", month: "short" }) },
        { key: "reading", header: "Cumulative reading", render: (row) => `${formatNumber(row.reading)} kWh` },
        { key: "consumption", header: "Daily consumption", render: (row) => `${formatNumber(row.consumption)} kWh` },
        { key: "signal", header: "Signal", render: (row) => <StatusBadge status={row.signal} variant={row.signal === "Good" ? "success" : "warning"} /> },
    ];
    return <ZoneShell>
        {container}
        <Link className="za-back-link" to="/zone/meters"><ArrowLeft size={16} /> {t("Meter management")}</Link>
        <PageHeader title={meter.meterNumber} description={`${meter.customer} · ${meter.address}`} actions={<><Button variant="outline" onClick={async () => { try { const request = await requestZoneMeterSync(meter.id); notify(`Sync request ${request.status.toLowerCase()} for ${meter.meterNumber}.`, "info"); } catch { notify("Could not queue the meter sync request.", "error"); } }}><RefreshCw size={16} /> Sync meter</Button><Button onClick={async () => { try { const request = await createZoneServiceRequest(meter.id); notify(`Service request ${request.id.slice(0, 8)} created for ${meter.meterNumber}.`); } catch { notify("Could not create the service request.", "error"); } }}>Create service request</Button></>} />
        <div className="za-detail-status"><span><StatusBadge status={meter.status} variant={meter.status === "Active" ? "success" : meter.status === "Offline" ? "warning" : "neutral"} /></span><span><Clock3 size={15} /> {t("Last sync")} {meter.lastSync}</span><span><Gauge size={15} /> {meter.meterType}</span><span><MapPin size={15} /> {profiles[0]?.name ?? "Zone"}</span></div>
        <div className="za-detail-metrics"><Metric label="Current reading" value={`${formatNumber(meter.lastReading)} kWh`} icon={<Gauge size={20} />} /><Metric label="This month" value={`${formatNumber(meter.monthlyUsage)} kWh`} icon={<Activity size={20} />} tone="green" /><Metric label="Customer" value={meter.customer} icon={<Users size={20} />} tone="violet" /><Metric label="Installed" value={new Date(`${meter.installedOn}T00:00:00`).toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" })} icon={<CheckCircle2 size={20} />} tone="amber" /></div>
        <div className="za-dashboard-grid"><ChartCard title="Consumption trend" subtitle="Daily energy use over the last 30 days" height={280}><ResponsiveContainer width="100%" height="100%"><AreaChart data={hourlyDemand} margin={{ top: 8, right: 8, left: -18, bottom: 0 }}><CartesianGrid strokeDasharray="4 4" vertical={false} stroke="var(--chart-grid)" /><XAxis dataKey="label" axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><YAxis axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><Tooltip {...tooltipProps()} /><Area type="monotone" dataKey="usage" name="kWh" stroke="var(--chart-1)" fill="var(--chart-1)" fillOpacity={0.14} strokeWidth={2} /></AreaChart></ResponsiveContainer></ChartCard>
            <Panel title="Customer and service" subtitle="Meter assignment details"><dl className="za-detail-list"><div><dt>{t("Customer")}</dt><dd>{meter.customer}</dd></div><div><dt>{t("Email")}</dt><dd>{meter.email}</dd></div><div><dt>{t("Service address")}</dt><dd>{meter.address}</dd></div><div><dt>Tariff plan</dt><dd>{meter.tariffPlan}</dd></div><div><dt>Meter serial</dt><dd>{meter.meterNumber}</dd></div></dl><Button variant="outline" onClick={() => notify("Customer account navigation is not available yet.", "info")}>View customer record <ArrowRight size={15} /></Button></Panel>
        </div>
        <Panel title="Recent readings" subtitle="Latest meter telemetry received by the zone">
            <DataTable columns={columns} data={readings} rowKey="day" />
        </Panel>
    </ZoneShell>;
}
