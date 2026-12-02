import { useState } from "react";
import { Activity, CheckCircle2, Download, Gauge } from "lucide-react";
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { tooltipProps } from "../../../shared/components/charts";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import type { ZoneAreaUsage, ZoneConsumptionPoint, ZoneDashboardStats, ZoneMeter, ZoneProfile, ZoneReport, ZoneUser } from "../types/zoneAdmin";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import { downloadCsv } from "../components/ZoneUtils";
import "./ZoneReports.css";

function ZapIcon() { return <Activity size={20} />; }
export function ZoneReports() {
    const [period, setPeriod] = useState<"Week" | "Month" | "Year">("Month");
    const [area, setArea] = useState("All service areas");
    const { notify, container } = useZoneToasts();
    const { data: monthlyConsumption } = useZoneData<ZoneConsumptionPoint>("zoneMonthlyConsumption");
    const { data: weeklyConsumption } = useZoneData<ZoneConsumptionPoint>("zoneWeeklyConsumption");
    const { data: yearlyConsumption } = useZoneData<ZoneConsumptionPoint>("zoneYearlyConsumption");
    const { data: areaUsage } = useZoneData<ZoneAreaUsage>("zoneAreaUsage");
    const { data: reports } = useZoneData<ZoneReport>("zoneReports");
    const { data: meters } = useZoneData<ZoneMeter>("zoneMeters");
    const { data: users } = useZoneData<ZoneUser>("zoneUsers");
    const { data: profiles } = useZoneData<ZoneProfile>("zones");
    const { data: statsRecords } = useZoneData<ZoneDashboardStats>("zoneDashboardStats");
    const stats = statsRecords[0];
    const zoneName = profiles[0]?.name ?? "Zone";
    const data = period === "Week" ? weeklyConsumption : period === "Year" ? yearlyConsumption : monthlyConsumption;
    const title = period === "Week" ? "This week" : period === "Year" ? "This year" : "This month";
    const visibleAreaUsage = area === "All service areas" ? areaUsage : areaUsage.filter((item) => item.area.toLowerCase().startsWith(area.split(" ")[0].toLowerCase()));
    return <ZoneShell>{container}<PageHeader title="Reports & analytics" description={`${zoneName} · Energy usage, meter health, and service performance`} actions={<Button onClick={() => { downloadCsv(`zone-${period.toLowerCase()}-report.csv`, ["Period", "Service area", "Energy usage (MWh)", "Previous period (MWh)"], data.map((item) => [item.label, area, item.usage, item.previous])); notify(`${period} zone report downloaded.`, "success"); }}><Download size={16} /> Download report</Button>} />
        <div className="za-report-controls"><span className="za-period-label">Reporting period</span><div className="za-segmented">{(["Week", "Month", "Year"] as const).map((item) => <button key={item} type="button" aria-pressed={period === item} className={period === item ? "is-active" : ""} onClick={() => setPeriod(item)}>{item}</button>)}</div><label className="za-field za-field--inline"><span>Service area</span><select value={area} onChange={(event) => setArea(event.target.value)}><option>All service areas</option>{(profiles[0]?.serviceAreas ?? []).map((serviceArea) => <option key={serviceArea}>{serviceArea}</option>)}</select></label></div>
        <div className="za-metrics"><Metric label="Energy delivered" value={`${(period === "Week" ? stats?.weeklyEnergyMwh : period === "Year" ? stats?.yearlyEnergyMwh : stats?.monthlyEnergyMwh ?? 0)?.toLocaleString("en-IN") ?? 0} MWh`} icon={<Activity size={20} />} footnote={`${stats?.averageUsageChangePercent ?? 0}% vs previous period`} /><Metric label="Average daily usage" value={`${stats?.averageDailyUsageKwh ?? 0} kWh`} icon={<Gauge size={20} />} tone="green" footnote="Across active meters" /><Metric label="Peak demand" value={`${stats?.peakDemandKw ?? 0} kW`} icon={<ZapIcon />} tone="amber" /><Metric label="Collection rate" value={`${stats?.collectionRate ?? 0}%`} icon={<CheckCircle2 size={20} />} tone="violet" footnote={`${stats?.collectionRateChangePercent ?? 0}% this month`} /></div>
        <div className="za-dashboard-grid"><ChartCard title={`${title} energy usage`} subtitle={`${area} · Current period vs previous period (MWh)`} height={310}><ResponsiveContainer width="100%" height="100%"><AreaChart data={data} margin={{ top: 8, right: 10, left: -16, bottom: 0 }}><defs><linearGradient id="zaReportUsage" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="var(--chart-1)" stopOpacity={0.2} /><stop offset="95%" stopColor="var(--chart-1)" stopOpacity={0} /></linearGradient></defs><CartesianGrid strokeDasharray="4 4" vertical={false} stroke="var(--chart-grid)" /><XAxis dataKey="label" axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><YAxis axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><Tooltip {...tooltipProps()} /><Legend /><Area type="monotone" dataKey="usage" name="Current period" stroke="var(--chart-1)" fill="url(#zaReportUsage)" strokeWidth={2.5} /><Area type="monotone" dataKey="previous" name="Previous period" stroke="var(--chart-2)" fill="transparent" strokeDasharray="5 5" strokeWidth={2} /></AreaChart></ResponsiveContainer></ChartCard>
            <ChartCard title="Usage by service area" subtitle="Energy delivered this month (MWh)" height={310}><ResponsiveContainer width="100%" height="100%"><BarChart data={visibleAreaUsage} margin={{ top: 8, right: 4, left: -16, bottom: 0 }}><CartesianGrid strokeDasharray="4 4" vertical={false} stroke="var(--chart-grid)" /><XAxis dataKey="area" axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 11 }} /><YAxis axisLine={false} tickLine={false} tick={{ fill: "var(--chart-axis)", fontSize: 12 }} /><Tooltip {...tooltipProps()} /><Bar dataKey="usage" name="MWh" fill="var(--chart-1)" radius={[5, 5, 0, 0]} /></BarChart></ResponsiveContainer></ChartCard>
        </div>
        <Panel title="Report library" subtitle="Ready-to-export summaries for this zone"><div className="za-report-list">{reports.map((report) => <div className="za-report-item" key={report.id}><span className="za-report-item__icon"><Download size={17} /></span><span><strong>{report.title}</strong><small>{report.detail} · {report.updatedAt}</small></span><Button size="sm" variant="outline" onClick={() => { const rows = report.kind === "meters" ? meters.map((meter) => [meter.meterNumber, meter.status, meter.lastSync, meter.monthlyUsage]) : report.kind === "users" ? users.map((user) => [user.name, user.email, user.role, user.status]) : monthlyConsumption.map((item) => [item.label, item.usage, item.previous]); const headers = report.kind === "meters" ? ["Meter", "Status", "Last sync", "Monthly usage (kWh)"] : report.kind === "users" ? ["Name", "Email", "Role", "Status"] : ["Month", "Usage (MWh)", "Previous year (MWh)"]; downloadCsv(`zone-report-${report.id}.csv`, headers, rows); notify(`${report.title} downloaded.`, "success"); }}>Export</Button></div>)}</div></Panel>
    </ZoneShell>;
}
