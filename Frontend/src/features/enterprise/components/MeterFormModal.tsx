import { useState } from "react";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import Modal from "../../../shared/components/Modal/Modal";
import type {
    EnterpriseUser,
    Meter,
    PagedResult,
    Zone,
} from "../types/enterprise.types";
import { ROLES } from "../types/enterprise.constants";
import { getUsers } from "../services/userService";
import { getAllZones } from "../services/zoneService";
import { useAsync, useDebounce } from "../services/useEnterpriseData";
import { SelectField, TextField } from "./formFields";

export interface MeterFormValues {
    meterNo: string;
    ownerId: string;
    zoneId: string;
    address: string;
    installedOn: string;
    tariff: string;
}

type MeterFormErrors = Partial<Record<keyof MeterFormValues, string>>;

interface MeterFormModalProps {
    meter: Meter | null;
    onClose: () => void;
    onSubmit: (values: MeterFormValues) => Promise<void>;
}

function getErrorMessage(error: unknown): string {
    if (isAxiosError<{
        detail?: string;
        title?: string;
        errors?: Record<string, string[]>;
    }>(error)) {
        const validationError = Object.values(
            error.response?.data?.errors ?? {},
        ).flat()[0];
        return (
            error.response?.data?.detail ??
            validationError ??
            error.response?.data?.title ??
            error.message
        );
    }

    return error instanceof Error ? error.message : "The meter could not be saved.";
}

function validate(values: MeterFormValues, editing: boolean): MeterFormErrors {
    const errors: MeterFormErrors = {};
    if (!editing && values.meterNo.trim().length < 3) {
        errors.meterNo = "Meter ID must be at least 3 characters";
    }
    if (!editing && !values.zoneId) {
        errors.zoneId = "Select a zone";
    }
    if (!editing && !values.ownerId) {
        errors.ownerId = "Select a consumer in the selected zone";
    }
    if (values.address.trim().length < 3) {
        errors.address = "Address must be at least 3 characters";
    }
    if (!editing && !values.installedOn) {
        errors.installedOn = "Installation date is required";
    }
    if (values.tariff.trim().length === 0) {
        errors.tariff = "Tariff is required";
    }
    return errors;
}

export function MeterFormModal({
    meter,
    onClose,
    onSubmit,
}: MeterFormModalProps) {
    const editing = meter !== null;
    const [values, setValues] = useState<MeterFormValues>({
        meterNo: "",
        ownerId: "",
        zoneId: "",
        address: meter?.address ?? "",
        installedOn: "",
        tariff: meter?.tariff ?? "",
    });
    const [errors, setErrors] = useState<MeterFormErrors>({});
    const [saveError, setSaveError] = useState<string | null>(null);
    const [saving, setSaving] = useState(false);
    const [consumerSearch, setConsumerSearch] = useState("");
    const debouncedSearch = useDebounce(consumerSearch);
    const zones = useAsync(getAllZones, []);
    const consumers = useAsync<PagedResult<EnterpriseUser>>(
        () =>
            values.zoneId
                ? getUsers({
                      page: 1,
                      pageSize: 100,
                      sortBy: "Name",
                      sortOrder: "asc",
                      search: debouncedSearch,
                      filters: {
                          role: ROLES.consumer,
                          status: "Active",
                          zoneId: values.zoneId,
                      },
                  })
                : Promise.resolve({ items: [], total: 0 }),
        [values.zoneId, debouncedSearch],
    );

    const setValue =
        (key: keyof MeterFormValues) =>
        (value: string) => {
            setValues((previous) => ({
                ...previous,
                [key]: value,
                ...(key === "zoneId" ? { ownerId: "" } : {}),
            }));
            if (key === "zoneId") {
                setConsumerSearch("");
            }
            setSaveError(null);
        };

    const submit = async () => {
        const nextErrors = validate(values, editing);
        setErrors(nextErrors);
        if (Object.keys(nextErrors).length > 0) {
            return;
        }

        setSaving(true);
        setSaveError(null);
        try {
            await onSubmit(values);
        } catch (error) {
            setSaveError(getErrorMessage(error));
        } finally {
            setSaving(false);
        }
    };

    const zoneOptions = [
        { value: "", label: "Select zone" },
        ...(zones.data ?? [])
            .filter((zone: Zone) => zone.status === "Active")
            .map((zone) => ({
                value: String(zone.id),
                label: zone.name,
            })),
    ];
    const consumerResults = consumers.loading
        ? []
        : consumers.data?.items ?? [];
    const consumerOptions = [
        {
            value: "",
            label: !values.zoneId
                ? "Select a zone first"
                : consumers.loading
                  ? "Loading consumers..."
                  : consumerResults.length > 0
                    ? "Select consumer"
                    : "No active consumers found",
        },
        ...consumerResults.map((consumer) => ({
            value: String(consumer.id),
            label: `${consumer.name} (${consumer.email})`,
        })),
    ];

    return (
        <Modal
            isOpen
            onClose={() => {
                if (!saving) {
                    onClose();
                }
            }}
            title={editing ? `Edit meter ${meter.meterNo}` : "Add meter"}
            width="min(600px, 100%)"
        >
            {!editing ? (
                <div className="ent-form-grid">
                    <TextField
                        label="Meter ID"
                        value={values.meterNo}
                        onChange={setValue("meterNo")}
                        error={errors.meterNo}
                        maxLength={64}
                    />
                    <SelectField
                        label="Zone"
                        value={values.zoneId}
                        onChange={setValue("zoneId")}
                        options={zoneOptions}
                        error={errors.zoneId}
                        helper="Only active zones can receive meters"
                    />
                    <TextField
                        label="Find consumer"
                        value={consumerSearch}
                        onChange={setConsumerSearch}
                        placeholder="Search name or email"
                        full
                    />
                    {consumers.error ? (
                        <div className="ent-error-box" role="alert">
                            <span>Could not load consumers: {consumers.error}</span>
                            <Button
                                variant="secondary"
                                onClick={consumers.reload}
                            >
                                Retry
                            </Button>
                        </div>
                    ) : null}
                    <SelectField
                        label="Consumer"
                        value={values.ownerId}
                        onChange={setValue("ownerId")}
                        options={consumerOptions}
                        error={errors.ownerId}
                        helper={
                            consumers.data && consumers.data.total > 100
                                ? "More than 100 consumers match. Search by name or email to narrow the results."
                                : "Only active consumers assigned to this zone are listed"
                        }
                    />
                    <TextField
                        label="Installation date"
                        type="date"
                        value={values.installedOn}
                        onChange={setValue("installedOn")}
                        error={errors.installedOn}
                    />
                    <TextField
                        label="Address"
                        value={values.address}
                        onChange={setValue("address")}
                        error={errors.address}
                        maxLength={250}
                    />
                    <TextField
                        label="Tariff"
                        value={values.tariff}
                        onChange={setValue("tariff")}
                        error={errors.tariff}
                        maxLength={60}
                    />
                    <p className="ent-field__helper ent-field--full">
                        New meters start with Active status.
                    </p>
                </div>
            ) : (
                <div className="ent-form-grid">
                    <TextField
                        label="Address"
                        value={values.address}
                        onChange={setValue("address")}
                        error={errors.address}
                        maxLength={250}
                    />
                    <TextField
                        label="Tariff"
                        value={values.tariff}
                        onChange={setValue("tariff")}
                        error={errors.tariff}
                        maxLength={60}
                    />
                    <p className="ent-field__helper ent-field--full">
                        Meter ID, owner, zone, installation date, and readings
                        cannot be changed here.
                    </p>
                </div>
            )}
            {zones.error && !editing ? (
                <div className="ent-error-box" role="alert">
                    <span>Could not load zones: {zones.error}</span>
                    <Button variant="secondary" onClick={zones.reload}>
                        Retry
                    </Button>
                </div>
            ) : null}
            {saveError ? (
                <div className="ent-error-box" role="alert">
                    Could not save meter: {saveError}
                </div>
            ) : null}
            <div className="ent-modal-actions">
                <Button variant="secondary" onClick={onClose} disabled={saving}>
                    Cancel
                </Button>
                <Button
                    variant="primary"
                    onClick={() => void submit()}
                    disabled={
                        saving ||
                        (!editing &&
                            (zones.loading ||
                                Boolean(zones.error) ||
                                consumers.loading))
                    }
                >
                    {saving
                        ? "Saving..."
                        : editing
                          ? "Save changes"
                          : "Create meter"}
                </Button>
            </div>
        </Modal>
    );
}
