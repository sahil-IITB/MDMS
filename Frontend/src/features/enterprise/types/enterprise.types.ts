export type Id = number | string;
export type SortOrder = "asc" | "desc";

export type ActiveStatus = "Active" | "Deactivated";
export type MeterStatus = ActiveStatus | "Pending";
export type Severity = "Critical" | "Warning" | "Info";
export type AlertStatus = "Open" | "Acknowledged" | "Resolved";
export type LogStatus = "Success" | "Failed";
export type UserRole = "Enterprise Admin" | "Zone Admin" | "Consumer";
export type AssignableUserRole = Exclude<UserRole, "Enterprise Admin">;
export type ReportPeriod = "Day" | "Week" | "Month" | "Year";

export interface ListParams {
    page: number;
    pageSize: number;
    sortBy?: string;
    sortOrder?: SortOrder;
    search?: string;
    searchFields?: string[];
    filters?: Record<string, string | number | undefined>;
}

export interface PagedResult<T> {
    items: T[];
    total: number;
}

export interface Zone {
    id: Id;
    zoneCode: string;
    name: string;
    location: string | null;
    pincode: string | null;
    description: string | null;
    adminId: Id | null;
    adminName: string | null;
    status: ActiveStatus;
    totalMeters: number;
    latitude?: number | null;
    longitude?: number | null;
    credentialsSent?: boolean | null;
}

export interface ZoneMutation {
    name: string;
    adminId: Id | null;
    adminName?: string;
    adminEmail?: string;
    location: string;
    pincode: string;
    description: string;
    latitude?: number | null;
    longitude?: number | null;
}

export interface ZoneSummary {
    totalMeters: number;
    activeMeters: number;
    consumers: number;
    openAlerts: number;
}

export interface DashboardCriticalAlert {
    id: Id;
    alertCode: string;
    type: string;
    zoneName: string;
    meterNo: string;
    severity: Severity;
}

export interface EnterpriseDashboard {
    totalZones: number;
    totalMeters: number;
    openCriticalAlertCount: number;
    recentCriticalAlerts: DashboardCriticalAlert[];
}

export interface Meter {
    id: Id;
    meterNo: string;
    ownerId: Id;
    ownerName: string;
    zoneId: Id | null;
    zoneName: string | null;
    status: MeterStatus;
    address: string | null;
    installedOn: string | null;
    tariff: string | null;
    lastReading: string | null;
    lastReadingKwh: number | null;
}

export interface MeterMutation {
    meterNo: string;
    ownerId: Id;
    zoneId: Id;
    address: string;
    installedOn: string;
    tariff: string;
}

export interface MeterUpdate {
    address: string;
    tariff: string;
}

export interface EnterpriseUser {
    id: Id;
    userCode: string;
    name: string;
    email: string;
    phone: string;
    role: UserRole;
    zoneId: Id | null;
    zoneName: string | null;
    status: ActiveStatus;
    createdOn: string | null;
}

export interface Alert {
    id: Id;
    alertCode: string;
    zoneId: Id;
    zoneName: string;
    meterNo: string;
    type: string;
    message: string;
    severity: Severity;
    status: AlertStatus;
    createdAt: string;
}

export interface AuditLog {
    id: Id;
    logCode: string;
    timestamp: string;
    user: string;
    action: string;
    resource: string;
    status: LogStatus;
}

export interface EnterpriseSettings {
    dataRetention: { meterReadingsMonths: number; billsYears: number };
    policies: { autoLogoutMinutes: number; auditLogRetentionDays: number };
    localisation: { timeZone: string; defaultLanguage: string; currency: string };
    notifications: {
        emailEnabled: boolean;
        smsEnabled: boolean;
        pushEnabled: boolean;
        criticalAlertsOnly: boolean;
    };
}

export type ZoneAverage = {
    id: Id;
    zoneId: Id;
    zone: string;
    avgKwh: number;
    totalKwh: number;
};

export type ZoneComparisonRow = {
    id: Id;
    period: ReportPeriod;
    label: string;
} & Record<string, string | number>;

export type UserStatusYear = {
    id: Id;
    year: number;
    active: number;
    deactivated: number;
};
