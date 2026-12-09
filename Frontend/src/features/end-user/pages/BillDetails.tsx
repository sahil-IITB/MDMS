import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { downloadTextPdf } from "../../../shared/utils/downloadTextPdf";
import { useEffect, useState, type FormEvent } from "react";
import axios from "axios";
import { ArrowLeft, Download, Printer, ReceiptText } from "lucide-react";
import { useNavigate, useParams } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import { notificationsChangedEvent } from "../services/notificationService";
import Loader from "../../../shared/components/Loader/Loader";
import { getBillById, getBillDays, payUserBill } from "../services/billsService";
import type { Bill, BillDay } from "../types/bill";
import "./BillDetails.css";

function formatBillMonth(month: string, locale = "en-IN") {
    return new Intl.DateTimeFormat(locale, {
        month: "long",
        year: "numeric",
    }).format(new Date(`${month}-01T00:00:00`));
}

function formatDate(value: string, locale = "en-IN") {
    return new Intl.DateTimeFormat(locale, {
        day: "numeric",
        month: "short",
        year: "numeric",
    }).format(new Date(`${value}T00:00:00`));
}

function downloadBillPdf(bill: Bill, days: BillDay[]) {
    const rowsPerPage = 24;
    const rowPages = Array.from({ length: Math.max(1, Math.ceil(days.length / rowsPerPage)) }, (_, index) => days.slice(index * rowsPerPage, (index + 1) * rowsPerPage));
    const pages = rowPages.map((pageDays) => [
        "MDMS - Electricity Bill",
        `Billing period: ${formatBillMonth(bill.month)}`,
        `Bill ID: ${bill.id}`,
        `Total amount: INR ${bill.amount.toFixed(2)}`,
        `Due date: ${formatDate(bill.dueDate)}`,
        `Payment status: ${bill.status}`,
        "",
        "Date                 Meter reading     Consumption       Cost",
        ...pageDays.map((day) => `${formatDate(day.date).padEnd(20)} ${day.reading.toFixed(2).padStart(13)} ${day.consumption.toFixed(2).padStart(14)} INR ${day.cost.toFixed(2)}`),
    ]);
    downloadTextPdf(`${bill.id}.pdf`, pages);
}

type BillDetailsState =
    | { billId: string; status: "success"; bill: Bill; days: BillDay[] }
    | { billId: string; status: "error"; message: string }
    | null;

interface ApiProblem {
    title?: string;
    detail?: string;
}

function BillDetails() {
    const { locale, t } = useAppLanguage();
    const currencyFormatter = new Intl.NumberFormat(locale, {
        style: "currency",
        currency: "INR",
        maximumFractionDigits: 2,
    });

    const readingFormatter = new Intl.NumberFormat(locale, {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
    });

    const { billId } = useParams<{ billId: string }>();
    const navigate = useNavigate();
    const [detailsState, setDetailsState] = useState<BillDetailsState>(null);
    const [simulateFailure, setSimulateFailure] = useState(false);
    const [paymentMethod, setPaymentMethod] = useState("UPI");
    const [confirmPayment, setConfirmPayment] = useState(false);
    const [paymentLoading, setPaymentLoading] = useState(false);
    const [paymentMessage, setPaymentMessage] = useState("");
    const [receipt, setReceipt] = useState("");
    const [paymentError, setPaymentError] = useState(false);

    useEffect(() => {
        if (!billId) return;

        let isCurrent = true;
        Promise.all([getBillById(billId), getBillDays(billId)])
            .then(([billResponse, daysResponse]) => {
                if (isCurrent) {
                    setDetailsState({
                        billId,
                        status: "success",
                        bill: billResponse.data,
                        days: daysResponse.data,
                    });
                }
            })
            .catch(() => {
                if (isCurrent) {
                    setDetailsState({
                        billId,
                        status: "error",
                        message: "We couldn’t load this bill. It may no longer be available.",
                    });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, [billId]);

    const currentDetails = detailsState?.billId === billId ? detailsState : null;
    const loading = currentDetails === null;
    const bill = currentDetails?.status === "success" ? currentDetails.bill : null;
    const days = currentDetails?.status === "success" ? currentDetails.days : [];
    const error = currentDetails?.status === "error" ? currentDetails.message : "";

    const reviewPayment = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setConfirmPayment(true);
    };

    const submitPayment = async () => {
        if (!bill || bill.status === "Paid" || paymentLoading) return;

        setConfirmPayment(false);

        setPaymentLoading(true);
        setPaymentMessage("");
        setReceipt("");
        setPaymentError(false);
        try {
            const response = await payUserBill(bill.id, paymentMethod, simulateFailure);
            if (response.data.status === "Successful") {
                setDetailsState((current) =>
                    current?.status === "success" && current.bill.id === bill.id
                        ? { ...current, bill: { ...current.bill, status: "Paid" } }
                        : current,
                );
                window.dispatchEvent(new Event(notificationsChangedEvent));
                setReceipt(response.data.transactionId ?? "");
                setPaymentMessage("Payment received. Receipt: {receipt}");
            } else {
                setPaymentError(true);
                setPaymentMessage(response.data.failureReason ?? "Payment failed. You can try again.");
            }
        } catch (requestError) {
            setPaymentError(true);
            setPaymentMessage(
                axios.isAxiosError<ApiProblem>(requestError)
                    ? requestError.response?.data?.detail ??
                        requestError.response?.data?.title ??
                        "Payment could not be completed. Please try again."
                    : requestError instanceof Error
                        ? requestError.message
                        : "Payment could not be completed. Please try again.",
            );
        } finally {
            setPaymentLoading(false);
        }
    };

    const columns: DataTableColumn<BillDay>[] = [
        {
            key: "date",
            header: "Date",
            accessor: "date",
            sortable: true,
            render: (day) => formatDate(day.date, locale),
        },
        {
            key: "reading",
            header: "Meter reading",
            accessor: "reading",
            align: "right",
            sortable: true,
            render: (day) => `${readingFormatter.format(day.reading)} kWh`,
        },
        {
            key: "consumption",
            header: "Consumption",
            accessor: "consumption",
            align: "right",
            sortable: true,
            render: (day) => `${readingFormatter.format(day.consumption)} kWh`,
        },
        {
            key: "cost",
            header: "Cost",
            accessor: "cost",
            align: "right",
            sortable: true,
            render: (day) => currencyFormatter.format(day.cost),
        },
    ];

    return (
        <div className="bill-details-page">
            <PageHeader
                title="Bill details"
                description={bill ? t("Daily usage and charges for {month}.", { month: formatBillMonth(bill.month, locale) }) : "View the daily readings and charges for this bill."}
                actions={(
                    <Button variant="outline" onClick={() => navigate("/user/bills")}>
                        <ArrowLeft size={16} /> {t("Back to bills")}
                    </Button>
                )}
            />

            {loading ? (
                <div className="bill-details-loading"><Loader size="lg" /></div>
            ) : error ? (
                <EmptyState
                    title="Bill unavailable"
                    description={error}
                    icon={<ReceiptText size={28} />}
                    action={(
                        <Button variant="outline" onClick={() => navigate("/user/bills")}>
                            Back to bills
                        </Button>
                    )}
                />
            ) : bill ? (
                <>
                    <section className="bill-summary" aria-label={t("Bill summary")}>
                        <div className="bill-summary__heading">
                            <span className="bill-summary__icon"><ReceiptText size={20} /></span>
                            <div>
                                <p>{t("Billing month")}</p>
                                <h2>{formatBillMonth(bill.month, locale)}</h2>
                                {bill.meterNumber && <p>{bill.meterNumber} · {readingFormatter.format(bill.consumptionKwh ?? 0)} kWh</p>}
                            </div>
                        </div>
                        <div className="bill-summary__amount">
                            <span>{t("Total amount")}</span>
                            <strong>{currencyFormatter.format(bill.amount)}</strong>
                        </div>
                        <div className="bill-summary__due">
                            <span>{t("Due date")}</span>
                            <strong>{formatDate(bill.dueDate, locale)}</strong>
                        </div>
                        <div className="bill-summary__status">
                            <span>{t("Payment status")}</span>
                            <StatusBadge status={bill.status} />
                        </div>
                    </section>

                    <section className="bill-readings" aria-label={t("Daily bill readings")}>
                        <div className="bill-readings__header">
                            <div>
                                <h2>{t("Daily readings & charges")}</h2>
                                <p>{t("{count} daily readings for this billing period", { count: days.length })}</p>
                            </div>
                            <div className="bill-details-actions">
                                <Button type="button" variant="outline" onClick={() => downloadBillPdf(bill, days)}>
                                    <Download size={16} /> {t("Download PDF")}
                                </Button>
                                <Button type="button" variant="outline" onClick={() => window.print()}>
                                    <Printer size={16} /> {t("Print")}
                                </Button>
                            </div>
                        </div>

                        {bill.status !== "Paid" ? (
                            <form className="bill-payment-form" onSubmit={reviewPayment}>
                                <label>
                                    {t("Payment method")}
                                    <select
                                        value={paymentMethod}
                                        onChange={(event) => setPaymentMethod(event.target.value)}
                                        disabled={paymentLoading}
                                    >
                                        <option value="UPI">UPI</option>
                                        <option value="Card">{t("Card")}</option>
                                        <option value="Net banking">{t("Net banking")}</option>
                                    </select>
                                </label>
                                <label>
                                    {t("Simulated outcome")}
                                    <select value={simulateFailure ? "failure" : "success"}
                                        onChange={event => setSimulateFailure(event.target.value === "failure")}
                                        disabled={paymentLoading}>
                                        <option value="success">{t("Success")}</option>
                                        <option value="failure">{t("Failure")}</option>
                                    </select>
                                </label>
                                <Button type="submit" disabled={paymentLoading}>
                                    {paymentLoading ? t("Processing…") : t("Pay {amount}", { amount: currencyFormatter.format(bill.amount) })}
                                </Button>
                            </form>
                        ) : null}
                        <ConfirmDialog
                            isOpen={confirmPayment && bill.status !== "Paid"}
                            title="Confirm payment"
                            message={t("Pay {amount} using {method}?", { amount: currencyFormatter.format(bill.amount), method: t(paymentMethod) })}
                            onCancel={() => setConfirmPayment(false)}
                            onConfirm={() => void submitPayment()}
                            confirmText="Confirm payment"
                        />
                        {paymentMessage ? (
                            <p className={`bill-payment-message${paymentError ? " bill-payment-message--error" : ""}`} role={paymentError ? "alert" : "status"}>
                                {t(paymentMessage, { receipt })}
                            </p>
                        ) : null}

                        {days.length > 0 ? (
                            <DataTable
                                columns={columns}
                                data={days}
                                rowKey="id"
                                caption={t("{month} daily readings", { month: formatBillMonth(bill.month, locale) })}
                            />
                        ) : (
                            <EmptyState
                                title="No daily readings available"
                                description="Daily meter readings for this bill have not been added yet."
                                icon={<ReceiptText size={28} />}
                            />
                        )}
                    </section>
                </>
            ) : null}
        </div>
    );
}

export default BillDetails;
