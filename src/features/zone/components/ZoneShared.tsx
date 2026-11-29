import type { ReactNode } from "react";

export function ZoneShell({ children, className = "" }: { children: ReactNode; className?: string }) {
    return <div className={`zone-page ${className}`.trim()}>{children}</div>;
}

export function Metric({ label, value, icon, tone = "blue", footnote }: { label: string; value: ReactNode; icon: ReactNode; tone?: string; footnote?: string }) {
    return (
        <div className="za-metric">
            <div className={`za-metric__icon za-metric__icon--${tone}`}>{icon}</div>
            <div className="za-metric__body"><span>{label}</span><strong>{value}</strong>{footnote && <small>{footnote}</small>}</div>
        </div>
    );
}

export function Panel({ title, subtitle, action, children, className = "" }: { title: string; subtitle?: string; action?: ReactNode; children: ReactNode; className?: string }) {
    return <section className={`za-panel ${className}`.trim()}><header className="za-panel__header"><div><h2>{title}</h2>{subtitle && <p>{subtitle}</p>}</div>{action}</header>{children}</section>;
}

