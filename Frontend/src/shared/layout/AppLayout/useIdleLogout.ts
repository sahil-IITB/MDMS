import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { getSessionPolicy, isUnauthenticatedError, logout } from "../../../features/auth/services/authService";

export function useIdleLogout(userId: string) {
    const navigate = useNavigate();
    const [needsRetry, setNeedsRetry] = useState(false);

    useEffect(() => {
        const key = `mdms-activity-${userId}`;
        let active = true;
        let loggingOut = false;
        let timer: number | undefined;
        let limit = 30 * 60_000;
        let lastActivity = Number(localStorage.getItem(key)) || Date.now();

        const signOut = async () => {
            if (!active || loggingOut) return;
            loggingOut = true;
            try {
                await logout();
                if (active) {
                    localStorage.removeItem(key);
                    navigate("/session-expired", { replace: true });
                }
            } catch (error) {
                if (!active) return;
                if (isUnauthenticatedError(error)) {
                    localStorage.removeItem(key);
                    navigate("/session-expired", { replace: true });
                } else {
                    setNeedsRetry(true);
                    timer = window.setTimeout(() => {
                        loggingOut = false;
                        void signOut();
                    }, 5000);
                }
            }
        };

        const check = () => {
            if (!active || loggingOut) return;
            window.clearTimeout(timer);
            const shared = Number(localStorage.getItem(key));
            lastActivity = Math.max(lastActivity, shared);
            const remaining = limit - (Date.now() - lastActivity);
            if (remaining <= 0) void signOut();
            else timer = window.setTimeout(check, remaining);
        };
        const activity = () => {
            if (loggingOut) return;
            if (Date.now() - Math.max(lastActivity, Number(localStorage.getItem(key))) >= limit) {
                check();
                return;
            }
            lastActivity = Date.now();
            localStorage.setItem(key, String(lastActivity));
            check();
        };
        const events = ["pointerdown", "keydown", "scroll"] as const;
        for (const event of events) window.addEventListener(event, activity, { passive: true });
        document.addEventListener("visibilitychange", check);
        const refreshPolicy = () => {
            void getSessionPolicy().then(({ autoLogoutMinutes }) => {
                if (!active || autoLogoutMinutes < 5 || autoLogoutMinutes > 120) return;
                limit = autoLogoutMinutes * 60_000;
                check();
            }).catch(check);
        };
        refreshPolicy();
        const policyTimer = window.setInterval(refreshPolicy, 60_000);

        return () => {
            active = false;
            window.clearInterval(policyTimer);
            window.clearTimeout(timer);
            for (const event of events) window.removeEventListener(event, activity);
            document.removeEventListener("visibilitychange", check);
        };
    }, [navigate, userId]);

    return needsRetry;
}
