import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { BarChartView } from "../../../shared/components/charts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { EnterpriseMetersTable } from "../components/EnterpriseMetersTable";
import "../components/enterprise.css";
import { getZoneAverages } from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";

export default function MeterManagementPage() {
    const totals = useAsync(getZoneAverages, []);

    return (
        <div className="ent-page">
            <PageHeader
                title="Meter management"
                description="Meters across all zones"
            />

            <ChartCard
                title="Consumption by zone (kWh)"
                subtitle="Total monthly consumption"
                height={260}
                loading={totals.loading && !totals.data}
                error={totals.error}
                isEmpty={totals.data?.length === 0}
                actions={
                    totals.error ? (
                        <Button variant="secondary" onClick={totals.reload}>
                            Retry
                        </Button>
                    ) : null
                }
            >
                <BarChartView
                    data={totals.data ?? []}
                    xKey="zone"
                    series={[{ dataKey: "totalKwh", name: "Total kWh" }]}
                    unit="kWh"
                    height={260}
                />
            </ChartCard>

            <EnterpriseMetersTable showZoneColumn showZoneFilter />
        </div>
    );
}
