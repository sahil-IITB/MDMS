import { Link } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { BarChartView } from "../../../shared/components/charts";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { StatCard } from "../../../shared/components/StatCard/StatCard";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { getOpenCriticalAlertCount, getRecentCriticalAlerts } from "../services/alertService";
import { getMeterCount } from "../services/meterService";
import { getZoneAverages } from "../services/analyticsService";
import { getZoneCount } from "../services/zoneService";
import { useAsync } from "../services/useEnterpriseData";
import type { Alert } from "../types/enterprise.types";
import { formatNumber } from "../components/format";
import "./EnterpriseDashboardPage.css";

export default function EnterpriseDashboardPage() {
    const stats = useAsync(async () => {
        const [zones, meters, critical] = await Promise.all([
            getZoneCount(),
            getMeterCount(),
            getOpenCriticalAlertCount(),
        ]);
        return { zones, meters, critical };
    }, []);
    const averages = useAsync(getZoneAverages, []);
    const recent = useAsync(() => getRecentCriticalAlerts(5), []);

    return (
        <div className="ent-page">
            <PageHeader
                title="Enterprise dashboard"
                description="Overview of all zones"
            />

            {stats.error ? (
                <div className="ent-error-box" role="alert">
                    <span>Could not load dashboard statistics: {stats.error}</span>
                    <Button variant="secondary" onClick={stats.reload}>
                        Retry
                    </Button>
                </div>
            ) : null}

            <div className="ent-grid-3">
                <StatCard
                    label="Total zones"
                    value={stats.data ? formatNumber(stats.data.zones) : "—"}
                    loading={stats.loading && !stats.data}
                    linkLabel="Zones"
                    linkTo="/enterprise/zones"
                />
                <StatCard
                    label="Total meters"
                    value={stats.data ? formatNumber(stats.data.meters) : "—"}
                    loading={stats.loading && !stats.data}
                    linkLabel="Meters"
                    linkTo="/enterprise/meters"
                />
                <StatCard
                    label="Critical alerts"
                    value={stats.data ? formatNumber(stats.data.critical) : "—"}
                    hint="Open critical alerts"
                    loading={stats.loading && !stats.data}
                    linkLabel="Alerts"
                    linkTo="/enterprise/alerts"
                />
            </div>

            <div className="ent-grid-chart">
                <ChartCard
                    title="Average consumption per zone (kWh)"
                    subtitle="Average monthly consumption per meter"
                    loading={averages.loading && !averages.data}
                    error={averages.error}
                    isEmpty={averages.data?.length === 0}
                >
                    <BarChartView
                        data={averages.data ?? []}
                        xKey="zone"
                        series={[{ dataKey: "avgKwh", name: "Avg kWh" }]}
                        unit="kWh"
                    />
                </ChartCard>

                <section className="ent-card">
                    <h3>Recent critical alerts</h3>
                    {recent.error ? (
                        <div className="ent-error-box" role="alert">
                            <span>Could not load recent alerts: {recent.error}</span>
                            <Button variant="secondary" onClick={recent.reload}>
                                Retry
                            </Button>
                        </div>
                    ) : null}
                    {recent.loading && !recent.data ? (
                        <p className="ent-muted" role="status">
                            Loading recent alerts...
                        </p>
                    ) : null}
                    {recent.data?.length === 0 ? (
                        <EmptyState
                            title="No critical alerts"
                            description="Everything looks fine."
                        />
                    ) : null}
                    {recent.data && recent.data.length > 0 ? (
                        <ul className="ent-list">
                            {recent.data.map((alert: Alert) => (
                                <li key={alert.id}>
                                    <div>
                                        <strong>{alert.type}</strong>
                                        <span>
                                            {alert.meterNo}, {alert.zoneName}
                                        </span>
                                    </div>
                                    <StatusBadge
                                        status={alert.severity}
                                        variant={
                                            alert.severity === "Critical"
                                                ? "danger"
                                                : "warning"
                                        }
                                    />
                                </li>
                            ))}
                        </ul>
                    ) : null}
                    <p>
                        <Link className="ent-link" to="/enterprise/alerts">
                            View all alerts &rsaquo;
                        </Link>
                    </p>
                </section>
            </div>
        </div>
    );
}
