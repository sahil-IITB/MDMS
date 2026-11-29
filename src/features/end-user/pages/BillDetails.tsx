import { useEffect, useState } from "react";
import { ArrowLeft, Download, Printer, ReceiptText } from "lucide-react";
import { useNavigate, useParams } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import Loader from "../../../shared/components/Loader/Loader";
import ConfirmDialog from "../../../shared/components/ConfirmDialog/ConfirmDialog";
import { payBill } from "../services/billsService";
import { getBillById, getBillDays } from "../services/billsService";
import type { Bill, BillDay } from "../types/bill";
import "./BillDetails.css";

const CURRENCY_FORMATTER = new Intl.NumberFormat("en-IN", {
    style: "currency",
    currency: "INR",
    maximumFractionDigits: 2,
});

const READING_FORMATTER = new Intl.NumberFormat("en-IN", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
});

function formatBillMonth(month: string) {
    return new Intl.DateTimeFormat("en-IN", {
        month: "long",
        year: "numeric",
    }).format(new Date(`${month}-01T00:00:00`));
}

function formatDate(value: string) {
    return new Intl.DateTimeFormat("en-IN", {
        day: "numeric",
        month: "short",
        year: "numeric",
    }).format(new Date(`${value}T00:00:00`));
}

function downloadBillPdf(bill: Bill, days: BillDay[]) {
    const printable = (value: string | number) => String(value)
        .normalize("NFKD")
        .replace(/[^\x20-\x7E]/g, "")
        .replace(/\\/g, "\\\\")
        .replace(/\(/g, "\\(")
        .replace(/\)/g, "\\)");
    const rowsPerPage = 24;
    const rowPages = Array.from({ length: Math.max(1, Math.ceil(days.length / rowsPerPage)) }, (_, index) => days.slice(index * rowsPerPage, (index + 1) * rowsPerPage));
    const objects: string[] = [];
    const pageIds = rowPages.map((_, index) => 3 + index * 2);
    const fontId = 3 + rowPages.length * 2;
    objects[1] = "<< /Type /Catalog /Pages 2 0 R >>";
    objects[2] = `<< /Type /Pages /Kids [${pageIds.map((id) => `${id} 0 R`).join(" ")}] /Count ${pageIds.length} >>`;

    rowPages.forEach((pageDays, pageIndex) => {
        const pageId = pageIds[pageIndex];
        const contentId = pageId + 1;
        const lines = [
            "MDMS - Electricity Bill",
            `Billing period: ${formatBillMonth(bill.month)}`,
            `Bill ID: ${bill.id}`,
            `Total amount: INR ${bill.amount.toFixed(2)}`,
            `Due date: ${formatDate(bill.dueDate)}`,
            `Payment status: ${bill.status}`,
            "",
            "Date                 Meter reading     Consumption       Cost",
            ...pageDays.map((day) => `${formatDate(day.date).padEnd(20)} ${day.reading.toFixed(2).padStart(13)} ${day.consumption.toFixed(2).padStart(14)} INR ${day.cost.toFixed(2)}`),
        ];
        const content = lines.map((line, index) => `BT /F1 10 Tf 42 ${790 - index * 23} Td (${printable(line)}) Tj ET`).join("\n");
        objects[pageId] = `<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Resources << /Font << /F1 ${fontId} 0 R >> >> /Contents ${contentId} 0 R >>`;
        objects[contentId] = `<< /Length ${content.length} >>\nstream\n${content}\nendstream`;
    });
    objects[fontId] = "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>";

    let pdf = "%PDF-1.4\n";
    const offsets = [0];
    for (let id = 1; id < objects.length; id += 1) {
        offsets[id] = pdf.length;
        pdf += `${id} 0 obj\n${objects[id]}\nendobj\n`;
    }
    const xrefOffset = pdf.length;
    pdf += `xref\n0 ${objects.length}\n0000000000 65535 f \n`;
    for (let id = 1; id < objects.length; id += 1) {
        pdf += `${String(offsets[id]).padStart(10, "0")} 00000 n \n`;
    }
    pdf += `trailer\n<< /Size ${objects.length} /Root 1 0 R >>\nstartxref\n${xrefOffset}\n%%EOF`;

    const url = URL.createObjectURL(new Blob([pdf], { type: "application/pdf" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = `${bill.id}.pdf`;
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}

type BillDetailsState =
    | { billId: string; status: "success"; bill: Bill; days: BillDay[] }
    | { billId: string; status: "error"; message: string }
    | null;

function BillDetails() {
    const { billId } = useParams<{ billId: string }>();
    const navigate = useNavigate();
    const [detailsState, setDetailsState] = useState<BillDetailsState>(null);
    const [paymentDialogOpen, setPaymentDialogOpen] = useState(false);
    const [paymentPending, setPaymentPending] = useState(false);
    const [paymentMessage, setPaymentMessage] = useState("");
    const [paymentError, setPaymentError] = useState("");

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

    const confirmDemoPayment = async () => {
        if (!bill) return;

        setPaymentConfirmationOpen(false);
        setPaymentInProgress(true);
        setPaymentMessage(null);
        try {
            const updatedBill = await simulateBillPayment(bill.id);
            setDetailsState({
                billId: bill.id,
                status: "success",
                bill: updatedBill,
                days,
            });
            setPaymentMessage({
                status: "success",
                text: "Demo payment recorded. No real payment was charged.",
            });
        } catch (paymentError) {
            setPaymentMessage({
                status: "error",
                text:
                    paymentError instanceof Error &&
                    paymentError.message.includes("could not be restored")
                        ? paymentError.message
                        : "Demo payment could not be recorded. No real payment was charged. Please try again.",
            });
        } finally {
            setPaymentInProgress(false);
        }
    };

    const columns: DataTableColumn<BillDay>[] = [
        {
            key: "date",
            header: "Date",
            accessor: "date",
            sortable: true,
            render: (day) => formatDate(day.date),
        },
        {
            key: "reading",
            header: "Meter reading",
            accessor: "reading",
            align: "right",
            sortable: true,
            render: (day) => `${READING_FORMATTER.format(day.reading)} kWh`,
        },
        {
            key: "consumption",
            header: "Consumption",
            accessor: "consumption",
            align: "right",
            sortable: true,
            render: (day) => `${READING_FORMATTER.format(day.consumption)} kWh`,
        },
        {
            key: "cost",
            header: "Cost",
            accessor: "cost",
            align: "right",
            sortable: true,
            render: (day) => CURRENCY_FORMATTER.format(day.cost),
        },
    ];

    const completePayment = async () => {
        if (!bill || bill.status === "Paid" || paymentPending) return;
        setPaymentPending(true);
        setPaymentError("");
        try {
            const paidBill = await payBill(bill);
            setDetailsState((current) => current?.status === "success" && current.billId === bill.id
                ? { ...current, bill: paidBill }
                : current);
            setPaymentDialogOpen(false);
            setPaymentMessage("Payment recorded successfully using UPI.");
        } catch {
            setPaymentError("Payment could not be recorded. Please try again.");
        } finally {
            setPaymentPending(false);
        }
    };

    return (
        <div className="bill-details-page">
            <PageHeader
                title="Bill details"
                description={bill ? `Daily usage and charges for ${formatBillMonth(bill.month)}.` : "View the daily readings and charges for this bill."}
                actions={(
                    <Button variant="outline" onClick={() => navigate("/user/bills")}>
                        <ArrowLeft size={16} /> Back to bills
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
                    <section className="bill-summary" aria-label="Bill summary">
                        <div className="bill-summary__heading">
                            <span className="bill-summary__icon"><ReceiptText size={20} /></span>
                            <div>
                                <p>Billing month</p>
                                <h2>{formatBillMonth(bill.month)}</h2>
                            </div>
                        </div>
                        <div className="bill-summary__amount">
                            <span>Total amount</span>
                            <strong>{CURRENCY_FORMATTER.format(bill.amount)}</strong>
                        </div>
                        <div className="bill-summary__due">
                            <span>Due date</span>
                            <strong>{formatDate(bill.dueDate)}</strong>
                        </div>
                        <div className="bill-summary__status">
                            <span>Payment status</span>
                            <StatusBadge status={bill.status} />
                        </div>
                    </section>

                    <section className="bill-readings" aria-label="Daily bill readings">
                        <div className="bill-readings__header">
                            <div>
                                <h2>Daily readings & charges</h2>
                                <p>{days.length} daily readings for this billing period</p>
                            </div>
                            <div className="bill-details-actions">
                                <Button type="button" variant="outline" onClick={() => downloadBillPdf(bill, days)}>
                                    <Download size={16} /> Download PDF
                                </Button>
                                <Button type="button" variant="outline" onClick={() => window.print()}>
                                    <Printer size={16} /> Print
                                </Button>
                                <Button type="button" disabled={bill.status === "Paid" || paymentPending} onClick={() => { setPaymentMessage(""); setPaymentError(""); setPaymentDialogOpen(true); }}>
                                    {bill.status === "Paid" ? "Paid" : paymentPending ? "Processing…" : "Pay now"}
                                </Button>
                            </div>
                        </div>

                        {paymentMessage && <p className="bill-payment-message" role="status">{paymentMessage}</p>}
                        {paymentError && <p className="bill-payment-error" role="alert">{paymentError}</p>}

                        {days.length > 0 ? (
                            <DataTable
                                columns={columns}
                                data={days}
                                rowKey="id"
                                caption={`${formatBillMonth(bill.month)} daily readings`}
                            />
                        ) : (
                            <EmptyState
                                title="No daily readings available"
                                description="Daily meter readings for this bill have not been added yet."
                                icon={<ReceiptText size={28} />}
                            />
                        )}
                    </section>
                    <ConfirmDialog
                        isOpen={paymentDialogOpen}
                        title="Confirm bill payment"
                        message={`Record a UPI payment of ${CURRENCY_FORMATTER.format(bill.amount)} for ${formatBillMonth(bill.month)}?`}
                        confirmText={paymentPending ? "Processing…" : "Confirm payment"}
                        onConfirm={() => { void completePayment(); }}
                        onCancel={() => { if (!paymentPending) setPaymentDialogOpen(false); }}
                    />
                </>
            ) : null}
            <ConfirmDialog
                isOpen={paymentConfirmationOpen}
                title="Confirm demo payment"
                message={`Mark the ${bill ? formatBillMonth(bill.month) : ""} bill as paid? This is a local demo; no money will be charged.`}
                confirmText="Confirm demo payment"
                onConfirm={confirmDemoPayment}
                onCancel={() => setPaymentConfirmationOpen(false)}
            />
        </div>
    );
}

export default BillDetails;
