import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { BarChartView } from "../../../shared/components/charts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { getZoneComparison } from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";
import { getAllZones } from "../services/zoneService";
import type { ReportPeriod } from "../types/enterprise.types";
import "./ReportsAnalyticsPage.css";

export default function ReportsAnalyticsPage() {
    const [period, setPeriod] = useState<ReportPeriod>("Month");
    const zones = useAsync(getAllZones, []);
    const rows = useAsync(() => getZoneComparison(period), [period]);
    const series = (zones.data ?? []).map((zone) => ({
        dataKey: zone.name,
        name: zone.name,
    }));

    const heatMap = (zones.data ?? []).map((zone) => ({
        id: zone.id, name: zone.name,
        usage: (rows.data ?? []).reduce((total, row) => total + (Number(row[zone.name]) || 0), 0),
    })).sort((first, second) => second.usage - first.usage);
    const maximum = heatMap[0]?.usage ?? 0;

    return (
        <div className="ent-page">
            <PageHeader
                title="Reports & analytics"
                description="Compare consumption between zones"
            />

            <ChartCard
                title="Consumption by zone (kWh)"
                subtitle={`Grouped by ${
                    period === "Day" ? "hour" : period === "Week"
                        ? "day"
                        : period === "Month"
                          ? "week"
                          : "month"
                }`}
                height={360}
                range={{
                    value: period,
                    options: ["Day", "Week", "Month", "Year"],
                    onChange: (range) => {
                        if (
                            range === "Day" || range === "Week" ||
                            range === "Month" ||
                            range === "Year"
                        ) {
                            setPeriod(range);
                        }
                    },
                }}
                loading={
                    (rows.loading && !rows.data) ||
                    (zones.loading && !zones.data)
                }
                error={rows.error ?? zones.error}
                isEmpty={
                    rows.data?.length === 0 || zones.data?.length === 0
                }
                actions={
                    rows.error || zones.error ? (
                        <Button
                            variant="secondary"
                            onClick={() => {
                                rows.reload();
                                zones.reload();
                            }}
                        >
                            Retry
                        </Button>
                    ) : null
                }
            >
                <BarChartView
                    data={rows.data ?? []}
                    xKey="label"
                    series={series}
                    unit="kWh"
                    height={360}
                />
            </ChartCard>
            {(period === "Month" || period === "Year") && (
                <ChartCard title="Zone consumption heat map" subtitle="Zones ranked by total consumption in the selected period"
                    loading={rows.loading || zones.loading} error={rows.error ?? zones.error} isEmpty={heatMap.length === 0}>
                    <ul className="ent-consumption-heat-map">
                        {heatMap.map((zone) => <li key={zone.id}>
                            <strong>{zone.name}</strong>
                            <span>{zone.usage.toLocaleString("en-IN", { maximumFractionDigits: 1 })} kWh</span>
                            <meter min={0} max={maximum || 1} value={zone.usage} aria-label={`${zone.name} consumption`} />
                        </li>)}
                    </ul>
                </ChartCard>
            )}
        </div>
    );
}
