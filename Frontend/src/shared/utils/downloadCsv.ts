export function downloadCsv(filename: string, headers: string[], rows: Array<Array<string | number>>) {
    const escape = (value: string | number) => {
        const text = String(value);
        const safeText = typeof value === "string" && /^[\s]*[=+@-]|^[\t\r\n]/.test(text)
            ? `'${text}`
            : text;
        return `"${safeText.replace(/"/g, '""')}"`;
    };
    const contents = [headers, ...rows].map((row) => row.map(escape).join(",")).join("\n");
    const url = URL.createObjectURL(new Blob([contents], { type: "text/csv;charset=utf-8" }));
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = filename;
    anchor.click();
    URL.revokeObjectURL(url);
}
