export type BillStatus = "Paid" | "Pending" | "Overdue";

export interface Bill {
    id: string;
    userId: string | number;
    month: string;
    monthLabel: string;
    amount: number;
    dueDate: string;
    status: BillStatus;
}

export interface BillDay {
    id: string;
    billId: string;
    date: string;
    reading: number;
    consumption: number;
    cost: number;
}

export interface Payment {
    id: string;
    userId: number;
    billId: string;
    billMonthLabel: string;
    paymentDate: string;
    amount: number;
    method: string;
    transactionId: string;
    status: "Successful" | "Failed";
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

export interface BillsQuery {
    page: number;
    status: BillStatus | "";
    search: string;
}
