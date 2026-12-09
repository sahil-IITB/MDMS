import { translateLabel, type AppLanguage } from "../i18n";
import { useEffect, useRef, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import Button from "../../components/Button/Button";
import { ChevronDown, LogOut, Moon, Settings, Sun, UserRound } from "lucide-react";
import { isUnauthenticatedError, logout } from "../../../features/auth/services/authService";
import NotificationBell from "./NotificationBell";
import './Header.css'

/**
 * Header Component
 *
 * Displays the top header of the MDMS application.
 *
 * Features:
 * - Displays the current page title based on the route.
 * - Provides a light/dark theme toggle.
 * - Displays the current user information.
 *
 * Props:
 * - theme: Current application theme.
 * - onToggleTheme: Callback to switch between light and dark themes.
 * - role: Role associated with the current application area.
 *
 * Usage:
 * Render inside AppLayout above the main page content.
 */

interface HeaderProps{
    language: AppLanguage;
    onLanguageChange: (language: AppLanguage) => void;
    theme : "light" | "dark";
    onToggleTheme : () => void;
    role : string;
}

const pageTitles : Record<string, string> = {
    "/dashboard": "Dashboard",
    "/user/dashboard": "Dashboard",
    "/user/bills": "Bills & Payments",
    "/user/meter-data": "Meter Data",
    "/user/alerts": "Alerts & Notifications",
    "/profile": "Profile & Settings",
    "/zone/dashboard": "Zone dashboard",
    "/zone/meters": "Meter management",
    "/zone/users": "User management",
    "/zone/reports": "Reports & analytics",
    "/zone/alerts": "Zone alerts",
    "/zone/settings": "Zone settings",
    "/enterprise/dashboard": "Enterprise dashboard",
};

function Header({
    language,
    onLanguageChange,
    theme,
    onToggleTheme,
    role,
}: HeaderProps) {
    const location = useLocation();
    const navigate = useNavigate();
    const [userMenuOpen, setUserMenuOpen] = useState(false);
    const [logoutError, setLogoutError] = useState("");
    const [isLoggingOut, setIsLoggingOut] = useState(false);
    const userMenuRef = useRef<HTMLDivElement>(null);
    const userButtonRef = useRef<HTMLButtonElement>(null);

    useEffect(() => {
        if (!userMenuOpen) return;

        const handlePointerDown = (event: MouseEvent) => {
            if (!userMenuRef.current?.contains(event.target as Node)) {
                setUserMenuOpen(false);
            }
        };
        const handleKeyDown = (event: KeyboardEvent) => {
            if (event.key === "Escape") {
                setUserMenuOpen(false);
                userButtonRef.current?.focus();
            }
        };

        document.addEventListener("mousedown", handlePointerDown);
        document.addEventListener("keydown", handleKeyDown);
        return () => {
            document.removeEventListener("mousedown", handlePointerDown);
            document.removeEventListener("keydown", handleKeyDown);
        };
    }, [userMenuOpen]);

    const profilePath = role === "Zone Admin" ? "/zone/profile"
        : role === "Enterprise Admin" ? "/enterprise/profile"
        : "/profile";

    const settingsPath = role === "Zone Admin"
        ? "/zone/settings"
        : role === "Enterprise Admin"
          ? "/enterprise/settings"
          : "/profile?tab=security";

    const openUserPage = (path: string) => {
        setUserMenuOpen(false);
        navigate(path);
    };

    const handleLogout = async () => {
        setLogoutError("");
        setIsLoggingOut(true);
        try {
            await logout();
        } catch (error) {
            if (!isUnauthenticatedError(error)) {
                setLogoutError("Could not log out. Please try again.");
                setIsLoggingOut(false);
                return;
            }
        }

        setUserMenuOpen(false);
        navigate("/login", { replace: true });
    };

    const pageTitle = pageTitles[location.pathname]
        ?? (location.pathname.startsWith("/user/bills/") ? "Bill Details"
            : location.pathname.startsWith("/zone/meters/") ? "Meter details"
            : location.pathname.startsWith("/enterprise/") ? "Enterprise" : "MDMS");

    return (
        <header className="header">
            {/* Current Page */}
            <div className="header__page">
                <h2>{translateLabel(pageTitle, language)}</h2>
            </div>

            {/* Header Actions */}
            <div className="header__actions">
                <select className="header__language" aria-label={translateLabel("Language", language)} value={language}
                    onChange={(event) => onLanguageChange(event.target.value === "hi" ? "hi" : "en")}>
                    <option value="en">English</option>
                    <option value="hi">हिन्दी</option>
                </select>
                <NotificationBell key={role} role={role} />
                {/* Theme Toggle */}
                <Button
                    variant="outline"
                    size="sm"
                    onClick={onToggleTheme}
                    aria-label={`Switch to ${theme === 'light' ? "dark" : "light"} mode`}
                    title="Toggle Theme"
                >
                    {theme === 'light' ? <Moon size={20} /> : <Sun size={20} />}
                </Button>

                {/* User Profile */}
                <div className="header__user-menu-wrap" ref={userMenuRef}>
                    <button
                        className="header__user"
                        type="button"
                        ref={userButtonRef}
                        aria-label={userMenuOpen ? "Close user menu" : "Open user menu"}
                        aria-expanded={userMenuOpen}
                        aria-controls="header-user-menu"
                        onClick={() => setUserMenuOpen((isOpen) => !isOpen)}
                    >
                        <span className="header__avatar">
                            <UserRound size={18} />
                        </span>

                        <span className="header__user-info">
                            <span className="header__user-name">MDMS User</span>
                            <span className="header__user-role">{translateLabel(role, language)}</span>
                        </span>
                        <ChevronDown className="header__user-chevron" size={15} aria-hidden="true" />
                    </button>

                    {userMenuOpen ? (
                        <div className="header__user-menu" id="header-user-menu" role="group" aria-label="User account options">
                            <button type="button" onClick={() => openUserPage(`${profilePath}?tab=profile`)}>
                                <UserRound size={16} /> {translateLabel("Profile", language)}
                            </button>
                            <button type="button" onClick={() => openUserPage(settingsPath)}>
                                <Settings size={16} /> {translateLabel("Settings", language)}
                            </button>
                            <div className="header__user-menu-divider" />
                            {logoutError ? (
                                <p className="header__user-menu-error" role="alert">{logoutError}</p>
                            ) : null}
                            <button
                                className="header__user-menu-logout"
                                type="button"
                                onClick={() => void handleLogout()}
                                disabled={isLoggingOut}
                            >
                                <LogOut size={16} /> {translateLabel(isLoggingOut ? "Logging out…" : "Log out", language)}
                            </button>
                        </div>
                    ) : null}
                </div>
            </div>
        </header>
    );
}

export default Header;
