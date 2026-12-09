import { useState } from "react";
import { isAxiosError } from "axios";
import Button from "../../../shared/components/Button/Button";
import Modal from "../../../shared/components/Modal/Modal";
import type { EnterpriseUser, Zone } from "../types/enterprise.types";
import { SelectField, TextField } from "./formFields";
import { validateZone, type ZoneErrors, type ZoneFormValues } from "./zoneValidation";

interface ZoneFormModalProps {
    zone: Zone | null;
    admins: EnterpriseUser[];
    onClose: () => void;
    onSubmit: (values: ZoneFormValues) => Promise<void>;
}

export function ZoneFormModal({
    zone,
    admins,
    onClose,
    onSubmit,
}: ZoneFormModalProps) {
    const [values, setValues] = useState<ZoneFormValues>({
        name: zone?.name ?? "",
        adminId: zone?.adminId != null ? String(zone.adminId) : zone ? "" : "new",
        adminName: "",
        adminEmail: "",
        location: zone?.location ?? "",
        pincode: zone?.pincode ?? "",
        description: zone?.description ?? "",
        latitude: zone?.latitude?.toString() ?? "",
        longitude: zone?.longitude?.toString() ?? "",
    });
    const [errors, setErrors] = useState<ZoneErrors>({});
    const [saving, setSaving] = useState(false);
    const [submitError, setSubmitError] = useState<string | null>(null);

    const setValue = (key: keyof ZoneFormValues) => (value: string) => {
        setValues((previous) => ({ ...previous, [key]: value }));
        setSubmitError(null);
    };

    const submit = async () => {
        const nextErrors = validateZone(values);
        setErrors(nextErrors);
        if (Object.keys(nextErrors).length > 0) {
            return;
        }

        setSaving(true);
        setSubmitError(null);
        try {
            await onSubmit(values);
        } catch (error) {
            if (isAxiosError<{ detail?: string; title?: string }>(error)) {
                setSubmitError(
                    error.response?.data?.detail ??
                        error.response?.data?.title ??
                        error.message,
                );
            } else {
                setSubmitError(
                    error instanceof Error
                        ? error.message
                        : "The zone could not be saved.",
                );
            }
        } finally {
            setSaving(false);
        }
    };

    const adminOptions = [
        { value: "", label: "Select admin" },
        ...(!zone ? [{ value: "new", label: "Create a new Zone Admin" }] : []),
        ...admins
            .filter(
                (admin) =>
                    admin.status === "Active" &&
                    (admin.zoneId == null ||
                        (zone != null &&
                            String(admin.zoneId) === String(zone.id))),
            )
            .map((admin) => ({
            value: String(admin.id),
            label: admin.name,
            })),
    ];

    return (
        <Modal
            isOpen
            onClose={onClose}
            title={zone ? "Edit zone" : "Add zone"}
            width="min(600px, 100%)"
        >
            <div className="ent-form-grid">
                <TextField
                    label="Zone name"
                    value={values.name}
                    onChange={setValue("name")}
                    error={errors.name}
                    required
                />
                <SelectField
                    label="Admin"
                    value={values.adminId}
                    onChange={setValue("adminId")}
                    options={adminOptions}
                    error={errors.adminId}
                    required
                />
                {values.adminId === "new" && <>
                    <TextField label="Admin name" value={values.adminName} onChange={setValue("adminName")} error={errors.adminName} maxLength={140} required />
                    <TextField label="Admin email" type="email" value={values.adminEmail} onChange={setValue("adminEmail")} error={errors.adminEmail} maxLength={256} required />
                </>}
                <TextField
                    label="Location"
                    value={values.location}
                    onChange={setValue("location")}
                    error={errors.location}
                    required
                />
                <TextField
                    label="Pincode"
                    value={values.pincode}
                    onChange={setValue("pincode")}
                    error={errors.pincode}
                    maxLength={6}
                    helper="6-digit pincode"
                    required
                />
                <TextField label="Latitude" value={values.latitude} onChange={setValue("latitude")} error={errors.latitude} />
                <TextField label="Longitude" value={values.longitude} onChange={setValue("longitude")} error={errors.longitude} />
                <TextField
                    label="Description"
                    value={values.description}
                    onChange={setValue("description")}
                    error={errors.description}
                    multiline
                    maxLength={200}
                    full
                />
            </div>
            {submitError ? (
                <p className="ent-error-box" role="alert">
                    {submitError}
                </p>
            ) : null}
            <div className="ent-modal-actions">
                <Button variant="secondary" onClick={onClose} disabled={saving}>
                    Cancel
                </Button>
                <Button variant="primary" onClick={() => void submit()} disabled={saving}>
                    {saving
                        ? "Saving..."
                        : zone
                          ? "Save changes"
                          : "Create zone"}
                </Button>
            </div>
        </Modal>
    );
}
