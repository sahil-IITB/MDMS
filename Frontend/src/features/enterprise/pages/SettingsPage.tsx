import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState } from "react";
import Button from "../../../shared/components/Button/Button";
import Loader from "../../../shared/components/Loader/Loader";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import { SelectField, TextField, ToggleField } from "../components/formFields";
import { useAsync } from "../services/useEnterpriseData";
import {
    getEnterpriseSettings,
    saveEnterpriseSettings,
} from "../services/settingsService";
import type { Option } from "../types/enterprise.constants";
import type { EnterpriseSettings } from "../types/enterprise.types";
import "./SettingsPage.css";

const TIME_ZONES: Option[] = [
    { value: "Asia/Kolkata", label: "India Standard Time (Asia/Kolkata)" },
    { value: "Asia/Dubai", label: "Gulf Standard Time (Asia/Dubai)" },
    { value: "UTC", label: "UTC" },
];
const LANGUAGES: Option[] = [
    { value: "en", label: "English" },
    { value: "en-IN", label: "English (India)" },
    { value: "hi", label: "Hindi" },
    { value: "kn", label: "Kannada" },
];
const CURRENCIES: Option[] = [
    { value: "INR", label: "INR (Indian Rupee)" },
    { value: "USD", label: "USD (US Dollar)" },
];

const displayNumber = (value: number): string | number =>
    Number.isNaN(value) ? "" : value;
const parseNumber = (value: string): number =>
    value === "" ? Number.NaN : Number(value);

function validate(settings: EnterpriseSettings): Record<string, string> {
    const errors: Record<string, string> = {};
    const validateRange = (
        key: string,
        value: number,
        min: number,
        max: number,
        label: string,
    ) => {
        if (!Number.isInteger(value) || value < min || value > max) {
            errors[key] = `${label} must be a whole number between ${min} and ${max}`;
        }
    };

    validateRange(
        "meterReadingsMonths",
        settings.dataRetention.meterReadingsMonths,
        1,
        120,
        "Meter readings retention",
    );
    validateRange(
        "billsYears",
        settings.dataRetention.billsYears,
        1,
        10,
        "Bill retention",
    );
    validateRange(
        "autoLogoutMinutes",
        settings.policies.autoLogoutMinutes,
        5,
        120,
        "Auto-logout timer",
    );
    validateRange(
        "auditLogRetentionDays",
        settings.policies.auditLogRetentionDays,
        30,
        3650,
        "Audit-log retention",
    );

    return errors;
}

function SettingsForm({ initial }: { initial: EnterpriseSettings }) {
    const { t } = useAppLanguage();
    const [form, setForm] = useState<EnterpriseSettings>(initial);
    const [savedSettings, setSavedSettings] = useState(initial);
    const [errors, setErrors] = useState<Record<string, string>>({});
    const [passed, setPassed] = useState(false);
    const [saving, setSaving] = useState(false);
    const [saveError, setSaveError] = useState<string | null>(null);

    const updateForm = (
        update: (previous: EnterpriseSettings) => EnterpriseSettings,
    ) => {
        setForm(update);
        setPassed(false);
    };

    const save = async () => {
        const nextErrors = validate(form);
        setErrors(nextErrors);
        setPassed(false);
        setSaveError(null);
        if (Object.keys(nextErrors).length > 0) {
            return;
        }

        setSaving(true);
        try {
            const result = await saveEnterpriseSettings(form);
            setForm(result);
            setSavedSettings(result);
            setPassed(true);
        } catch (error: unknown) {
            setSaveError(
                error instanceof Error ? error.message : "Could not save settings.",
            );
        } finally {
            setSaving(false);
        }
    };

    const reset = () => {
        setForm(savedSettings);
        setErrors({});
        setPassed(false);
        setSaveError(null);
    };

    return (
        <>
            <section className="ent-card">
                <h3>Data retention</h3>
                <div className="ent-form-grid">
                    <TextField
                        label="Meter readings retention (months)"
                        type="number"
                        value={displayNumber(
                            form.dataRetention.meterReadingsMonths,
                        )}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                dataRetention: {
                                    ...previous.dataRetention,
                                    meterReadingsMonths: parseNumber(value),
                                },
                            }))
                        }
                        error={errors.meterReadingsMonths}
                    />
                    <TextField
                        label="Bill retention (years)"
                        type="number"
                        value={displayNumber(form.dataRetention.billsYears)}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                dataRetention: {
                                    ...previous.dataRetention,
                                    billsYears: parseNumber(value),
                                },
                            }))
                        }
                        error={errors.billsYears}
                    />
                </div>
            </section>

            <section className="ent-card">
                <h3>Policies and rules</h3>
                <div className="ent-form-grid">
                    <TextField
                        label="Auto-logout timer (minutes)"
                        type="number"
                        value={displayNumber(form.policies.autoLogoutMinutes)}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                policies: {
                                    ...previous.policies,
                                    autoLogoutMinutes: parseNumber(value),
                                },
                            }))
                        }
                        error={errors.autoLogoutMinutes}
                    />
                    <TextField
                        label="Audit-log retention (days)"
                        type="number"
                        value={displayNumber(
                            form.policies.auditLogRetentionDays,
                        )}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                policies: {
                                    ...previous.policies,
                                    auditLogRetentionDays: parseNumber(value),
                                },
                            }))
                        }
                        error={errors.auditLogRetentionDays}
                    />
                </div>
            </section>

            <section className="ent-card">
                <h3>Localisation</h3>
                <div className="ent-form-grid">
                    <SelectField
                        label="Time zone"
                        value={form.localisation.timeZone}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                localisation: {
                                    ...previous.localisation,
                                    timeZone: value,
                                },
                            }))
                        }
                        options={TIME_ZONES}
                    />
                    <SelectField
                        label="Default language"
                        value={form.localisation.defaultLanguage}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                localisation: {
                                    ...previous.localisation,
                                    defaultLanguage: value,
                                },
                            }))
                        }
                        options={LANGUAGES}
                    />
                    <SelectField
                        label="Currency"
                        value={form.localisation.currency}
                        onChange={(value) =>
                            updateForm((previous) => ({
                                ...previous,
                                localisation: {
                                    ...previous.localisation,
                                    currency: value,
                                },
                            }))
                        }
                        options={CURRENCIES}
                    />
                </div>
            </section>

            <section className="ent-card">
                <h3>Notification defaults</h3>
                <ToggleField
                    label="Email notifications"
                    checked={form.notifications.emailEnabled}
                    onChange={(checked) =>
                        updateForm((previous) => ({
                            ...previous,
                            notifications: {
                                ...previous.notifications,
                                emailEnabled: checked,
                            },
                        }))
                    }
                />
                <ToggleField
                    label="SMS notifications"
                    checked={form.notifications.smsEnabled}
                    onChange={(checked) =>
                        updateForm((previous) => ({
                            ...previous,
                            notifications: {
                                ...previous.notifications,
                                smsEnabled: checked,
                            },
                        }))
                    }
                />
                <ToggleField
                    label="Push notifications"
                    checked={form.notifications.pushEnabled}
                    onChange={(checked) =>
                        updateForm((previous) => ({
                            ...previous,
                            notifications: {
                                ...previous.notifications,
                                pushEnabled: checked,
                            },
                        }))
                    }
                />
                <ToggleField
                    label="Critical alerts only"
                    helper="Only send notifications for critical alerts"
                    checked={form.notifications.criticalAlertsOnly}
                    onChange={(checked) =>
                        updateForm((previous) => ({
                            ...previous,
                            notifications: {
                                ...previous.notifications,
                                criticalAlertsOnly: checked,
                            },
                        }))
                    }
                />
            </section>

            {saveError ? (
                <div className="ent-error-box" role="alert">
                    Could not save settings: {saveError}
                </div>
            ) : null}
            {passed ? (
                <p className="ent-banner" role="status">
                    Settings saved successfully.
                </p>
            ) : null}
            <div className="ent-modal-actions">
                <button className="ent-btn" type="button" onClick={reset}>
                    {t("Reset")}
                </button>
                <button
                    className="ent-btn ent-btn--primary"
                    type="button"
                    onClick={save}
                    disabled={saving}
                >
                    {saving ? "Saving..." : "Save changes"}
                </button>
            </div>
        </>
    );
}

export default function SettingsPage() {
    const settings = useAsync(getEnterpriseSettings, []);

    return (
        <div className="ent-page">
            <PageHeader
                title="Settings & configuration"
                description="Organisation-wide rules and defaults"
            />
            {settings.error ? (
                <div className="ent-error-box" role="alert">
                    <span>Could not load settings: {settings.error}</span>
                    <Button variant="secondary" onClick={settings.reload}>
                        Retry
                    </Button>
                </div>
            ) : settings.data ? (
                <SettingsForm initial={settings.data} />
            ) : settings.loading ? (
                <Loader />
            ) : (
                <div className="ent-error-box" role="alert">
                    No settings data was returned.
                </div>
            )}
        </div>
    );
}
