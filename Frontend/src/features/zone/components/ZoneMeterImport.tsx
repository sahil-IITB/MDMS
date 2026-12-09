import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import { downloadCsv } from "./ZoneUtils";
import { getUnavailableMeterNumbers, saveZoneMeter, type ZoneMeterInput } from "../services/zoneAdminService";
import type { ZoneConsumer } from "../types/zoneAdmin";

const headers = ["meterNumber", "email", "address", "meterType", "tariffPlan"];
type ImportRow = { line: number; input: ZoneMeterInput; error?: string; imported?: boolean };

function parseRows(csv: string) {
    const rows: string[][] = [];
    let row: string[] = [];
    let field = "";
    let quoted = false;
    let closed = false;
    for (let index = 0; index < csv.length; index++) {
        const character = csv[index];
        if (quoted) {
            if (character === '"' && csv[index + 1] === '"') {
                field += '"';
                index++;
            } else if (character === '"') {
                quoted = false;
                closed = true;
            } else field += character;
        } else if (character === "," || character === "\n" || character === "\r") {
            row.push(field.trim());
            field = "";
            closed = false;
            if (character !== ",") {
                rows.push(row);
                row = [];
                if (character === "\r" && csv[index + 1] === "\n") index++;
            }
        } else if (character === '"' && !field && !closed) {
            quoted = true;
        } else if (character === '"' || closed) {
            throw new Error(`Invalid quoting in CSV record ${rows.length + 1}.`);
        } else field += character;
    }
    if (quoted) throw new Error(`Unclosed quote in CSV record ${rows.length + 1}.`);
    if (row.length || field || closed) rows.push([...row, field.trim()]);
    return rows;
}

export default function ZoneMeterImport({ customers, tariffPlans, onSaved, close }: {
    customers: ZoneConsumer[];
    tariffPlans: string[];
    onSaved: () => void;
    close: () => void;
}) {
    const { t } = useAppLanguage();
    const [rows, setRows] = useState<ImportRow[]>([]);
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);
    const [reading, setReading] = useState(false);

    const preview = async (file?: File) => {
        setRows([]);
        setError("");
        if (!file) return;
        setReading(true);
        try {
            if (file.size > 256_000) throw new Error("Choose a CSV file smaller than 256 KB.");
            const [header, ...data] = parseRows((await file.text()).replace(/^\uFEFF/, ""));
            if (header?.join(",").toLowerCase() !== headers.join(",").toLowerCase()) {
                throw new Error("Use the column names and order from the CSV template.");
            }
            const populated = data.map((cells, index) => ({ cells, line: index + 2 }))
                .filter(({ cells }) => cells.some(Boolean));
            if (!populated.length || populated.length > 100) throw new Error("Include between 1 and 100 meter records.");
            const numbers = populated.map(({ cells }) => cells[0]).filter((number) => !!number && number.length <= 80);
            const known = new Set(numbers.length ? await getUnavailableMeterNumbers(numbers) : []);
            setRows(populated.map(({ cells, line }) => {
                const [meterNumber = "", email = "", address = "", type = "", tariffPlan = ""] = cells;
                const meterType = type === "Prepaid meter" ? "Prepaid meter" : "Smart meter";
                const owner = customers.find((customer) => customer.status === "Active" && customer.email.toLowerCase() === email.toLowerCase());
                const errors = [];
                if (cells.length !== headers.length) errors.push("Expected five columns.");
                if (!meterNumber || meterNumber.length > 80) errors.push("Enter a meter number up to 80 characters.");
                if (known.has(meterNumber.toLowerCase())) errors.push("Duplicate meter number.");
                if (!owner) errors.push("Choose an active customer in this zone.");
                if (!address || address.length > 300) errors.push("Enter an address up to 300 characters.");
                if (type !== meterType) errors.push("Choose Smart meter or Prepaid meter.");
                if (!tariffPlans.includes(tariffPlan)) errors.push("Choose an available tariff plan.");
                known.add(meterNumber.toLowerCase());
                return { line, input: { meterNumber, customer: owner?.name ?? "", email, address, meterType, tariffPlan },
                    error: errors.join(" ") || undefined };
            }));
        } catch (failure) {
            setError(failure instanceof Error && failure.name !== "AxiosError" ? failure.message : "Could not validate the CSV against the meter inventory.");
        } finally {
            setReading(false);
        }
    };

    const confirm = async () => {
        setSaving(true);
        let imported = 0;
        for (const row of rows) {
            try {
                await saveZoneMeter(row.input);
                imported++;
                setRows((current) => current.map((item) => item.line === row.line ? { ...item, imported: true } : item));
            } catch {
                setRows((current) => current.map((item) => item.line === row.line
                    ? { ...item, error: "The API could not add this meter. Check its details and meter number." } : item));
            }
        }
        if (imported) onSaved();
        setSaving(false);
    };

    return <div className="za-form">
        <Button type="button" variant="outline" onClick={() => downloadCsv("meter-import-template.csv", headers, [])}>Download CSV template</Button>
        <label className="za-field"><span>Meter CSV</span><input type="file" accept=".csv,text/csv" disabled={reading || saving}
            onChange={(event) => {
                const file = event.target.files?.[0];
                event.target.value = "";
                void preview(file);
            }} /></label>
        {error && <p role="alert">{error}</p>}
        {!!rows.length && <table>
            <thead><tr><th>Record</th><th>{t("Meter")}</th><th>Owner email</th><th>Result</th></tr></thead>
            <tbody>{rows.map((row) => <tr key={row.line}><td>{row.line}</td><td>{row.input.meterNumber}</td>
                <td>{row.input.email}</td><td>{row.error ?? (row.imported ? "Imported" : "Ready")}</td></tr>)}</tbody>
        </table>}
        <div className="za-form__actions">
            <Button type="button" variant="secondary" onClick={close} disabled={saving}>Close</Button>
            <Button type="button" disabled={reading || saving || !rows.length || rows.some((row) => row.error || row.imported)}
                onClick={() => void confirm()}>{saving ? "Importing…" : "Confirm import"}</Button>
        </div>
    </div>;
}
