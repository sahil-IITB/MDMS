import { useEffect, useState } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";
import {
    getCurrentUser,
    isUnauthenticatedError,
    type AuthUser,
} from "../features/auth/services/authService";

type AuthStatus = "checking" | "authenticated" | "unauthenticated" | "error";

export default function RequireAuth({ allowedRoles }: { allowedRoles: string[] }) {
    const location = useLocation();
    const [status, setStatus] = useState<AuthStatus>("checking");
    const [currentUser, setCurrentUser] = useState<AuthUser | null>(null);
    const [checkedPath, setCheckedPath] = useState<string | null>(null);

    useEffect(() => {
        let active = true;
        getCurrentUser()
            .then((user) => {
                if (active) {
                    setCurrentUser(user);
                    setStatus("authenticated");
                    setCheckedPath(location.pathname);
                }
            })
            .catch((error: unknown) => {
                if (active) {
                    setCurrentUser(null);
                    setStatus(isUnauthenticatedError(error) ? "unauthenticated" : "error");
                    setCheckedPath(location.pathname);
                }
            });

        return () => {
            active = false;
        };
    }, [location.pathname]);

    if (status === "checking" || checkedPath !== location.pathname) {
        return null;
    }

    if (status === "unauthenticated") {
        return <Navigate to="/login" replace state={{ from: location }} />;
    }

    if (status === "error") {
        return (
            <Navigate
                to="/login"
                replace
                state={{
                    from: location,
                    authNotice: "Could not verify your sign-in. Check that the backend is running and try again."
                }}
            />
        );
    }

    if (
        status === "authenticated" &&
        !currentUser?.roles.some((role) => allowedRoles.includes(role.trim()))
    ) {
        const roles = currentUser?.roles.map((role) => role.trim()) ?? [];
        const dashboard = roles.includes("Enterprise Admin") ? "/enterprise/dashboard"
            : roles.includes("Zone Admin") ? "/zone/dashboard"
            : roles.includes("End-user") ? "/dashboard"
            : "/login";

        return (
            <main style={{ padding: "2rem" }}>
                <h1>Access denied</h1>
                <p>Your account does not have permission to view this page.</p>
                <Link to={dashboard}>{dashboard === "/login" ? "Back to sign in" : "Go to your dashboard"}</Link>
            </main>
        );
    }

    return <Outlet context={currentUser} />;
}
