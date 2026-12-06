import { useMemo, useState } from "react";
import { CheckCircle2, Clock3, Users } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import DataTable, { type DataTableColumn } from "../../../shared/components/DataTable/DataTable";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import Pagination from "../../../shared/components/Pagination/Pagination";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import SearchFilter from "../../../shared/components/Search&Filter/Search&filter";
import type { ZoneConsumer } from "../types/zoneAdmin";
import { ZoneShell, Metric, Panel } from "../components/ZoneShared";
import { useZoneData } from "../components/ZoneHooks";
import { PAGE_SIZE } from "../components/ZoneUtils";
import "./ZoneUsers.css";

export function ZoneUsers() {
    const { data: consumers, loading, error } = useZoneData<ZoneConsumer>("zoneConsumers");
    const [search, setSearch] = useState("");
    const [status, setStatus] = useState("");
    const [page, setPage] = useState(1);
    const filtered = useMemo(() => consumers.filter((consumer) => {
        const term = search.trim().toLowerCase();
        return (!term || [consumer.name, consumer.email, consumer.phone]
            .some((value) => value.toLowerCase().includes(term))) &&
            (!status || consumer.status === status);
    }), [consumers, search, status]);
    const pageCount = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    const columns: DataTableColumn<ZoneConsumer>[] = [
        {
            key: "name",
            header: "User",
            accessor: "name",
            sortable: true,
            render: (consumer) => (
                <span className="za-primary-cell">
                    <strong>{consumer.name}</strong>
                    <small>{consumer.email}</small>
                </span>
            )
        },
        { key: "phone", header: "Phone", render: (consumer) => consumer.phone || "—" },
        { key: "accountType", header: "Account type", render: () => "Consumer" },
        { key: "meterCount", header: "Meters", accessor: "meterCount", sortable: true },
        {
            key: "status",
            header: "Status",
            render: (consumer) => (
                <StatusBadge
                    status={consumer.status}
                    variant={consumer.status === "Active" ? "success" : "neutral"}
                />
            )
        }
    ];

    return (
        <ZoneShell>
            <PageHeader
                title="User management"
                description="View consumer accounts assigned to your zone"
            />
            <div className="za-metrics za-metrics--compact">
                <Metric label="Users in zone" value={consumers.length} icon={<Users size={20} />} />
                <Metric
                    label="Active accounts"
                    value={consumers.filter((consumer) => consumer.status === "Active").length}
                    icon={<CheckCircle2 size={20} />}
                    tone="green"
                />
                <Metric
                    label="Inactive accounts"
                    value={consumers.filter((consumer) => consumer.status === "Inactive").length}
                    icon={<Clock3 size={20} />}
                    tone="amber"
                />
            </div>
            <Panel title="Zone users" subtitle="Consumer accounts assigned to your zone">
                <SearchFilter
                    searchValue={search}
                    onSearchChange={(value) => { setSearch(value); setPage(1); }}
                    placeholder="Search name, email, or phone"
                    filters={[{
                        name: "user-status",
                        label: "Status",
                        value: status,
                        onChange: (value) => { setStatus(value); setPage(1); },
                        options: [
                            { value: "Active", label: "Active" },
                            { value: "Inactive", label: "Inactive" }
                        ]
                    }]}
                />
                {error ? (
                    <EmptyState title="Could not load users" description={error} />
                ) : loading ? (
                    <p>Loading users…</p>
                ) : filtered.length ? (
                    <>
                        <DataTable columns={columns} data={rows} rowKey="id" />
                        <div className="za-table-footer">
                            <span>{filtered.length} users</span>
                            <Pagination
                                currentPage={page}
                                totalPages={pageCount}
                                onPageChange={setPage}
                            />
                        </div>
                    </>
                ) : (
                    <EmptyState
                        title="No users found"
                        description="Adjust the search or status filter to see more people."
                    />
                )}
            </Panel>
        </ZoneShell>
    );
}
