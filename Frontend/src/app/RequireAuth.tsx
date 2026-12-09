import { useEffect, useRef, useState } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";
import {
    clearVerifiedSignIn,
    getCurrentUser,
    getVerifiedSignIn,
    isUnauthenticatedError,
    type AuthUser,
} from "../features/auth/services/authService";

type AuthStatus = "checking" | "authenticated" | "unauthenticated" | "error";

export interface AuthOutletContext {
    user: AuthUser;
    checking: boolean;
}

export default function RequireAuth({ allowedRoles }: { allowedRoles: string[] }) {
    const location = useLocation();
    const verifiedSignInKey: unknown = location.state?.verifiedSignInKey;
    const [signIn] = useState(() => {
        const user = getVerifiedSignIn(verifiedSignInKey);
        return user ? { user, path: location.pathname, key: verifiedSignInKey } : null;
    });
    const initialSignIn = useRef(!!signIn);
    const [status, setStatus] = useState<AuthStatus>(signIn ? "authenticated" : "checking");
    const [currentUser, setCurrentUser] = useState<AuthUser | null>(signIn?.user ?? null);
    const [checkedPath, setCheckedPath] = useState<string | null>(signIn?.path ?? null);

    useEffect(() => {
        if (initialSignIn.current && signIn?.path === location.pathname) {
            clearVerifiedSignIn(signIn.key);
            return;
        }
        initialSignIn.current = false;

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
    }, [location.pathname, signIn]);

    const checking = status === "checking" || checkedPath !== location.pathname;
    const roles = currentUser?.roles.map((role) => role.trim()) ?? [];
    const hasAccess = roles.some((role) => allowedRoles.includes(role));

    if (checking) {
        if (currentUser && hasAccess) {
            const context: AuthOutletContext = { user: currentUser, checking: true };
            return <Outlet context={context} />;
        }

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

    if (!currentUser || !hasAccess) {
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

    const context: AuthOutletContext = { user: currentUser, checking: false };
    return <Outlet context={context} />;
}
