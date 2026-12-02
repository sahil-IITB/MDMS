export const PAGE_SIZE = 8;

export function downloadCsv(filename: string, headers: string[], rows: Array<Array<string | number>>) {
    const escape = (value: string | number) => `"${String(value).replace(/"/g, '""')}"`;
    const contents = [headers, ...rows].map((row) => row.map(escape).join(",")).join("\n");
    const url = URL.createObjectURL(new Blob([contents], { type: "text/csv;charset=utf-8" }));
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = filename;
    anchor.click();
    URL.revokeObjectURL(url);
}

export function formatNumber(value: number) {
    return new Intl.NumberFormat("en-IN", { maximumFractionDigits: 1 }).format(value);
}
