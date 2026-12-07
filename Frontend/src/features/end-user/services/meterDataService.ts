import backendApi from "../../../services/backendApi";
import type { MeterReadingsQuery, PaginatedMeterReadingsResponse } from "../types/meterReading";

const READINGS_PER_PAGE = 10;

export function getMeterReadings({ page, startDate, endDate, sort, descending }: MeterReadingsQuery) {
    return backendApi.get<PaginatedMeterReadingsResponse>("/end-user/meter-readings", {
        params: {
            page,
            sort,
            descending,
            pageSize: READINGS_PER_PAGE,
            startDate: startDate || undefined,
            endDate: endDate || undefined,
        },
    });
}
