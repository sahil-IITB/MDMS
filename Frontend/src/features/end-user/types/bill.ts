export type BillStatus = "Paid" | "Pending" | "Overdue";

export interface Bill {
    id: string;
    month: string;
    monthLabel: string;
    meterNumber?: string | null;
    consumptionKwh?: number | null;
    amount: number;
    dueDate: string;
    status: BillStatus;
}

export interface BillDay {
    id: string;
    date: string;
    reading: number;
    consumption: number;
    cost: number;
}

export interface Payment {
    id: string;
    billId: string;
    billMonthLabel: string;
    billingMonth?: string;
    paymentDate: string;
    amount: number;
    method: string;
    transactionId: string;
    status: "Successful" | "Failed";
}

export interface BillPaymentResult {
    id: string;
    billId: string;
    paymentDate: string;
    amount: number;
    method: string;
    transactionId: string;
    status: "Successful" | "Failed";
    failureReason: string | null;
}

export interface PaginatedBillsResponse {
    first: number;
    prev: number | null;
    next: number | null;
    last: number;
    pages: number;
    items: number;
    data: Bill[];
}

export interface PaginatedPaymentsResponse {
    first: number;
    prev: number | null;
    next: number | null;
    last: number;
    pages: number;
    items: number;
    data: Payment[];
}

export interface BillsQuery {
    sort?: string;
    descending?: boolean;
    page: number;
    status: BillStatus | "";
    search: string;
}
