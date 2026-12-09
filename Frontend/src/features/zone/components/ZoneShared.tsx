import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import type { ReactNode } from "react";

export function ZoneShell({ children, className = "" }: { children: ReactNode; className?: string }) {
    return <div className={`zone-page ${className}`.trim()}>{children}</div>;
}

export function Metric({ label, value, icon, tone = "blue", footnote }: { label: string; value: ReactNode; icon: ReactNode; tone?: string; footnote?: string }) {
    const { t } = useAppLanguage();
    return (
        <div className="za-metric">
            <div className={`za-metric__icon za-metric__icon--${tone}`}>{icon}</div>
            <div className="za-metric__body"><span>{t(label)}</span><strong>{value}</strong>{footnote && <small>{t(footnote)}</small>}</div>
        </div>
    );
}

export function Panel({ title, subtitle, action, children, className = "" }: { title: string; subtitle?: string; action?: ReactNode; children: ReactNode; className?: string }) {
    const { t } = useAppLanguage();
    return <section className={`za-panel ${className}`.trim()}><header className="za-panel__header"><div><h2>{t(title)}</h2>{subtitle && <p>{t(subtitle)}</p>}</div>{action}</header>{children}</section>;
}

