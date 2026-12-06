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
    zoneMonthlyConsumption: "Month",
    zoneWeeklyConsumption: "Week",
    zoneYearlyConsumption: "Year",
};

export async function getZoneRecords<T>(resource: string): Promise<T[]> {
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
    return response.data;
}
