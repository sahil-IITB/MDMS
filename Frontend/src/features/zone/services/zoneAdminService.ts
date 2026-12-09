import { notificationsChangedEvent } from "../../end-user/services/notificationService";
import type { TimeRange } from "../../../shared/components/ChartCard/TimeRangeToggle";
import type { ZoneConsumer, ZoneMeter, ZoneMeterConsumption } from "../types/zoneAdmin";
import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";

const collectionRoutes: Record<string, string> = {
    zones: "/zone/profile",
    zoneDashboardStats: "/zone/dashboard",
    zoneMeters: "/zone/meters",
    zoneUsers: "/zone/team",
    zoneConsumers: "/zone/consumers",
    zoneAlerts: "/zone/alerts",
    zoneReports: "/zone/reports/library",
    zoneAreaUsage: "/zone/reports/area-usage",
    zoneMeterReadings: "/zone/meter-readings",
    zoneSettingsDefaults: "/zone/settings/defaults",
    zoneTariffPlans: "/zone/tariff-plans",
};

const consumptionPeriods: Record<string, string> = {
    zoneDailyConsumption: "Day",
    zoneMonthlyConsumption: "Month",
    zoneWeeklyConsumption: "Week",
    zoneYearlyConsumption: "Year",
};

export async function getZoneRecords<T>(resource: string): Promise<T[]> {
    if (resource.startsWith("zoneMeterConsumption/")) {
        const period = resource.split("/")[1] as TimeRange;
        const today = new Intl.DateTimeFormat("sv-SE", { timeZone: "Asia/Kolkata", dateStyle: "short" }).format();
        const start = new Date(`${today}T00:00:00Z`);
        if (period === "Week") start.setUTCDate(start.getUTCDate() - (start.getUTCDay() + 6) % 7);
        if (period === "Month") start.setUTCDate(1);
        if (period === "Year") start.setUTCMonth(0, 1);
        return await getZoneMeterConsumptionReport(start.toISOString().slice(0, 10), today, []) as T[];
    }

    const meterDemandMatch = /^zoneHourlyDemand\/(.+)$/.exec(resource);
    if (meterDemandMatch) {
        const response = await backendApi.get<Array<{
            day: string;
            consumption: number;
        }>>("/zone/meter-readings", {
            params: { meterId: meterDemandMatch[1] },
        });
        return response.data.map((reading) => ({
            label: reading.day,
            usage: reading.consumption,
            previous: 0,
        }) as T);
    }

    const period = consumptionPeriods[resource];
    if (period) {
        const response = await backendApi.get<T[]>("/zone/reports/consumption", {
            params: { period },
        });
        return response.data;
    }

    const route = collectionRoutes[resource];
    if (!route) {
        throw new Error(`Unknown zone resource: ${resource}`);
    }

    const response = await backendApi.get<T | T[]>(route);
    return Array.isArray(response.data) ? response.data : [response.data];
}

export async function createZoneRecord<T>(resource: string, record: T): Promise<T> {
    const route = resource === "zoneMeters"
        ? "/zone/meters"
        : resource === "zoneUsers"
            ? "/zone/team"
            : null;
    if (!route) {
        throw new Error(`Creating zone records is not supported for ${resource}.`);
    }

    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.post<T>(route, record, { headers });
    return response.data;
}

export async function requestZoneMeterSync(meterId: string) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.post<{ id: string; status: string }>(
        `/zone/meters/${encodeURIComponent(meterId)}/sync`,
        {},
        { headers },
    );
    return response.data;
}

export async function createZoneServiceRequest(meterId: string) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.post<{ id: string; status: string }>(
        `/zone/meters/${encodeURIComponent(meterId)}/service-requests`,
        {},
        { headers },
    );
    return response.data;
}

export async function updateZoneRecord<T extends { id: string }>(
    resource: string,
    record: T,
): Promise<T> {
    const token = await getBackendCsrfToken();
    const headers = { "X-XSRF-TOKEN": token };
    let response;

    if (resource === "zones") {
        const settings = record as T & {
            syncInterval: string;
            alertThreshold: string;
            emailAlerts: boolean;
            smsAlerts: boolean;
            weeklyReport: boolean;
            maintenanceWindow: string;
        };
        response = await backendApi.put<T>("/zone/settings", {
            ...settings,
            alertThreshold: Number(settings.alertThreshold),
        }, { headers });
    } else if (resource === "zoneUsers") {
        response = await backendApi.patch<T>(
            `/zone/team/${encodeURIComponent(record.id)}/status`,
            { status: (record as T & { status: string }).status },
            { headers },
        );
    } else if (resource === "zoneAlerts") {
        response = await backendApi.patch<T>(
            `/zone/alerts/${encodeURIComponent(record.id)}/status`,
            { status: (record as T & { status: string }).status },
            { headers },
        );
    } else {
        throw new Error(`Updating zone records is not supported for ${resource}.`);
    }
    if (resource === "zoneAlerts") window.dispatchEvent(new Event(notificationsChangedEvent));
    return response.data;
}


export type ZoneMeterInput = Pick<ZoneMeter, "meterNumber" | "customer" | "email" | "address" | "meterType" | "tariffPlan">;

export async function saveZoneMeter(input: ZoneMeterInput, meterId?: string) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = meterId
        ? await backendApi.put<ZoneMeter>(`/zone/meters/${encodeURIComponent(meterId)}`, input, { headers })
        : await backendApi.post<ZoneMeter>("/zone/meters", input, { headers });
    return response.data;
}

export async function setZoneMeterStatus(meterIds: string[], active: boolean) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.patch<ZoneMeter[]>("/zone/meters/status", { meterIds, active }, { headers });
    return response.data;
}


export type ZoneConsumerInput = Pick<ZoneConsumer, "name" | "email" | "phone">;

export async function saveZoneConsumer(input: ZoneConsumerInput, id?: string) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    if (id) {
        const response = await backendApi.put<ZoneConsumer>(`/zone/consumers/${encodeURIComponent(id)}`, input, { headers });
        return { consumer: response.data, credentialsSent: true };
    }

    const response = await backendApi.post<{ consumer: ZoneConsumer; credentialsSent: boolean }>("/zone/consumers", input, { headers });
    return response.data;
}

export async function setZoneConsumerStatus(id: string, active: boolean) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.patch<ZoneConsumer>(`/zone/consumers/${encodeURIComponent(id)}/status`, { active }, { headers });
    return response.data;
}

export async function getZoneMeterConsumptionReport(start: string, end: string, meterIds: string[]) {
    const params = new URLSearchParams({ start, end });
    for (const id of meterIds) params.append("meterIds", id);
    const response = await backendApi.get<ZoneMeterConsumption[]>(
        "/zone/reports/meter-consumption", { params },
    );
    return response.data;
}

export interface ZoneListQuery {
    page: number;
    pageSize: number;
    search: string;
    status: string;
    type: string;
    sort: string;
    descending: boolean;
}

export interface ZoneListPage<T> {
    items: T[];
    total: number;
    page: number;
    counts: Record<string, number>;
}

export async function getZoneListPage<T>(resource: "meters" | "consumers" | "alerts", query: ZoneListQuery, signal?: AbortSignal) {
    const response = await backendApi.get<ZoneListPage<T>>(`/zone/${resource}/page`, { params: query, signal });
    return response.data;
}

export async function getUnavailableMeterNumbers(meterNumbers: string[]) {
    const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
    const response = await backendApi.post<string[]>("/zone/meters/import-preview", { meterNumbers }, { headers });
    return response.data;
}
