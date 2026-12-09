import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import { downloadCsv } from "./ZoneUtils";
import { saveZoneConsumer, type ZoneConsumerInput } from "../services/zoneAdminService";
import type { ZoneConsumer } from "../types/zoneAdmin";

const headers = ["name", "email", "phone"];

type ImportRow = {
    line: number;
    input: ZoneConsumerInput;
    error?: string;
    imported?: boolean;
    setupEmailSent?: boolean;
};

function parseRows(csv: string): string[][] {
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
            } else {
                field += character;
            }
        } else if (character === "," || character === "\n" || character === "\r") {
            row.push(field.trim());
            field = "";
            closed = false;
            if (character !== ",") {
                rows.push(row);
                row = [];
                if (character === "\r" && csv[index + 1] === "\n") {
                    index++;
                }
            }
        } else if (character === '"' && !field && !closed) {
            quoted = true;
        } else if (character === '"' || closed) {
            throw new Error(`Invalid quoting in CSV record ${rows.length + 1}.`);
        } else {
            field += character;
        }
    }
    if (quoted) {
        throw new Error(`Unclosed quote in CSV record ${rows.length + 1}.`);
    }
    if (row.length || field || closed) {
        rows.push([...row, field.trim()]);
    }
    return rows;
}
export default function ZoneConsumerImport({ consumers, onSaved, close }: {
    consumers: ZoneConsumer[];
    onSaved: () => void;
    close: () => void;
}) {
    const { t } = useAppLanguage();
    const [rows, setRows] = useState<ImportRow[]>([]);
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);
    const [reading, setReading] = useState(false);

    const existingEmails = new Set(consumers.map((consumer) => consumer.email.toLowerCase()));

    const preview = async (file?: File) => {
        setRows([]);
        setError("");
        if (!file) return;
        setReading(true);
        try {
            if (file.size > 256_000) {
                throw new Error("Choose a CSV file smaller than 256 KB.");
            }
            const [header, ...data] = parseRows((await file.text()).replace(/^\uFEFF/, ""));
            if (header?.join(",").toLowerCase() !== headers.join(",").toLowerCase()) {
                throw new Error("Use the column names and order from the CSV template.");
            }
            const populated = data.map((cells, index) => ({ cells, line: index + 2 }))
                .filter(({ cells }) => cells.some(Boolean));
            if (!populated.length || populated.length > 100) {
                throw new Error("Include between 1 and 100 customer records.");
            }
            const known = new Set(existingEmails);
            setRows(populated.map(({ cells, line }) => {
                const [name = "", email = "", phone = ""] = cells;
                const errors = [] as string[];
                if (cells.length !== headers.length) {
                    errors.push("Expected three columns.");
                }
                if (!name || name.length > 140) {
                    errors.push("Enter a name up to 140 characters.");
                }
                if (!email || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) || email.length > 256) {
                    errors.push("Enter a valid email address.");
                } else if (known.has(email.toLowerCase())) {
                    errors.push("A customer with this email already exists.");
                }
                if (!phone || phone.length > 40) {
                    errors.push("Enter a phone number up to 40 characters.");
                }
                known.add(email.toLowerCase());
                return {
                    line,
                    input: { name: name.trim(), email: email.trim(), phone: phone.trim() },
                    error: errors.join(" ") || undefined,
                };
            }));
        } catch (failure) {
            setError(failure instanceof Error && failure.name !== "AxiosError"
                ? failure.message : "Could not validate the CSV against the customer list.");
        } finally {
            setReading(false);
        }
    };

    const confirm = async () => {
        setSaving(true);
        let imported = 0;
        for (const row of rows) {
            try {
                const { credentialsSent } = await saveZoneConsumer(row.input);
                imported++;
                setRows((current) => current.map((item) => item.line === row.line
                    ? { ...item, imported: true, setupEmailSent: credentialsSent } : item));
            } catch {
                setRows((current) => current.map((item) => item.line === row.line
                    ? { ...item, error: "The API could not add this customer. Check its details and email." } : item));
            }
        }
        if (imported) {
            onSaved();
        }
        setSaving(false);
    };

    return (
        <div className="za-form">
            <Button type="button" variant="outline" onClick={() => downloadCsv("customer-import-template.csv", headers, [])}>
                Download CSV template
            </Button>
            <label className="za-field">
                <span>Customer CSV</span>
                <input type="file" accept=".csv,text/csv" disabled={reading || saving}
                    onChange={(event) => {
                        const file = event.target.files?.[0];
                        event.target.value = "";
                        void preview(file);
                    }} />
            </label>
            {error && <p role="alert">{t(error)}</p>}
            {!!rows.length && (
                <table>
                    <thead>
                        <tr>
                            <th>Record</th>
                            <th>{t("Name")}</th>
                            <th>{t("Email")}</th>
                            <th>Result</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map((row) => (
                            <tr key={row.line}>
                                <td>{row.line}</td>
                                <td>{row.input.name}</td>
                                <td>{row.input.email}</td>
                                <td>{t(row.error ?? (row.imported ? row.setupEmailSent ? "Imported and setup email sent" : "Imported, email delivery failed" : "Ready"))}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            )}
            <div className="za-form__actions">
                <Button type="button" variant="secondary" onClick={close} disabled={saving}>
                    Close
                </Button>
                <Button type="button"
                    disabled={reading || saving || !rows.length || rows.some((row) => row.error || row.imported)}
                    onClick={() => void confirm()}>
                    {saving ? "Importing…" : "Confirm import"}
                </Button>
            </div>
        </div>
    );
}