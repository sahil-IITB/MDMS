export type ZoneMeterStatus = "Active" | "Offline" | "Maintenance" | "Pending" | "Deactivated";
export type ZoneUserStatus = "Active" | "Invited" | "Suspended";
export type ZoneAlertSeverity = "Critical" | "Warning" | "Info";
export type ZoneAlertStatus = "Open" | "Acknowledged" | "Resolved";

export interface ZoneMeter {
    id: string;
    meterNumber: string;
    customer: string;
    email: string;
    address: string;
    meterType: "Smart meter" | "Prepaid meter";
    status: ZoneMeterStatus;
    lastReading: number;
    lastSync: string;
    monthlyUsage: number;
    installedOn: string;
    tariffPlan: string;
}

export interface ZoneUser {
    id: string;
    name: string;
    email: string;
    phone: string;
    role: "Zone Admin" | "Field Operator" | "Customer Support";
    status: ZoneUserStatus;
    lastActive: string;
    joinedOn: string;
}

export interface ZoneConsumer {
    id: string;
    name: string;
    email: string;
    phone: string;
    status: "Active" | "Inactive";
    meterCount: number;
}

export interface ZoneAlert {
    id: string;
    title: string;
    detail: string;
    meterNumber: string;
    location: string;
    severity: ZoneAlertSeverity;
    status: ZoneAlertStatus;
    createdAt: string;
}

export interface ZoneProfile {
    id: string;
    name: string;
    code: string;
    region: string;
    administrator: string;
    serviceAreas: string[];
    syncInterval: string;
    alertThreshold: string;
    emailAlerts: boolean;
    smsAlerts: boolean;
    weeklyReport: boolean;
    maintenanceWindow: string;
}

export interface ZoneSettingsDefaults {
    id: string;
    syncInterval: string;
    alertThreshold: string;
    emailAlerts: boolean;
    smsAlerts: boolean;
    weeklyReport: boolean;
    maintenanceWindow: string;
}

export interface ZoneDashboardStats {
    id: string;
    totalMeters: number;
    onlineMeters: number;
    offlineMeters: number;
    maintenanceMeters: number;
    registeredConsumers: number;
    activeServiceAreas: number;
    monthlyEnergyMwh: number;
    yearlyEnergyMwh: number;
    weeklyEnergyMwh: number;
    averageDailyUsageKwh: number;
    peakDemandKw: number;
    collectionRate: number;
    onlineRate: number;
    lastFleetSync: string;
    metersNeedingReview: number;
    highestCoverageArea: string;
    highestCoveragePercent: number;
    averageUsageChangePercent: number;
    collectionRateChangePercent: number;
}

export interface ZoneConsumptionPoint {
    label: string;
    usage: number;
    previous: number;
}

export interface ZoneAreaUsage {
    id: string;
    area: string;
    usage: number;
}

export interface ZoneReport {
    id: string;
    title: string;
    detail: string;
    updatedAt: string;
    kind: "consumption" | "meters" | "users";
}

export interface ZoneMeterReading {
    id: string;
    meterId: string;
    day: string;
    reading: number;
    consumption: number;
    signal: "Good" | "Fair" | "Poor";
}

export interface ZoneMeterConsumption {
    meterNumber: string;
    readings: number;
    consumptionKwh: number;
}
