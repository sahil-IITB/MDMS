import backendApi from "../../../services/backendApi";
import type {
    Bill,
    BillDay,
    BillsQuery,
    PaginatedBillsResponse,
    PaginatedPaymentsResponse,
} from "../types/bill";

const BILLS_PER_PAGE = 8;
const PAYMENTS_PER_PAGE = 100;

export function getUserBills({ page, status, search }: BillsQuery) {
    return backendApi.get<PaginatedBillsResponse>("/end-user/bills", {
        params: {
            page,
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
