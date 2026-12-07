import { Link } from "react-router-dom";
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
import RequireAuth from "./RequireAuth";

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
            <Route path="/session-expired" element={<main style={{ padding: "2rem" }}>
                <h1>Session expired</h1>
                <p>You were signed out after a period of inactivity.</p>
                <Link to="/login">Sign in again</Link>
            </main>} />
            <Route path="/forgot-password" element={<ForgotPassword />} />
            <Route path="/reset-password/:token" element={<ResetPassword />} />

            <Route element={<RequireAuth allowedRoles={["End-user"]} />}>
                <Route element={<AppLayout />}>
                    {/*================= END-USER MODULE =================*/}
                    <Route path="/dashboard" element={<Dashboard />} />
                    <Route path="/user/dashboard" element={<Dashboard />} />
                    <Route path="/user/bills" element={<BillsPayments />} />
                    <Route path="/user/bills/:billId" element={<BillDetails />} />
                    <Route path="/user/meter-data" element={<MeterData />} />
                    <Route path="/user/alerts" element={<Alerts />} />
                    <Route path="/profile" element={<ProfileSettings />} />
                </Route>
            </Route>

            <Route path="/zone" element={<RequireAuth allowedRoles={["Zone Admin"]} />}>
                <Route element={<AppLayout />}>
                    {/* ================= ZONE ADMIN MODULE ================= */}
                    <Route index element={<Navigate to="dashboard" replace />} />
                    <Route path="dashboard" element={<ZoneDashboard />} />
                    <Route path="meters" element={<ZoneMeters />} />
                    <Route path="meters/:meterId" element={<ZoneMeterDetails />} />
                    <Route path="users" element={<ZoneUsers />} />
                    <Route path="reports" element={<ZoneReports />} />
                    <Route path="alerts" element={<ZoneAlerts />} />
                    <Route path="settings" element={<ZoneSettings />} />
                    <Route path="profile" element={<ProfileSettings />} />
                </Route>
            </Route>

            <Route element={<RequireAuth allowedRoles={["Enterprise Admin"]} />}>
                <Route element={<AppLayout />}>
                    {/* ================= ENTERPRISE MODULE ================= */}
                    <Route path="/enterprise/profile" element={<ProfileSettings />} />
                    <Route
                        path="/enterprise"
                        element={<Navigate to="/enterprise/dashboard" replace />}
                    />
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
            </Route>

            {/* ================= DEFAULT ROUTES ================= */}
            <Route path="/" element={<Navigate to="/login" replace />} />
            <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
    );
}

export default AppRoutes;
