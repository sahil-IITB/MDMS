import { useEffect, useState } from "react";
import axios from "axios";
import backendApi from "../../services/backendApi";
import DataTable, { type DataTableColumn } from "../../shared/components/DataTable/DataTable";
import PageHeader from "../../shared/components/PageHeader";
import Pagination from "../../shared/components/Pagination/Pagination";
import StatusBadge from "../../shared/components/StatusBadge/StatusBadge";
import { useAppLanguage } from "../../shared/layout/LanguageContext";

type Alert = {
    id: string;
    meterNumber: string | null;
    consumptionKwh: number | null;
    thresholdKwh: number | null;
    period: string | null;
    createdAt: string;
    status: string;
};

export default function ConsumptionAlerts() {
    const { locale, t } = useAppLanguage();
    const [page, setPage] = useState(1);
    const [response, setResponse] = useState<{ page: number; items: Alert[]; totalPages: number }>();
    const [failedPage, setFailedPage] = useState<number>();
    useEffect(() => {
        const controller = new AbortController();
        backendApi.get<{ items: Alert[]; totalPages: number }>("/consumption-alerts", { params: { page }, signal: controller.signal })
            .then(result => {
                setFailedPage(undefined);
                setResponse({ page, ...result.data });
            })
            .catch(error => { if (!axios.isCancel(error)) setFailedPage(page); });
        return () => controller.abort();
    }, [page]);

    const date = new Intl.DateTimeFormat(locale, { dateStyle: "medium" });
    const month = new Intl.DateTimeFormat(locale, { month: "long", year: "numeric" });
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 4 });
    const columns: DataTableColumn<Alert>[] = [
        { key: "meterNumber", header: "Meter", render: alert => alert.meterNumber ?? "—" },
        { key: "period", header: "Billing period", render: alert => alert.period ? month.format(new Date(`${alert.period}T00:00:00`)) : "—" },
        { key: "consumptionKwh", header: "Consumption (kWh)", render: alert => alert.consumptionKwh === null ? "—" : number.format(alert.consumptionKwh) },
        { key: "thresholdKwh", header: "Threshold (kWh)", render: alert => alert.thresholdKwh === null ? "—" : number.format(alert.thresholdKwh) },
        { key: "createdAt", header: "Date", render: alert => date.format(new Date(alert.createdAt)) },
        { key: "status", header: "Status", render: alert => <StatusBadge status={alert.status} /> },
    ];

    return <>
        <PageHeader title="High consumption alerts" />
        {failedPage === page
            ? <p role="alert">{t("Could not load alerts")}</p>
            : <DataTable columns={columns} data={response?.items ?? []} rowKey="id" loading={response?.page !== page} />}
        <Pagination currentPage={page} totalPages={response?.totalPages ?? 0} onPageChange={setPage} />
    </>;
}
