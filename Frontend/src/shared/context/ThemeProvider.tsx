import { useEffect, useLayoutEffect, useState, type ReactNode } from "react";
import { ThemeContext, type Theme } from "./ThemeContext";

const THEME_STORAGE_KEY = "mdms-theme";

interface ThemeProviderProps {
    children: ReactNode;
}

function ThemeProvider({ children }: ThemeProviderProps) {
    const [theme, setTheme] = useState<Theme>(() =>
        window.localStorage.getItem(THEME_STORAGE_KEY) === "dark"
            ? "dark"
            : "light",
    );

    useLayoutEffect(() => {
        document.documentElement.dataset.theme = theme;
        window.localStorage.setItem(THEME_STORAGE_KEY, theme);
    }, [theme]);

    useEffect(() => {
        const syncTheme = (event: StorageEvent) => {
            if (event.storageArea === window.localStorage && event.key === THEME_STORAGE_KEY) {
                setTheme(event.newValue === "dark" ? "dark" : "light");
            }
        };
        window.addEventListener("storage", syncTheme);
        return () => window.removeEventListener("storage", syncTheme);
    }, []);

    const toggleTheme = () => {
        setTheme((prevTheme) => (prevTheme === "light" ? "dark" : "light"));
    };

    return (
        <ThemeContext.Provider value={{ theme, toggleTheme }}>
        {children}
        </ThemeContext.Provider>
    );
}

export default ThemeProvider;