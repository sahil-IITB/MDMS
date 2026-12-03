import API from "../../../services/http";
import type { Bill, BillDay, BillsQuery, PaginatedBillsResponse } from "../types/bill";
import type { DashboardSummary } from "../types/consumption";

const BILLS_PER_PAGE = 8;
const END_USER_ID = "2";

export function getUserBills({ page, status, search }: BillsQuery) {
    const params: Record<string, string | number> = {
        userId: END_USER_ID,
        _page: page,
        _per_page: BILLS_PER_PAGE,
        _sort: "-month",
    };

    if (status) params.status = status;
    if (search.trim()) params["monthLabel:contains"] = search.trim();

    return API.get<PaginatedBillsResponse>("/bills", { params });
}

export function getBillById(billId: string) {
    return API.get<Bill>(`/bills/${encodeURIComponent(billId)}`);
}

export function getBillDays(billId: string) {
    return API.get<BillDay[]>("/billDays", {
        params: { billId, _sort: "date" },
    });
}

export async function simulateBillPayment(billId: string) {
    const billResponse = await getBillById(billId);
    const bill = billResponse.data;
    if (bill.status === "Paid") return bill;

    const [billsResponse, summaryResponse] = await Promise.all([
        API.get<Bill[]>("/bills", {
            params: { userId: Number(END_USER_ID) },
        }),
        API.get<DashboardSummary>("/dashboardSummary/1"),
    ]);

    if (!billsResponse.data.some((item) => item.id === billId)) {
        throw new Error("The bill is not included in this account's bill history.");
    }

    const outstandingBalance = billsResponse.data.reduce(
        (total, item) =>
            item.id === billId || item.status === "Paid"
                ? total
                : total + item.amount,
        0,
    );
    const now = new Date();
    const paymentDate = [
        now.getFullYear(),
        String(now.getMonth() + 1).padStart(2, "0"),
        String(now.getDate()).padStart(2, "0"),
    ].join("-");

    await API.patch("/dashboardSummary/1", {
        outstandingBalance: Number(outstandingBalance.toFixed(2)),
        lastPaymentAmount: bill.amount,
        lastPaymentDate: paymentDate,
    });

    try {
        const updatedBill = await API.patch<Bill>(
            `/bills/${encodeURIComponent(billId)}`,
            { status: "Paid" },
        );
        return updatedBill.data;
    } catch (paymentError) {
        try {
            await API.patch("/dashboardSummary/1", {
                outstandingBalance: summaryResponse.data.outstandingBalance,
                lastPaymentAmount: summaryResponse.data.lastPaymentAmount,
                lastPaymentDate: summaryResponse.data.lastPaymentDate,
            });
        } catch {
            throw new Error(
                "The demo payment failed and the account summary could not be restored. Reload and verify the bill status.",
            );
        }
        throw paymentError;
    }
}
