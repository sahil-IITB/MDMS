
export interface DailyData {
    id: string;
    date: string;
    units: number;
}

export interface DashboardSummary {
    userName: string;
    zoneName: string;
    meterNumber: string;
    lastSynced: string | null;
    currentConsumptionKwh: number;
    currentMonthBill: number;
    billDueDate: string | null;
    outstandingBalance: number;
    lastPaymentAmount: number;
    lastPaymentDate: string | null;
}

export interface ConsumptionPoint {
    label: string;
    current: number;
    previous: number;
}
