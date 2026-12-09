export function formatDateTime(value: string | null | undefined, locale = "en-IN") {
    return value ? new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeStyle: "short" }).format(new Date(value)) : "—";
}

export function formatDate(value: string | null | undefined, locale = "en-IN") {
    return value ? new Intl.DateTimeFormat(locale, { dateStyle: "medium" }).format(new Date(value)) : "—";
}

export function formatNumber(value: number, locale = "en-IN") {
    return new Intl.NumberFormat(locale).format(value);
}
