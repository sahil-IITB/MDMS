import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useMemo, useState } from "react";
import Button from "../../../shared/components/Button/Button";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { DonutChartView } from "../../../shared/components/charts";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { UsersTable } from "../components/UsersTable";
import { SelectField } from "../components/formFields";
import "./UserRoleManagementPage.css";
import { getUserStatusByYear } from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";

type UserTab = "admins" | "consumers";

export default function UserRoleManagementPage() {
    const { t } = useAppLanguage();
    const [tab, setTab] = useState<UserTab>("admins");
    const [year, setYear] = useState<string | null>(null);
    const statuses = useAsync(getUserStatusByYear, []);
    const years = useMemo(
        () => (statuses.data ?? []).map((row) => String(row.year)),
        [statuses.data],
    );
    const selectedYear = year ?? years[years.length - 1] ?? "";
    const row = (statuses.data ?? []).find(
        (status) => String(status.year) === selectedYear,
    );

    return (
        <div className="ent-page">
            <PageHeader
                title="User & role management"
                description="View administrators and consumers across all zones. Users are added at zone level."
            />

            <ChartCard
                title="Active vs deactivated users"
                height={260}
                loading={statuses.loading && !statuses.data}
                error={statuses.error}
                isEmpty={!row}
                actions={
                    <div className="ent-filters">
                        <SelectField
                            label="Year"
                            value={selectedYear}
                            onChange={setYear}
                            options={years.map((item) => ({
                                value: item,
                                label: item,
                            }))}
                        />
                        {statuses.error ? (
                            <Button
                                variant="secondary"
                                onClick={statuses.reload}
                            >
                                Retry
                            </Button>
                        ) : null}
                    </div>
                }
            >
                <DonutChartView
                    height={260}
                    centerLabel="Users"
                    data={[
                        {
                            name: "Active",
                            value: row?.active ?? 0,
                            color: "var(--chart-success)",
                        },
                        {
                            name: "Deactivated",
                            value: row?.deactivated ?? 0,
                            color: "var(--chart-danger)",
                        },
                    ]}
                />
            </ChartCard>

            <div className="ent-tabs" role="group" aria-label={t("User category")}>
                <button
                    type="button"
                    aria-pressed={tab === "admins"}
                    onClick={() => setTab("admins")}
                >
                    Admins
                </button>
                <button
                    type="button"
                    aria-pressed={tab === "consumers"}
                    onClick={() => setTab("consumers")}
                >
                    Consumers
                </button>
            </div>
            <UsersTable key={tab} scope={tab} />
        </div>
    );
}
