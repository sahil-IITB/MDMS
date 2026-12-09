import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useEndUserTableUrl } from "../services/useEndUserTableUrl";
import { useEffect, useState } from "react";
import { ArrowUpRight, CalendarDays, ReceiptText } from "lucide-react";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader";
import Pagination from "../../../shared/components/Pagination/Pagination";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import { getUserBills } from "../services/billsService";
import type { Bill, BillStatus, BillsQuery, Payment } from "../types/bill";
import { getUserPayments } from "../services/billsService";
import "./BillsPayments.css";

function formatBillMonth(month: string, locale = "en-IN") {
    return new Intl.DateTimeFormat(locale, {
        month: "long",
        year: "numeric",
    }).format(new Date(`${month}-01T00:00:00`));
}

function formatDate(date: string, locale = "en-IN") {
    return new Intl.DateTimeFormat(locale, {
        day: "numeric",
        month: "short",
        year: "numeric",
    }).format(new Date(`${date}T00:00:00`));
}

function BillsPayments() {
    const { locale, t } = useAppLanguage();
    const currencyFormatter = new Intl.NumberFormat(locale, {
        style: "currency",
        currency: "INR",
        maximumFractionDigits: 2,
    });

    const navigate = useNavigate();
    const table = useEndUserTableUrl("month");
    const { page, setPage, sort, descending } = table;
    const statusParam = table.params.get("status");
    const status: BillStatus | "" = statusParam === "Paid" || statusParam === "Pending" || statusParam === "Overdue" ? statusParam : "";
    const search = table.params.get("search") ?? "";
    const [requestState, setRequestState] = useState<
        | { queryKey: string; state: "success"; bills: Bill[]; totalPages: number; totalItems: number }
        | { queryKey: string; state: "error"; message: string }
        | null
    >(null);
    const [payments, setPayments] = useState<Payment[]>([]);
    const [paymentsLoading, setPaymentsLoading] = useState(true);
    const [paymentsError, setPaymentsError] = useState("");

    const queryKey = JSON.stringify({ page, status, search, sort, descending });

    useEffect(() => {
        let isCurrent = true;
        const query = JSON.parse(queryKey) as BillsQuery;

        getUserBills(query)
            .then((response) => {
                if (!isCurrent) return;
                setRequestState({
                    queryKey,
                    state: "success",
                    bills: response.data.data,
                    totalPages: response.data.pages,
                    totalItems: response.data.items,
                });
            })
            .catch(() => {
                if (isCurrent) {
                    setRequestState({
                        queryKey,
                        state: "error",
                        message: "We couldn’t load your bills. Check your connection and try again.",
                    });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, [queryKey]);

    useEffect(() => {
        let isCurrent = true;
        getUserPayments()
            .then((response) => {
                if (isCurrent) setPayments(response.data.data);
            })
            .catch(() => {
                if (isCurrent) setPaymentsError("Payment history could not be loaded. Check your connection and try again.");
            })
            .finally(() => {
                if (isCurrent) setPaymentsLoading(false);
            });

        return () => {
            isCurrent = false;
        };
    }, []);

    const currentRequest = requestState?.queryKey === queryKey ? requestState : null;
    const isLoading = currentRequest === null;
    const bills = currentRequest?.state === "success" ? currentRequest.bills : [];
    const totalPages = currentRequest?.state === "success" ? currentRequest.totalPages : 0;
    const totalItems = currentRequest?.state === "success" ? currentRequest.totalItems : 0;
    const error = currentRequest?.state === "error" ? currentRequest.message : "";

    const columns: DataTableColumn<Bill>[] = [
        { key: "meterNumber", header: "Meter", render: bill => bill.meterNumber ?? "—" },
        { key: "consumptionKwh", header: "Consumption (kWh)", render: bill => bill.consumptionKwh?.toLocaleString(locale) ?? "—" },
        {
            key: "month",
            header: "Billing month",
            accessor: "month",
            sortable: true,
            render: (bill) => <span className="bill-month">{formatBillMonth(bill.month, locale)}</span>,
        },
        {
            key: "amount",
            header: "Amount",
            accessor: "amount",
            sortable: true,
            render: (bill) => <span className="bill-amount">{currencyFormatter.format(bill.amount)}</span>,
        },
        {
            key: "dueDate",
            header: "Due date",
            accessor: "dueDate",
            sortable: true,
            render: (bill) => formatDate(bill.dueDate, locale),
        },
        {
            key: "status",
            header: "Status",
            accessor: "status",
            sortable: true,
            render: (bill) => <StatusBadge status={bill.status} />,
        },
        {
            key: "action",
            header: "Action",
            align: "right",
            render: (bill) => (
                <Button
                    type="button"
                    variant={bill.status === "Paid" ? "secondary" : "outline"}
                    size="sm"
                    className="bill-action-button"
                    onClick={() => navigate(`/user/bills/${bill.id}`)}
                >
                    {t("View")}
                    <ArrowUpRight size={14} aria-hidden="true" />
                </Button>
            ),
        },
    ];

    const paymentColumns: DataTableColumn<Payment>[] = [
        {
            key: "paymentDate",
            header: "Payment date",
            accessor: "paymentDate",
            sortable: true,
            render: (payment) => new Intl.DateTimeFormat(locale, { day: "numeric", month: "short", year: "numeric" }).format(new Date(payment.paymentDate)),
        },
        {
            key: "billMonthLabel",
            header: "Bill",
            accessor: "billMonthLabel",
            sortable: true,
            render: (payment) => payment.billingMonth
                ? formatBillMonth(payment.billingMonth.slice(0, 7), locale)
                : payment.billMonthLabel,
        },
        { key: "amount", header: "Amount", accessor: "amount", sortable: true, render: (payment) => currencyFormatter.format(payment.amount) },
        { key: "method", header: "Method", accessor: "method", render: (payment) => t(payment.method) },
        { key: "transactionId", header: "Transaction ID", accessor: "transactionId" },
        { key: "status", header: "Status", render: (payment) => <StatusBadge status={payment.status} variant={payment.status === "Successful" ? "success" : "danger"} /> },
    ];

    const updateSearch = (value: string) => {
        table.filter("search", value);
    };

    const updateStatus = (value: string) => {
        table.filter("status", value);
    };

    return (
        <div className="bills-page">
            <PageHeader
                title="My bills"
                description="Review your monthly electricity bills and payment status."
                actions={(
                    <div className="bills-page__total" aria-live="polite">
                        <ReceiptText size={17} />
                        <span>{isLoading ? t("Loading bills") : t("{count} bills", { count: totalItems })}</span>
                    </div>
                )}
            />

            <section className="bills-panel" aria-label={t("Bill history")}>
                <div className="bills-panel__toolbar">
                    <div className="bills-panel__intro">
                        <h2>{t("Bill history")}</h2>
                        <p>{t("Latest bills appear first.")}</p>
                    </div>
                    <SearchFilter
                        className="bills-panel__filters"
                        searchValue={search}
                        onSearchChange={updateSearch}
                        placeholder="Search billing month"
                        filters={[
                            {
                                name: "status",
                                label: "Status",
                                value: status,
                                onChange: updateStatus,
                                options: [
                                    { label: "Paid", value: "Paid" },
                                    { label: "Pending", value: "Pending" },
                                    { label: "Overdue", value: "Overdue" },
                                ],
                                allLabel: "All statuses",
                            },
                        ]}
                    />
                </div>

                {error ? (
                    <div className="bills-page__error" role="alert">{t(error)}</div>
                ) : currentRequest?.state === "success" && bills.length === 0 ? (
                    <EmptyState
                        className="bills-page__empty"
                        title="No bills found"
                        description="Try changing your search or status filter. Your bill history will appear here."
                        icon={<CalendarDays size={28} />}
                    />
                ) : (
                    <DataTable
                        columns={columns}
                        serverSort={table.serverSort}
                        data={bills}
                        rowKey="id"
                        caption="Monthly bill history"
                        loading={isLoading}
                        loadingMessage="Loading your bills…"
                    />
                )}

                <div className="bills-panel__footer">
                    <p>{t("All bills are generated on the 1st of every month.")}</p>
                    {totalItems > 0 ? (
                        <Pagination currentPage={page} totalPages={totalPages} onPageChange={setPage} />
                    ) : null}
                </div>
            </section>

            <section className="bills-panel" aria-label={t("Payment history")}>
                <div className="bills-panel__toolbar">
                    <div className="bills-panel__intro">
                        <h2>{t("Payment history")}</h2>
                        <p>Payments recorded for your bills.</p>
                    </div>
                </div>
                {paymentsError ? (
                    <div className="bills-page__error" role="alert">{t(paymentsError)}</div>
                ) : payments.length === 0 && !paymentsLoading ? (
                    <EmptyState
                        className="bills-page__empty"
                        title="No payments found"
                        description="Completed bill payments will appear here."
                        icon={<ReceiptText size={28} />}
                    />
                ) : (
                    <DataTable
                        columns={paymentColumns}
                        data={payments}
                        rowKey="id"
                        caption="Payment history"
                        loading={paymentsLoading}
                        loadingMessage="Loading your payments…"
                    />
                )}
            </section>
        </div>
    );
}

export default BillsPayments;
