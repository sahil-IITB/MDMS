import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import Modal from "../../../shared/components/Modal/Modal";
import type { EnterpriseUser, Zone } from "../types/enterprise.types";
import { SelectField, TextField } from "./formFields";
import { validateZone, type ZoneErrors, type ZoneFormValues } from "./zoneValidation";
import "./enterprise.css";

interface ZoneFormModalProps {
    zone: Zone | null;
    admins: EnterpriseUser[];
    onClose: () => void;
}

export function ZoneFormModal({
    zone,
    admins,
    onClose,
}: ZoneFormModalProps) {
    const [values, setValues] = useState<ZoneFormValues>({
        name: zone?.name ?? "",
        adminId: zone?.adminId != null ? String(zone.adminId) : "",
        location: zone?.location ?? "",
        pincode: zone?.pincode ?? "",
        description: zone?.description ?? "",
    });
    const [errors, setErrors] = useState<ZoneErrors>({});
    const [passed, setPassed] = useState(false);

    const setValue = (key: keyof ZoneFormValues) => (value: string) => {
        setValues((previous) => ({ ...previous, [key]: value }));
        setPassed(false);
    };

    const submit = () => {
        const nextErrors = validateZone(values);
        setErrors(nextErrors);
        setPassed(Object.keys(nextErrors).length === 0);
    };

    const adminOptions = [
        { value: "", label: "Select admin" },
        ...admins.map((admin) => ({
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
                />
                <SelectField
                    label="Admin"
                    value={values.adminId}
                    onChange={setValue("adminId")}
                    options={adminOptions}
                    error={errors.adminId}
                />
                <TextField
                    label="Location"
                    value={values.location}
                    onChange={setValue("location")}
                    error={errors.location}
                />
                <TextField
                    label="Pincode"
                    value={values.pincode}
                    onChange={setValue("pincode")}
                    error={errors.pincode}
                    maxLength={6}
                    helper="6-digit pincode"
                />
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
            {passed ? (
                <p className="ent-banner" role="status">
                    All fields are valid. Saving will be enabled in a later phase.
                </p>
            ) : null}
            <div className="ent-modal-actions">
                <Button variant="secondary" onClick={onClose}>
                    {passed ? "Close" : "Cancel"}
                </Button>
                <Button variant="primary" onClick={submit}>
                    {zone ? "Save changes" : "Create zone"}
                </Button>
            </div>
        </Modal>
    );
}
