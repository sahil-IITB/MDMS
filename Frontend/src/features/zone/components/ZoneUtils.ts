export const PAGE_SIZE = 8;

export { downloadCsv } from "../../../shared/utils/downloadCsv";

export function formatNumber(value: number) {
    return new Intl.NumberFormat("en-IN", { maximumFractionDigits: 1 }).format(value);
}
