import { lazy, Suspense, type ComponentType } from "react";
import { Navigate, Route, Routes } from "react-router-dom";
import AppLayout from "../shared/layout/AppLayout/AppLayout";
import Login from "../features/auth/pages/Login";
import ForgotPassword from "../features/auth/pages/ForgotPassword";
import ResetPassword from "../features/auth/pages/ResetPassword";
import Dashboard from "../features/end-user/pages/Dashboard";
import BillsPayments from "../features/end-user/pages/BillsPayments";
import BillDetails from "../features/end-user/pages/BillDetails";
import MeterData from "../features/end-user/pages/MeterData";
import Alerts from "../features/end-user/pages/Alerts";
import ProfileSettings from "../features/end-user/pages/ProfileSettings";
import { ZoneDashboard } from "../features/zone/pages/ZoneDashboard";
import { ZoneMeters } from "../features/zone/pages/ZoneMeters";
import { ZoneMeterDetails } from "../features/zone/pages/ZoneMeterDetails";
import { ZoneUsers } from "../features/zone/pages/ZoneUsers";
import { ZoneReports } from "../features/zone/pages/ZoneReports";
import { ZoneAlerts } from "../features/zone/pages/ZoneAlerts";
import { ZoneSettings } from "../features/zone/pages/ZoneSettings";

const EnterpriseDashboardPage = lazy(
    () => import("../features/enterprise/pages/EnterpriseDashboardPage"),
);
const ZoneManagementPage = lazy(
    () => import("../features/enterprise/pages/ZoneManagementPage"),
);
const ZoneDetailsPage = lazy(
    () => import("../features/enterprise/pages/ZoneDetailsPage"),
);
const MeterManagementPage = lazy(
    () => import("../features/enterprise/pages/MeterManagementPage"),
);
const UserRoleManagementPage = lazy(
    () => import("../features/enterprise/pages/UserRoleManagementPage"),
);
const ReportsAnalyticsPage = lazy(
    () => import("../features/enterprise/pages/ReportsAnalyticsPage"),
);
const AlertsPage = lazy(
    () => import("../features/enterprise/pages/AlertsPage"),
);
const AuditLogsPage = lazy(
    () => import("../features/enterprise/pages/AuditLogsPage"),
);
const SettingsPage = lazy(
    () => import("../features/enterprise/pages/SettingsPage"),
);

function PlaceholderPage({title}: {title:string}) {
    return (
        <div style={{padding : "24px"}}>
            <h1>{title}</h1>
            <p>Page is under development</p>
        </div>
    );
}

function LazyPage({ Component }: { Component: ComponentType }) {
    return (
        <Suspense fallback={<div role="status">Loading Enterprise page...</div>}>
            <Component />
        </Suspense>
    );
}

function AppRoutes() {
    return (
        <Routes>
            {/*================= AUTHENTICATION =================*/}
            <Route path="/login" element={<Login />} />
            <Route path="/forgot-password" element={<ForgotPassword />} />
            <Route path="/reset-password/:token" element={<ResetPassword />} />
        
            {/*================= END-USER MODULE =================*/}
            <Route element={<AppLayout />}>
                <Route path="/dashboard" element={<Dashboard />} />
                <Route path="/user/dashboard" element={<Dashboard />} />
                <Route path="/user/bills" element={<BillsPayments />} />
                <Route path="/user/bills/:billId" element={<BillDetails />} />
                <Route path="/user/meter-data" element={<MeterData />} />
                <Route path="/user/alerts" element={<Alerts />} />
                <Route path="/profile" element={<ProfileSettings />} />
            </Route>

            {/* ================= ZONE ADMIN MODULE ================= */}
            <Route element={<AppLayout />}>
                <Route path="/zone" element={<Navigate to="/zone/dashboard" replace />} />
                <Route path="/zone/dashboard" element={<ZoneDashboard />} />
                <Route path="/zone/meters" element={<ZoneMeters />} />
                <Route path="/zone/meters/:meterId" element={<ZoneMeterDetails />} />
                <Route path="/zone/users" element={<ZoneUsers />} />
                <Route path="/zone/reports" element={<ZoneReports />} />
                <Route path="/zone/alerts" element={<ZoneAlerts />} />
                <Route path="/zone/settings" element={<ZoneSettings />} />
            </Route>

            {/* ================= ENTERPRISE MODULE ================= */}
            <Route
                path="/enterprise"
                element={<Navigate to="/enterprise/dashboard" replace />}
            />
            <Route element={<AppLayout />}>
                <Route
                    path="/enterprise/dashboard"
                    element={<LazyPage Component={EnterpriseDashboardPage} />}
                />
                <Route
                    path="/enterprise/zones"
                    element={<LazyPage Component={ZoneManagementPage} />}
                />
                <Route
                    path="/enterprise/zones/:zoneId"
                    element={<LazyPage Component={ZoneDetailsPage} />}
                />
                <Route
                    path="/enterprise/meters"
                    element={<LazyPage Component={MeterManagementPage} />}
                />
                <Route
                    path="/enterprise/users"
                    element={<LazyPage Component={UserRoleManagementPage} />}
                />
                <Route
                    path="/enterprise/reports"
                    element={<LazyPage Component={ReportsAnalyticsPage} />}
                />
                <Route
                    path="/enterprise/alerts"
                    element={<LazyPage Component={AlertsPage} />}
                />
                <Route
                    path="/enterprise/audit-logs"
                    element={<LazyPage Component={AuditLogsPage} />}
                />
                <Route
                    path="/enterprise/settings"
                    element={<LazyPage Component={SettingsPage} />}
                />
            </Route>

            {/* ================= DEFAULT ROUTES ================= */}
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="*" element={<PlaceholderPage title="404 - Page Not Found" />} />
        </Routes>
    );
}

export default AppRoutes;
