import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import type { TimeRange } from "../../../shared/components/ChartCard/TimeRangeToggle";
import { useState } from "react";
import { Link } from "react-router-dom";
import { AlertTriangle, Bell, ChevronRight, Download, Gauge, MapPin, RefreshCw, Users, Wifi } from "lucide-react";
import { Area, AreaChart, CartesianGrid, Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { tooltipProps } from "../../../shared/components/charts";
import type { ZoneAlert, ZoneConsumptionPoint, ZoneDashboardStats, ZoneProfile } from "../types/zoneAdmin";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData } from "../components/ZoneHooks";
import "./ZoneDashboard.css";

export function ZoneDashboard() {
    const { t } = useAppLanguage();
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const { data: statsRecords } = useZoneData<ZoneDashboardStats>("zoneDashboardStats");
    const { data: alerts } = useZoneData<ZoneAlert>("zoneAlerts");
    const [range, setRange] = useState<TimeRange>("Year");
    const resource = range === "Day" ? "zoneDailyConsumption" : range === "Week" ? "zoneWeeklyConsumption"
        : range === "Month" ? "zoneMonthlyConsumption" : "zoneYearlyConsumption";
    const { data: consumption, loading: consumptionLoading, error: consumptionError } = useZoneData<ZoneConsumptionPoint>(resource);
    const profile = profiles[0];
    const stats = statsRecords[0];
    const openAlerts = alerts.filter((alert) => alert.status === "Open").length;
    const hasUsage = consumption.some((point) => point.usage > 0 || point.previous > 0);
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
                <ChartCard title="Zone energy consumption" subtitle="Current and previous period (MWh)" height={300} loading={consumptionLoading} error={consumptionError}
                    isEmpty={!consumption || consumption.length === 0 || !hasUsage}
                    emptyMessage="No consumption data for this period."
                    range={{ value: range, onChange: setRange, options: ["Day", "Week", "Month", "Year"] }}>
                    <ResponsiveContainer width="100%" height="100%"><AreaChart data={consumption} margin={{ top: 8, right: 10, left: -16, bottom: 0 }}>
                        <defs><linearGradient id="zaUsage" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="var(--chart-1)" stopOpacity={0.24} /><stop offset="95%" stopColor="var(--chart-1)" stopOpacity={0.01} /></linearGradient></defs>
                        <CartesianGrid strokeDasharray="4 4" vertical={false} stroke="var(--chart-grid)" /><XAxis dataKey="label" axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><YAxis axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><Tooltip {...tooltipProps()} /><Legend />
                        <Area type="monotone" dataKey="usage" name="Current period" stroke="var(--chart-1)" strokeWidth={2.5} fill="url(#zaUsage)" />
                        <Area type="monotone" dataKey="previous" name="Previous period" stroke="var(--chart-2)" strokeWidth={2} strokeDasharray="5 5" fill="transparent" />
                    </AreaChart></ResponsiveContainer>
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
