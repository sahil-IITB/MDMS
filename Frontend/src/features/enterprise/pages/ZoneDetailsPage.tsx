import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { Link, useParams, useSearchParams } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import Loader from "../../../shared/components/Loader/Loader";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { StatCard } from "../../../shared/components/StatCard/StatCard";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { EnterpriseMetersTable } from "../components/EnterpriseMetersTable";
import { UsersTable } from "../components/UsersTable";
import { formatNumber } from "../components/format";
import { useAsync } from "../services/useEnterpriseData";
import { getZoneById, getZoneSummary } from "../services/zoneService";
import "./ZoneDetailsPage.css";

type ZoneView = "meters" | "users";

export default function ZoneDetailsPage() {
    const { locale, t } = useAppLanguage();
    const { zoneId = "" } = useParams<{ zoneId: string }>();
    const zone = useAsync(() => getZoneById(zoneId), [zoneId]);
    const summary = useAsync(() => getZoneSummary(zoneId), [zoneId]);
    const [searchParams, setSearchParams] = useSearchParams();
    const view: ZoneView = searchParams.get("view") === "users" ? "users" : "meters";
    const setView = (nextView: ZoneView) => {
        setSearchParams((previous) => {
            const next = new URLSearchParams(previous);
            next.set("view", nextView);
            return next;
        }, { replace: true });
    };

    if (zone.loading && !zone.data) return <Loader />;
    if (zone.error || !zone.data) {
        return (
            <div className="ent-page">
                <EmptyState
                    title="Zone not found"
                    description={
                        zone.error
                            ? `Could not load this zone: ${zone.error}`
                            : "No zone data was returned."
                    }
                    action={
                        <div className="ent-modal-actions">
                            {zone.error ? (
                                <Button
                                    variant="secondary"
                                    onClick={zone.reload}
                                >
                                    Retry
                                </Button>
                            ) : null}
                            <Link className="ent-btn" to="/enterprise/zones">
                                Back to zones
                            </Link>
                        </div>
                    }
                />
            </div>
        );
    }

    const zoneData = zone.data;
    const summaryData = summary.data;
    const cardsLoading = summary.loading && !summaryData;
    const summaryValue = (value: number | undefined) =>
        value === undefined ? "—" : formatNumber(value, locale);

    return (
        <div className="ent-page">
            <PageHeader
                title={zoneData.name}
                description={`${zoneData.zoneCode} | ${zoneData.location ?? "Location not provided"}`}
                actions={
                    <Link className="ent-btn" to="/enterprise/zones">
                        Back to zones
                    </Link>
                }
            />

            <section className="ent-card">
                <dl className="ent-details">
                    <dt>{t("Status")}</dt>
                    <dd>
                        <StatusBadge status={zoneData.status} />
                    </dd>
                    <dt>{t("Assigned admin")}</dt>
                    <dd>{zoneData.adminName || "—"}</dd>
                    <dt>{t("Pincode")}</dt>
                    <dd>{zoneData.pincode ?? "Not provided"}</dd>
                    <dt>{t("Description")}</dt>
                    <dd>{zoneData.description || "—"}</dd>
                </dl>
            </section>

            {summary.error ? (
                <div className="ent-error-box" role="alert">
                    <span>Could not load zone summary: {summary.error}</span>
                    <Button variant="secondary" onClick={summary.reload}>
                        Retry
                    </Button>
                </div>
            ) : null}

            <div className="ent-grid-4">
                <StatCard
                    label="Total meters"
                    value={summaryValue(summaryData?.totalMeters)}
                    loading={cardsLoading}
                />
                <StatCard
                    label="Active meters"
                    value={summaryValue(summaryData?.activeMeters)}
                    loading={cardsLoading}
                />
                <StatCard
                    label="Customers"
                    value={summaryValue(summaryData?.consumers)}
                    loading={cardsLoading}
                />
                <StatCard
                    label="Open alerts"
                    value={summaryValue(summaryData?.openAlerts)}
                    loading={cardsLoading}
                    linkLabel="Alerts"
                    linkTo="/enterprise/alerts"
                />
            </div>

            <div className="ent-tabs" role="group" aria-label={t("Zone data view")}>
                <button
                    type="button"
                    aria-pressed={view === "meters"}
                    onClick={() => setView("meters")}
                >
                    {t("Meters")}
                </button>
                <button
                    type="button"
                    aria-pressed={view === "users"}
                    onClick={() => setView("users")}
                >
                    {t("Users")}
                </button>
            </div>

            {view === "meters" ? (
                <EnterpriseMetersTable key={zoneId} zoneId={zoneId} />
            ) : (
                <UsersTable key={zoneId} scope="all" zoneId={zoneId} />
            )}
        </div>
    );
}
