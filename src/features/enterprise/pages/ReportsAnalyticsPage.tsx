import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { BarChartView } from "../../../shared/components/charts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { getZoneComparison } from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";
import { getAllZones } from "../services/zoneService";
import type { ReportPeriod } from "../types/enterprise.types";
import "../components/enterprise.css";

export default function ReportsAnalyticsPage() {
    const [period, setPeriod] = useState<ReportPeriod>("Month");
    const zones = useAsync(getAllZones, []);
    const rows = useAsync(() => getZoneComparison(period), [period]);
    const series = (zones.data ?? []).map((zone) => ({
        dataKey: zone.name,
        name: zone.name,
    }));

    return (
        <div className="ent-page">
            <PageHeader
                title="Reports & analytics"
                description="Compare consumption between zones"
            />

            <ChartCard
                title="Consumption by zone (kWh)"
                subtitle={`Grouped by ${
                    period === "Week"
                        ? "day"
                        : period === "Month"
                          ? "week"
                          : "month"
                }`}
                height={360}
                range={{
                    value: period,
                    options: ["Week", "Month", "Year"],
                    onChange: (range) => {
                        if (
                            range === "Week" ||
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
        </div>
    );
}
