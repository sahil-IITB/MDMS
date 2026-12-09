import { Suspense, useDeferredValue, useState } from "react";
import { UNSAFE_LocationContext, useLocation, useNavigationType, useOutlet, useOutletContext } from "react-router-dom";
import Sidebar from "../Sidebar/Sidebar";
import Header from "../Header/Header";
import '../../theme/theme.css';
import './AppLayout.css';
import { useTheme } from "../../context/useTheme";
import type { AuthOutletContext } from "../../../app/RequireAuth";
import { LanguageContext } from "../LanguageContext";
import { translateLabel, type AppLanguage } from "../i18n";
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
    const { user, checking } = useOutletContext<AuthOutletContext>();
    return <AccountLayout key={user.id} user={user} checking={checking} />;
}

function AccountLayout({ user, checking }: AuthOutletContext) {
    const { theme, toggleTheme } = useTheme();
    const languageKey = `mdms-language-${user.id}`;
    const [language, setLanguage] = useState<AppLanguage>(() => localStorage.getItem(languageKey) === "hi" ? "hi" : "en");
    const needsRetry = useIdleLogout(user.id);
    const updateLanguage = (value: AppLanguage) => {
        localStorage.setItem(languageKey, value);
        setLanguage(value);
    };
    const location = useLocation();
    const navigationType = useNavigationType();
    const outlet = useOutlet();
    const [verifiedPage, setVerifiedPage] = useState(() => ({ location, navigationType, outlet }));
    if (!checking && verifiedPage.location !== location) {
        setVerifiedPage({ location, navigationType, outlet });
    }
    const displayedPage = useDeferredValue(verifiedPage);
    const loadingPage = checking || displayedPage !== verifiedPage;

    const role = location.pathname.startsWith("/zone")
        ? "Zone Admin"
        : location.pathname.startsWith("/enterprise")
          ? "Enterprise Admin"
          : "Consumer";

    if (needsRetry) return <main role="alert" style={{ padding: "2rem" }}>
        <h1>{translateLabel("Session expired", language)}</h1>
        <p>{translateLabel("Waiting for the server to finish signing you out.", language)}</p>
    </main>;

    return (
        <LanguageContext.Provider value={language}>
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
                        <div inert={loadingPage}>
                            <Suspense fallback={null}>
                                <UNSAFE_LocationContext.Provider value={displayedPage}>
                                    {displayedPage.outlet}
                                </UNSAFE_LocationContext.Provider>
                            </Suspense>
                        </div>
                    </main>
                </div>
            </div>
        </LanguageContext.Provider>
    );
}

export default AppLayout;
