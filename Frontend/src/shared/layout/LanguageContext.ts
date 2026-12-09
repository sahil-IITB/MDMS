import { createContext, useContext } from "react";
import { translateLabel, type AppLanguage } from "./i18n";

export const LanguageContext = createContext<AppLanguage>("en");

export function useAppLanguage() {
    const language = useContext(LanguageContext);
    return {
        locale: language === "hi" ? "hi-IN" : "en-IN",
        t: (label: string, values?: Record<string, string | number>) => {
            const translated = translateLabel(label, language);
            return values ? translated.replace(/\{(\w+)\}/g, (match, key: string) => String(values[key] ?? match)) : translated;
        },
    };
}
