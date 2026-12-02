import API from "../../../services/http";
import type { Bill, BillDay, BillsQuery, PaginatedBillsResponse, Payment } from "../types/bill";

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

export function getUserPayments() {
    return API.get<Payment[]>("/payments", {
        params: { userId: END_USER_ID, _sort: "-paymentDate" },
    });
}

export async function payBill(bill: Bill): Promise<Bill> {
    const paymentResponse = await API.post<Payment>("/payments", {
        userId: Number(END_USER_ID),
        billId: bill.id,
        billMonthLabel: bill.monthLabel,
        paymentDate: new Date().toISOString(),
        amount: bill.amount,
        method: "UPI",
        transactionId: `TXN-${Date.now()}`,
        status: "Successful",
    });

    try {
        const billResponse = await API.patch<Bill>(`/bills/${encodeURIComponent(bill.id)}`, {
            status: "Paid",
        });
        return billResponse.data;
    } catch (error) {
        await API.delete(`/payments/${encodeURIComponent(paymentResponse.data.id)}`).catch(() => undefined);
        throw error;
    }
}
