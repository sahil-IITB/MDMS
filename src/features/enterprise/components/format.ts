const dateTimeFormatter = new Intl.DateTimeFormat("en-IN", {
    dateStyle: "medium",
    timeStyle: "short",
});
const dateFormatter = new Intl.DateTimeFormat("en-IN", { dateStyle: "medium" });
const numberFormatter = new Intl.NumberFormat("en-IN");

export const formatDateTime = (
    value: string | null | undefined,
): string => (value ? dateTimeFormatter.format(new Date(value)) : "—");

export const formatDate = (
    value: string | null | undefined,
): string => (value ? dateFormatter.format(new Date(value)) : "—");

export const formatNumber = (value: number): string =>
    numberFormatter.format(value);
