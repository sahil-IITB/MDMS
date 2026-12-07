import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import type {
    EnterpriseDashboard,
    ReportPeriod,
    UserStatusYear,
    ZoneAverage,
    ZoneComparisonRow,
} from "../types/enterprise.types";

export const getZoneAverages = (): Promise<ZoneAverage[]> =>
    BackendAPI.get<ZoneAverage[]>("/analytics/zone-averages").then(
        (response) => response.data,
    );

export const getEnterpriseDashboard = (): Promise<EnterpriseDashboard> =>
    BackendAPI.get<EnterpriseDashboard>("/analytics/dashboard").then(
        (response) => response.data,
    );

export const getZoneComparison = async (
    period: ReportPeriod,
): Promise<ZoneComparisonRow[]> => {
    const response = await BackendAPI.get<ZoneComparisonRow[]>(
        "/analytics/zone-comparison",
        { params: { period } },
    );
    const rows = response.data;
    return rows.sort((left, right) => Number(left.id) - Number(right.id));
};

export const getUserStatusByYear = (): Promise<UserStatusYear[]> =>
    BackendAPI.get<UserStatusYear[]>("/analytics/user-status-by-year").then(
        (response) => response.data,
    );

export interface MonthlyBillGenerationResult {
    billingMonth: string;
    generatedCount: number;
    skippedExistingCount: number;
}

export async function generateMonthlyBills(month: string) {
    const requestToken = await getCsrfToken();
    return BackendAPI.post<MonthlyBillGenerationResult>(
        "/billing/monthly",
        { month },
        { headers: { "X-XSRF-TOKEN": requestToken } },
    );
}

export interface ZoneMapPoint {
    id: string;
    name: string;
    latitude: number | null;
    longitude: number | null;
    users: number;
    monthKwh: number;
    criticalAlerts: number;
}

export async function getZoneMap() {
    const response = await BackendAPI.get<ZoneMapPoint[]>("/analytics/zone-map");
    return response.data;
}
