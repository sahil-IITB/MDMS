import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import type { TimeRange } from "../../../shared/components/ChartCard/TimeRangeToggle";
import { useState } from "react";
import { Link } from "react-router-dom";
import { AlertTriangle, Bell, ChevronRight, Download, Gauge, MapPin, RefreshCw, Users, Wifi } from "lucide-react";
import { Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import Pagination from "../../../shared/components/Pagination/Pagination";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { tooltipProps } from "../../../shared/components/charts";
import type { ZoneAlert, ZoneMeterConsumption, ZoneDashboardStats, ZoneProfile } from "../types/zoneAdmin";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData } from "../components/ZoneHooks";
import "./ZoneDashboard.css";

export function ZoneDashboard() {
    const { t } = useAppLanguage();
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const { data: statsRecords } = useZoneData<ZoneDashboardStats>("zoneDashboardStats");
    const { data: alerts } = useZoneData<ZoneAlert>("zoneAlerts");
    const [range, setRange] = useState<TimeRange>("Year");
    const [meterPage, setMeterPage] = useState(1);
    const { data, loading: consumptionLoading, error: consumptionError } =
        useZoneData<ZoneMeterConsumption>(`zoneMeterConsumption/${range}`);
    const consumption = data.filter((meter) => meter.readings > 0)
        .sort((first, second) => second.consumptionKwh - first.consumptionKwh);
    const metersPerPage = 8;
    const meterPages = Math.ceil(consumption.length / metersPerPage);
    const pageStart = (meterPage - 1) * metersPerPage;
    const visibleMeters = consumption.slice(pageStart, pageStart + metersPerPage);
    const profile = profiles[0];
    const stats = statsRecords[0];
    const openAlerts = alerts.filter((alert) => alert.status === "Open").length;
    const statusData = [
        { name: "Active", value: stats?.onlineMeters ?? 0, color: "var(--chart-success)" },
        { name: "Offline", value: stats?.offlineMeters ?? 0, color: "var(--chart-4)" },
        { name: "Maintenance", value: stats?.maintenanceMeters ?? 0, color: "var(--chart-axis)" },
    ];
    return (
        <ZoneShell>
            <PageHeader title="Zone dashboard" description={`${profile?.name ?? "Zone"} · Live operations overview`} actions={<Button variant="outline" size="sm" onClick={() => window.print()}><Download size={16} /> Export overview</Button>} />
            <div className="za-metrics">
                <Metric label="Total meters" value={(stats?.totalMeters ?? 0).toLocaleString("en-IN")} icon={<Gauge size={20} />} footnote={`Across ${stats?.activeServiceAreas ?? 0} service areas`} />
                <Metric label="Online right now" value={`${stats?.onlineRate ?? 0}%`} icon={<Wifi size={20} />} tone="green" footnote={`${(stats?.onlineMeters ?? 0).toLocaleString("en-IN")} meters reporting`} />
                <Metric label="Registered consumers" value={(stats?.registeredConsumers ?? 0).toLocaleString("en-IN")} icon={<Users size={20} />} tone="violet" />
                <Metric label="Open alerts" value={openAlerts} icon={<Bell size={20} />} tone="amber" footnote={`${openAlerts} require attention`} />
            </div>
            <div className="za-dashboard-grid">
                <ChartCard title="Zone energy consumption" subtitle="Consumption by meter (kWh)" height={300}
                    loading={consumptionLoading} error={consumptionError && "Could not load meter consumption."}
                    isEmpty={consumption.length === 0} emptyMessage="No consumption data for this period."
                    range={{ value: range, onChange: (value) => { setRange(value); setMeterPage(1); }, options: ["Day", "Week", "Month", "Year"] }}>
                    <div className="za-meter-consumption">
                        <ResponsiveContainer width="100%" height={240}>
                            <BarChart data={visibleMeters} layout="vertical" margin={{ top: 8, right: 16, bottom: 0, left: 4 }}>
                                <CartesianGrid strokeDasharray="4 4" horizontal={false} stroke="var(--chart-grid)" />
                                <XAxis type="number" domain={[0, consumption[0]?.consumptionKwh ?? 0]} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} />
                                <YAxis type="category" dataKey="meterNumber" width={120} interval={0}
                                    tick={{ fill: "var(--chart-axis)", fontSize: 12 }} />
                                <Tooltip {...tooltipProps()} />
                                <Bar dataKey="consumptionKwh" name="Consumption (kWh)" maxBarSize={20} fill="var(--chart-1)" radius={[0, 4, 4, 0]} />
                            </BarChart>
                        </ResponsiveContainer>
                        <Pagination currentPage={meterPage} totalPages={meterPages} onPageChange={setMeterPage} />
                    </div>
                </ChartCard>
                <ChartCard title="Meter connectivity" subtitle="Current fleet status" height={300}>
                    <div className="za-donut-wrap"><ResponsiveContainer width="100%" height="100%"><PieChart><Pie data={statusData} dataKey="value" nameKey="name" innerRadius={68} outerRadius={98} paddingAngle={3} stroke="none">{statusData.map((item) => <Cell key={item.name} fill={item.color} />)}</Pie><Tooltip {...tooltipProps()} /></PieChart></ResponsiveContainer><div className="za-donut-center"><strong>{(stats?.totalMeters ?? 0).toLocaleString("en-IN")}</strong><span>{t("Total meters")}</span></div></div>
                    <div className="za-legend">{statusData.map((item) => <span key={item.name}><i style={{ background: item.color }} />{item.name}<strong>{item.value.toLocaleString("en-IN")}</strong></span>)}</div>
                </ChartCard>
            </div>
            <div className="za-dashboard-grid za-dashboard-grid--bottom">
                <Panel title="Needs attention" subtitle="Alerts and equipment requiring follow-up" action={<Link className="za-text-link" to="/zone/alerts">View all <ChevronRight size={15} /></Link>}>
                    <div className="za-compact-list">{alerts.filter((alert) => alert.status !== "Resolved").slice(0, 4).map((alert) => <Link className="za-alert-row" to="/zone/alerts" key={alert.id}><span className={`za-alert-row__icon za-alert-row__icon--${alert.severity.toLowerCase()}`}><AlertTriangle size={17} /></span><span className="za-alert-row__content"><strong>{alert.title}</strong><small>{alert.meterNumber} · {alert.location}</small></span><StatusBadge status={alert.severity} /><span className="za-alert-row__time">{alert.createdAt}</span></Link>)}</div>
                </Panel>
                <Panel title="Meter sync status" subtitle="Recent fleet communication" action={<Link className="za-text-link" to="/zone/meters">{t("Meter inventory")} <ChevronRight size={15} /></Link>}>
                    <div className="za-sync-summary"><span className="za-sync-summary__icon"><RefreshCw size={19} /></span><div><strong>{(stats?.onlineMeters ?? 0).toLocaleString("en-IN")} meters synced</strong><small>Last fleet sync completed {stats?.lastFleetSync ?? "—"}</small></div><StatusBadge status="Healthy" variant="success" /></div>
                    <div className="za-progress"><span style={{ width: `${stats?.onlineRate ?? 0}%` }} /></div><div className="za-sync-foot"><span>{stats?.onlineRate ?? 0}% reporting within 15 minutes</span><span>{stats?.metersNeedingReview ?? 0} need review</span></div>
                    <div className="za-coverage-note"><MapPin size={15} /> Highest coverage: {stats?.highestCoverageArea ?? "—"} · {stats?.highestCoveragePercent ?? 0}% online</div>
                </Panel>
            </div>
        </ZoneShell>
    );
}
