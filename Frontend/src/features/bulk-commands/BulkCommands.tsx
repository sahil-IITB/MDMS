import { useEffect, useState, type FormEvent } from "react";
import { useSearchParams } from "react-router-dom";
import axios from "axios";
import backendApi, { getBackendCsrfToken } from "../../services/backendApi";
import Button from "../../shared/components/Button/Button";
import DataTable, { type DataTableColumn } from "../../shared/components/DataTable/DataTable";
import FormField from "../../shared/components/FormField/FormField";
import Pagination from "../../shared/components/Pagination/Pagination";
import PageHeader from "../../shared/components/PageHeader";
import StatusBadge from "../../shared/components/StatusBadge/StatusBadge";
import { useAppLanguage } from "../../shared/layout/LanguageContext";
import "./BulkCommands.css";

type CommandType = "PingMeter" | "RequestLatestReading";
type Meter = { id: string; meterNumber: string };
type Result = { id: string; meterNumber: string; status: string; result: string | null; completedAt: string | null };
type Summary = { id: string; type: CommandType; createdAt: string; status: string; total: number; succeeded: number; failed: number };

const commandLabels: Record<CommandType, string> = {
    PingMeter: "Ping meter",
    RequestLatestReading: "Request latest reading",
};

function errorMessage(error: unknown, fallback: string) {
    return axios.isAxiosError<{ detail?: string }>(error) ? error.response?.data.detail ?? fallback : fallback;
}

export default function BulkCommands() {
    const { locale, t } = useAppLanguage();
    const [params, setParams] = useSearchParams();
    const requestId = params.get("request");
    const [type, setType] = useState<CommandType>("PingMeter");
    const [search, setSearch] = useState("");
    const [meterPage, setMeterPage] = useState(1);
    const [resultPage, setResultPage] = useState(1);
    const [meters, setMeters] = useState<Meter[]>([]);
    const [selected, setSelected] = useState<string[]>([]);
    const [requests, setRequests] = useState<Summary[]>([]);
    const [details, setDetails] = useState<{ summary: Summary; items: Result[] }>();
    const [revision, setRevision] = useState(0);
    const [sending, setSending] = useState(false);
    const [loadedSearch, setLoadedSearch] = useState<string>();
    const [meterError, setMeterError] = useState("");
    const [statusError, setStatusError] = useState("");
    const [submitError, setSubmitError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const timer = window.setTimeout(() => {
            backendApi.get<Meter[]>("/meter-commands/meters", { params: { search }, signal: controller.signal })
                .then(response => {
                    setMeters(response.data);
                    setMeterError("");
                    setLoadedSearch(search);
                })
                .catch(error => {
                    if (!axios.isCancel(error)) {
                        setMeterError("Could not load eligible meters.");
                        setLoadedSearch(search);
                        setMeters([]);
                    }
                });
        }, 180);
        return () => { window.clearTimeout(timer); controller.abort(); };
    }, [search]);

    useEffect(() => {
        const controller = new AbortController();
        const config = { signal: controller.signal };
        const load = async () => {
            try {
                const list = await backendApi.get<Summary[]>("/meter-commands", config);
                const result = requestId ? await Promise.all([
                    backendApi.get<Summary>(`/meter-commands/${encodeURIComponent(requestId)}`, config),
                    backendApi.get<Result[]>(`/meter-commands/${encodeURIComponent(requestId)}/commands`, config),
                ]) : undefined;
                setRequests(list.data);
                if (result) setDetails({ summary: result[0].data, items: result[1].data });
                setStatusError("");
            } catch (error) {
                if (!axios.isCancel(error)) setStatusError("Could not load command status.");
            }
        };
        void load();
        return () => controller.abort();
    }, [requestId, revision]);

    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (sending) return;
        if (selected.length === 0) {
            setSubmitError("Select at least one meter.");
            return;
        }
        setSending(true);
        setSubmitError("");
        try {
            const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
            const response = await backendApi.post<{ id: string }>("/meter-commands/bulk", { type, meterIds: selected }, { headers });
            setSelected([]);
            setResultPage(1);
            setParams({ request: response.data.id });
        } catch (error) {
            setSubmitError(errorMessage(error, "Could not submit the bulk command."));
        } finally {
            setSending(false);
        }
    };

    const result = details?.summary.id === requestId ? details : undefined;
    const metersPerPage = 12;
    const resultsPerPage = 8;
    const visibleMeters = loadedSearch === search
        ? meters.slice((meterPage - 1) * metersPerPage, meterPage * metersPerPage)
        : [];
    const timestamp = new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeStyle: "short" });
    const columns: DataTableColumn<Result>[] = [
        { key: "meterNumber", header: "Meter", accessor: "meterNumber" },
        { key: "status", header: "Status", render: item => <StatusBadge status={item.status} /> },
        { key: "result", header: "Result", render: item => item.result ?? "—" },
        { key: "completedAt", header: "Completed at", render: item => item.completedAt ? timestamp.format(new Date(item.completedAt)) : "—" },
    ];

    return (
        <div className="bulk-commands">
            <PageHeader title="Bulk meter commands" />
            <form className="bulk-commands__panel" onSubmit={submit}>
                <div className="bulk-commands__filters">
                    <FormField label="Command" name="meter-command-type" value={type}
                        onChange={value => setType(value === "PingMeter" ? "PingMeter" : "RequestLatestReading")}
                        options={Object.entries(commandLabels).map(([value, label]) => ({ value, label }))} />
                    <FormField label="Search meters" name="meter-command-search" value={search} onChange={value => { setSearch(value); setMeterPage(1); }} />
                </div>
                {loadedSearch === search && meterError && <p role="alert">{t(meterError)}</p>}
                <fieldset className="bulk-commands__meters" disabled={sending}>
                    <legend>{t("Meters")}</legend>
                    {loadedSearch !== search && <span>{t("Loading...")}</span>}
                    {loadedSearch === search && meters.length === 0 && !meterError && <span>{t("No eligible meters found.")}</span>}
                    {visibleMeters.map(meter => (
                        <label key={meter.id}>
                            <input type="checkbox" checked={selected.includes(meter.id)}
                                disabled={selected.length === 100 && !selected.includes(meter.id)}
                                onChange={event => {
                                    setSubmitError("");
                                    setSelected(ids => event.target.checked ? [...ids, meter.id] : ids.filter(id => id !== meter.id));
                                }} />
                            {meter.meterNumber}
                        </label>
                    ))}
                </fieldset>
                {loadedSearch === search && <Pagination currentPage={meterPage} totalPages={Math.ceil(meters.length / metersPerPage)}
                    onPageChange={setMeterPage} />}
                <div className="bulk-commands__actions">
                    <span>{t("{count} meters selected", { count: selected.length })}</span>
                    <Button variant="outline" onClick={() => setSelected([])} disabled={sending || !selected.length}>Clear</Button>
                    <Button type="submit" disabled={sending}>{sending ? "Submitting…" : "Submit command"}</Button>
                </div>
                {submitError && <p role="alert">{t(submitError)}</p>}
            </form>
            <section className="bulk-commands__panel">
                <div className="bulk-commands__actions">
                    <h2>{t("Command status")}</h2>
                    <Button variant="outline" onClick={() => setRevision(value => value + 1)}>Refresh</Button>
                </div>
                <FormField label="Recent requests" name="bulk-command-request" value={requestId ?? ""}
                    onChange={value => { setResultPage(1); setParams(value ? { request: value } : {}); }} options={[
                        { value: "", label: "Select a request" },
                        ...requests.map(request => ({
                            value: request.id,
                            label: `${timestamp.format(new Date(request.createdAt))} · ${t(commandLabels[request.type])} · ${request.id.slice(0, 8)}`,
                        })),
                    ]} />
                {statusError && <p role="alert">{t(statusError)}</p>}
                {result && <>
                    <div className="bulk-commands__actions">
                        <StatusBadge status={result.summary.status} />
                        <span>{t("{succeeded} succeeded, {failed} failed, {total} total", result.summary)}</span>
                    </div>
                    <DataTable columns={columns} data={result.items.slice((resultPage - 1) * resultsPerPage, resultPage * resultsPerPage)} rowKey="id" />
                    <Pagination currentPage={resultPage} totalPages={Math.ceil(result.items.length / resultsPerPage)}
                        onPageChange={setResultPage} />
                </>}
            </section>
        </div>
    );
}
