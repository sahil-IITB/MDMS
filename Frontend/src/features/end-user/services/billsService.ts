import backendApi from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import type {
    Bill,
    BillDay,
    BillPaymentResult,
    BillsQuery,
    PaginatedBillsResponse,
    PaginatedPaymentsResponse,
} from "../types/bill";

const BILLS_PER_PAGE = 8;
const PAYMENTS_PER_PAGE = 100;

export function getUserBills({ page, status, search, sort, descending }: BillsQuery) {
    return backendApi.get<PaginatedBillsResponse>("/end-user/bills", {
        params: {
            page,
            sort,
            descending,
            pageSize: BILLS_PER_PAGE,
            status: status || undefined,
            search: search.trim() || undefined,
        },
    });
}

export function getBillById(billId: string) {
    return backendApi.get<Bill>(`/end-user/bills/${encodeURIComponent(billId)}`);
}

export function getBillDays(billId: string) {
    return backendApi.get<BillDay[]>(`/end-user/bills/${encodeURIComponent(billId)}/readings`);
}

export function getUserPayments() {
    return backendApi.get<PaginatedPaymentsResponse>("/end-user/payments", {
        params: { page: 1, pageSize: PAYMENTS_PER_PAGE },
    });
}

export async function payUserBill(billId: string, method: string, simulateFailure = false) {
    const requestToken = await getCsrfToken();
    return backendApi.post<BillPaymentResult>(
        `/end-user/bills/${encodeURIComponent(billId)}/payments`,
        { method, simulateFailure },
        { headers: { "X-XSRF-TOKEN": requestToken } },
    );
}
