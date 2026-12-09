import { Link } from "react-router-dom";
import { lazy } from "react";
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
import BulkCommands from "../features/bulk-commands/BulkCommands";
import ConsumptionAlerts from "../features/consumption-alerts/ConsumptionAlerts";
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
                    <Route path="/user/consumption-alerts" element={<ConsumptionAlerts />} />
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
                    <Route path="consumption-alerts" element={<ConsumptionAlerts />} />
                    <Route path="commands" element={<BulkCommands />} />
                    <Route path="settings" element={<ZoneSettings />} />
                    <Route path="profile" element={<ProfileSettings />} />
                </Route>
            </Route>

            <Route element={<RequireAuth allowedRoles={["Enterprise Admin"]} />}>
                <Route element={<AppLayout />}>
                    {/* ================= ENTERPRISE MODULE ================= */}
                    <Route path="/enterprise/commands" element={<BulkCommands />} />
                    <Route path="/enterprise/consumption-alerts" element={<ConsumptionAlerts />} />
                    <Route path="/enterprise/profile" element={<ProfileSettings />} />
                    <Route
                        path="/enterprise"
                        element={<Navigate to="/enterprise/dashboard" replace />}
                    />
                    <Route
                        path="/enterprise/dashboard"
                        element={<EnterpriseDashboardPage />}
                    />
                    <Route
                        path="/enterprise/zones"
                        element={<ZoneManagementPage />}
                    />
                    <Route
                        path="/enterprise/zones/:zoneId"
                        element={<ZoneDetailsPage />}
                    />
                    <Route
                        path="/enterprise/meters"
                        element={<MeterManagementPage />}
                    />
                    <Route
                        path="/enterprise/users"
                        element={<UserRoleManagementPage />}
                    />
                    <Route
                        path="/enterprise/reports"
                        element={<ReportsAnalyticsPage />}
                    />
                    <Route
                        path="/enterprise/alerts"
                        element={<AlertsPage />}
                    />
                    <Route
                        path="/enterprise/audit-logs"
                        element={<AuditLogsPage />}
                    />
                    <Route
                        path="/enterprise/settings"
                        element={<SettingsPage />}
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
