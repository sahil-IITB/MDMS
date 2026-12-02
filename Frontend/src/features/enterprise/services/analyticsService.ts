import { ENDPOINTS } from "../types/enterprise.constants";
import type {
    ReportPeriod,
    UserStatusYear,
    ZoneAverage,
    ZoneComparisonRow,
} from "../types/enterprise.types";
import { fetchList } from "./query";

export const getZoneAverages = (): Promise<ZoneAverage[]> =>
    fetchList<ZoneAverage>(ENDPOINTS.zoneAverages);

export const getZoneComparison = async (
    period: ReportPeriod,
): Promise<ZoneComparisonRow[]> => {
    const rows = await fetchList<ZoneComparisonRow>(ENDPOINTS.zoneComparison, {
        period,
    });
    return rows.sort((left, right) => Number(left.id) - Number(right.id));
};

export const getUserStatusByYear = (): Promise<UserStatusYear[]> =>
    fetchList<UserStatusYear>(ENDPOINTS.userStatusByYear, { _sort: "year" });
