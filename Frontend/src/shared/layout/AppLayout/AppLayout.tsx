import { useState } from "react";
import { Outlet, useLocation, useOutletContext } from "react-router-dom";
import Sidebar from "../Sidebar/Sidebar";
import Header from "../Header/Header";
import '../../theme/theme.css';
import './AppLayout.css';
import { useTheme } from "../../context/useTheme";
import type { AuthUser } from "../../../features/auth/services/authService";
import type { Theme } from "../../context/ThemeContext";
import type { AppLanguage } from "../i18n";
import { useIdleLogout } from "./useIdleLogout";

/**
 * AppLayout Component
 *
 * Provides the common layout structure for authenticated pages.
 * It includes the Sidebar, Header, and main content area.
 *
 * Features:
 * - Persistent sidebar navigation.
 * - Header with theme toggle and current application role.
 * - Outlet for rendering the active child route.
 *
 * Usage:
 * Used as a parent route element in routes.tsx.
 */

function AppLayout() {
    const user = useOutletContext<AuthUser>();
    return <AccountLayout key={user.id} user={user} />;
}

function AccountLayout({ user }: { user: AuthUser }) {
    const { theme: defaultTheme } = useTheme();
    const themeKey = `mdms-theme-${user.id}`;
    const languageKey = `mdms-language-${user.id}`;
    const [theme, setTheme] = useState<Theme>(() => {
        const stored = localStorage.getItem(themeKey);
        return stored === "light" || stored === "dark" ? stored : defaultTheme;
    });
    const [language, setLanguage] = useState<AppLanguage>(() => localStorage.getItem(languageKey) === "hi" ? "hi" : "en");
    const needsRetry = useIdleLogout(user.id);
    const toggleTheme = () => {
        const next = theme === "light" ? "dark" : "light";
        localStorage.setItem(themeKey, next);
        setTheme(next);
    };
    const updateLanguage = (value: AppLanguage) => {
        localStorage.setItem(languageKey, value);
        setLanguage(value);
    };
    const location = useLocation();
    const role = location.pathname.startsWith("/zone")
        ? "Zone Admin"
        : location.pathname.startsWith("/enterprise")
          ? "Enterprise Admin"
          : "Consumer";

    if (needsRetry) return <main role="alert" style={{ padding: "2rem" }}>
        <h1>Session expired</h1>
        <p>Waiting for the server to finish signing you out.</p>
    </main>;

    return (
        <div lang={language} className={`app-layout app-layout--${theme}`} data-theme={theme}>
            <Sidebar language={language} />

            <div className="app-layout__main">
                <Header
                    theme={theme}
                    onToggleTheme={toggleTheme}
                    role={role}
                    language={language}
                    onLanguageChange={updateLanguage}
                />

                <main className="app-layout__content">
                    <Outlet />
                </main>
            </div>
        </div>
    );
}

export default AppLayout;
