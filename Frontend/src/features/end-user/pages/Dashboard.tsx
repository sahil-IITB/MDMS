import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useEffect, useState } from "react";
import { ArrowDownToLine, ArrowUpRight, Bell, CalendarDays, CreditCard, Gauge, ReceiptText, Zap } from "lucide-react";
import { useNavigate } from "react-router-dom";
import PageHeader from "../../../shared/components/PageHeader";
import { StatCard } from "../../../shared/components/StatCard/StatCard";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import type { TimeRange } from "../../../shared/components/ChartCard/TimeRangeToggle";
import { LineChartView } from "../../../shared/components/charts/LineChartView";
import Button from "../../../shared/components/Button/Button";
import { getConsumption, getDashboardSummary } from "../services/consumptionService";
import type { ConsumptionPoint, DashboardSummary } from "../types/consumption";
import "./Dashboard.css";

function formatDate(date: string | null, locale: string) {
    if (!date) return "—";

    return new Intl.DateTimeFormat(locale, {
        day: "numeric",
        month: "short",
        year: "numeric",
    }).format(new Date(`${date}T00:00:00`));
}

function formatTimestamp(value: string | null | undefined, locale: string) {
    if (!value) return "—";

    return new Intl.DateTimeFormat(locale, {
        day: "numeric",
        month: "short",
        year: "numeric",
        hour: "numeric",
        minute: "2-digit",
    }).format(new Date(value));
}

function formatToday(locale: string) {
    return new Intl.DateTimeFormat(locale, {
        weekday: "long",
        day: "numeric",
        month: "long",
        year: "numeric",
    }).format(new Date());
}

function Dashboard() {
    const { locale, t } = useAppLanguage();
    const currencyFormatter = new Intl.NumberFormat(locale, {
        style: "currency",
        currency: "INR",
        maximumFractionDigits: 2,
    });

    const navigate = useNavigate();
    const [range, setRange] = useState<TimeRange>("Day");
    const [summaryState, setSummaryState] = useState<
        | { status: "loading" }
        | { status: "success"; data: DashboardSummary }
        | { status: "error"; message: string }
    >({ status: "loading" });
    const [chartState, setChartState] = useState<
        | { range: TimeRange; status: "success"; data: ConsumptionPoint[] }
        | { range: TimeRange; status: "error"; message: string }
        | null
    >(null);

    useEffect(() => {
        let isCurrent = true;

        getDashboardSummary()
            .then((response) => {
                if (isCurrent) setSummaryState({ status: "success", data: response.data });
            })
            .catch(() => {
                if (isCurrent) {
                    setSummaryState({
                        status: "error",
                        message: "We couldn’t load your account summary. Please try again later.",
                    });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, []);

    useEffect(() => {
        let isCurrent = true;

        getConsumption(range)
            .then((response) => {
                if (isCurrent) setChartState({ range, status: "success", data: response.data });
            })
            .catch(() => {
                if (isCurrent) {
                    setChartState({ range, status: "error", message: "Consumption data could not be loaded." });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, [range]);

    const summary = summaryState.status === "success" ? summaryState.data : null;
    const isSummaryLoading = summaryState.status === "loading";
    const summaryError = summaryState.status === "error" ? summaryState.message : "";
    const currentChartState = chartState?.range === range ? chartState : null;
    const isChartLoading = currentChartState === null;
    const chartData = currentChartState?.status === "success" ? currentChartState.data : [];
    const chartError = currentChartState?.status === "error" ? currentChartState.message : "";
    const greetingName = summary?.userName ?? t("there");

    return (
        <div className="end-user-dashboard">
            <section className="dashboard-welcome" aria-label={t("Account overview")}>
                <div className="dashboard-welcome__main">
                    <PageHeader
                        title={t("Welcome back, {name}", { name: greetingName })}
                        description={t("Here’s your electricity overview for {date}.", { date: formatToday(locale) })}
                    />
                    <div className="dashboard-welcome__zone">
                        <span className="dashboard-welcome__zone-icon"><Zap size={16} /></span>
                        <span>{summary?.zoneName ?? t("Your zone")}</span>
                    </div>
                </div>
                <div className="dashboard-welcome__sync">
                    <div className="dashboard-welcome__sync-item">
                        <span className="dashboard-welcome__sync-label"><CalendarDays size={15} /> {t("Last synced")}</span>
                        <strong>{formatTimestamp(summary?.lastSynced, locale)}</strong>
                    </div>
                    <div className="dashboard-welcome__sync-item">
                        <span className="dashboard-welcome__sync-label"><Gauge size={15} /> {t("Data source")}</span>
                        <strong>{summary?.meterNumber ?? "—"}</strong>
                    </div>
                </div>
            </section>

            {summaryError ? (
                <div className="dashboard-error" role="alert">{summaryError}</div>
            ) : null}

            <section className="dashboard-stat-grid" aria-label={t("Account summary")}>
                <StatCard
                    label="Current consumption"
                    value={<>{summary?.currentConsumptionKwh.toFixed(1) ?? "—"}<span className="dashboard-stat-unit"> kWh</span></>}
                    hint="Today so far"
                    icon={<Zap size={20} />}
                    loading={isSummaryLoading}
                    align="left"
                />
                <StatCard
                    label="This month’s bill"
                    value={summary ? currencyFormatter.format(summary.currentMonthBill) : "—"}
                    hint={summary ? t("Due {date}", { date: formatDate(summary.billDueDate, locale) }) : "Billing period"}
                    icon={<ReceiptText size={20} />}
                    loading={isSummaryLoading}
                    align="left"
                />
                <StatCard
                    label="Outstanding balance"
                    value={summary ? currencyFormatter.format(summary.outstandingBalance) : "—"}
                    hint="Across unpaid bills"
                    icon={<CreditCard size={20} />}
                    loading={isSummaryLoading}
                    align="left"
                />
                <StatCard
                    label="Last payment"
                    value={summary ? currencyFormatter.format(summary.lastPaymentAmount) : "—"}
                    hint={summary ? t("Paid {date}", { date: formatDate(summary.lastPaymentDate, locale) }) : "Most recent payment"}
                    icon={<ArrowDownToLine size={20} />}
                    loading={isSummaryLoading}
                    align="left"
                />
            </section>

            <ChartCard
                title="Consumption overview"
                subtitle="Track your electricity use over time"
                range={{ value: range, onChange: setRange }}
                loading={isChartLoading}
                error={chartError || null}
                isEmpty={!isChartLoading && !chartError && chartData.length === 0}
                emptyMessage="No consumption data is available for this period."
                height={320}
            >
                <LineChartView
                    data={chartData}
                    xKey="label"
                    series={[{ dataKey: "current", name: t("This period"), color: "var(--chart-1)" }]}
                    height={320}
                    unit="kWh"
                />
            </ChartCard>

            <section className="dashboard-actions" aria-labelledby="dashboard-actions-title">
                <div className="dashboard-actions__header">
                    <div>
                        <h2 id="dashboard-actions-title">{t("Quick actions")}</h2>
                        <p>{t("Shortcuts to the things you do most.")}</p>
                    </div>
                </div>
                <div className="dashboard-actions__grid">
                    <Button className="dashboard-action" variant="outline" onClick={() => navigate("/user/bills")}>
                        <CreditCard size={19} />
                        <span><strong>{t("Pay bill")}</strong><small>{t("Review your amount due")}</small></span>
                        <ArrowUpRight className="dashboard-action__arrow" size={17} />
                    </Button>
                    <Button className="dashboard-action" variant="outline" onClick={() => navigate("/user/bills")}>
                        <ReceiptText size={19} />
                        <span><strong>{t("View bill history")}</strong><small>{t("See previous bills")}</small></span>
                        <ArrowUpRight className="dashboard-action__arrow" size={17} />
                    </Button>
                    <Button className="dashboard-action" variant="outline" onClick={() => navigate("/user/meter-data")}>
                        <Gauge size={19} />
                        <span><strong>{t("View detailed usage")}</strong><small>{t("Explore meter readings")}</small></span>
                        <ArrowUpRight className="dashboard-action__arrow" size={17} />
                    </Button>
                    <Button className="dashboard-action" variant="outline" onClick={() => navigate("/user/alerts")}>
                        <Bell size={19} />
                        <span><strong>{t("Manage notifications")}</strong><small>{t("Review your alerts")}</small></span>
                        <ArrowUpRight className="dashboard-action__arrow" size={17} />
                    </Button>
                </div>
            </section>

        </div>
    );
}

export default Dashboard;
