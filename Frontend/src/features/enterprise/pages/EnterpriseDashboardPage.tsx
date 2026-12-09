import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import type { ReportPeriod } from "../types/enterprise.types";
import EnterpriseZoneMap from "../components/EnterpriseZoneMap";
import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { BarChartView } from "../../../shared/components/charts";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { StatCard } from "../../../shared/components/StatCard/StatCard";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import {
    getEnterpriseDashboard,
    generateMonthlyBills,
    getZoneAverages,
    getZoneComparison,
} from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";
import { formatNumber } from "../components/format";
import "./EnterpriseDashboardPage.css";

export default function EnterpriseDashboardPage() {
    const { locale, t } = useAppLanguage();
    const stats = useAsync(getEnterpriseDashboard, []);
    const averages = useAsync(getZoneAverages, []);
    const [consumptionRange, setConsumptionRange] = useState<ReportPeriod>("Month");
    const consumption = useAsync(() => getZoneComparison(consumptionRange), [consumptionRange]);
    const totals = (consumption.data ?? []).map(({ id, label, ...values }) => ({
        id, label, usage: Object.values(values).reduce<number>((sum, value) => sum + (typeof value === "number" ? value : 0), 0),
    }));
    const [billingMonth, setBillingMonth] = useState(() => {
        const now = new Date();
        return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
    });
    const [billingState, setBillingState] = useState("");
    const [billingError, setBillingError] = useState(false);
    const [generatingBills, setGeneratingBills] = useState(false);

    const submitBillGeneration = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setGeneratingBills(true);
        setBillingState("");
        setBillingError(false);
        try {
            const response = await generateMonthlyBills(billingMonth);
            setBillingState(
                `Generated ${response.data.generatedCount} bills. ${response.data.skippedExistingCount} existing bills were left unchanged.`,
            );
        } catch (error) {
            setBillingError(true);
            setBillingState(
                error instanceof Error ? error.message : "Monthly bills could not be generated.",
            );
        } finally {
            setGeneratingBills(false);
        }
    };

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
                    value={stats.data ? formatNumber(stats.data.totalZones, locale) : "—"}
                    loading={stats.loading && !stats.data}
                    linkLabel="Zones"
                    linkTo="/enterprise/zones"
                />
                <StatCard
                    label="Total meters"
                    value={stats.data ? formatNumber(stats.data.totalMeters, locale) : "—"}
                    loading={stats.loading && !stats.data}
                    linkLabel="Meters"
                    linkTo="/enterprise/meters"
                />
                <StatCard
                    label="Critical alerts"
                    value={
                        stats.data
                            ? formatNumber(stats.data.openCriticalAlertCount, locale)
                            : "—"
                    }
                    hint="Open critical alerts"
                    loading={stats.loading && !stats.data}
                    linkLabel="Alerts"
                    linkTo="/enterprise/alerts"
                />
            </div>

            <section className="ent-card" aria-labelledby="bill-generation-title">
                <h3 id="bill-generation-title">Generate monthly bills</h3>
                <form className="ent-bill-generation" onSubmit={submitBillGeneration}>
                    <label className="ent-field">
                        {t("Billing month")}
                        <input
                            type="month"
                            value={billingMonth}
                            onChange={(event) => setBillingMonth(event.target.value)}
                            required
                        />
                    </label>
                    <Button type="submit" disabled={generatingBills || !billingMonth}>
                        {generatingBills ? "Generating…" : "Generate bills"}
                    </Button>
                </form>
                {billingState ? (
                    <p className={billingError ? "ent-error-box" : "ent-banner"} role={billingError ? "alert" : "status"}>
                        {billingState}
                    </p>
                ) : null}
            </section>

            <EnterpriseZoneMap />
            <ChartCard title="Enterprise energy consumption" subtitle="Total usage across zones (kWh)"
                range={{ value: consumptionRange, options: ["Day", "Week", "Month", "Year"], onChange: setConsumptionRange }}
                loading={consumption.loading} error={consumption.error} isEmpty={!totals.length}>
                <BarChartView data={totals} xKey="label" series={[{ dataKey: "usage", name: "Consumption" }]} unit="kWh" />
            </ChartCard>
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
                    {stats.loading && !stats.data ? (
                        <p className="ent-muted" role="status">
                            Loading recent alerts...
                        </p>
                    ) : null}
                    {stats.data?.recentCriticalAlerts.length === 0 ? (
                        <EmptyState
                            title="No critical alerts"
                            description="Everything looks fine."
                        />
                    ) : null}
                    {stats.data?.recentCriticalAlerts.length ? (
                        <ul className="ent-list">
                            {stats.data.recentCriticalAlerts.map((alert) => (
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
