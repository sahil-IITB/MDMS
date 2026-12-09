import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useId } from "react";
import FormField from "../../../shared/components/FormField/FormField";
import type { Option } from "../types/enterprise.constants";

interface BaseFieldProps {
    label: string;
    error?: string;
    helper?: string;
    full?: boolean;
}

export interface TextFieldProps extends BaseFieldProps {
    value: string | number;
    onChange: (value: string) => void;
    type?: "text" | "number" | "email" | "date";
    placeholder?: string;
    min?: number;
    max?: number;
    maxLength?: number;
    multiline?: boolean;
    required?: boolean;
}

export function TextField({
    label,
    value,
    onChange,
    error,
    helper,
    full,
    type = "text",
    placeholder,
    min,
    max,
    maxLength,
    multiline,
    required = false,
}: TextFieldProps) {
    const id = useId();
    const className = ["ent-field", full ? "ent-field--full" : "", error ? "ent-field--error" : ""]
        .filter(Boolean)
        .join(" ");

    return (
        <FormField
            label={label}
            name={id}
            value={value}
            onChange={onChange}
            type={type}
            placeholder={placeholder}
            min={min}
            max={max}
            maxLength={maxLength}
            multiline={multiline}
            required={required}
            error={error}
            helperText={helper}
            className={className}
        />
    );
}

export interface SelectFieldProps extends BaseFieldProps {
    value: string;
    onChange: (value: string) => void;
    options: Option[];
    required?: boolean;
}

export function SelectField({
    label,
    value,
    onChange,
    options,
    error,
    helper,
    full,
    required = false,
}: SelectFieldProps) {
    const id = useId();
    const className = ["ent-field", full ? "ent-field--full" : "", error ? "ent-field--error" : ""]
        .filter(Boolean)
        .join(" ");

    return (
        <FormField
            label={label}
            name={id}
            value={value}
            onChange={onChange}
            options={options}
            required={required}
            error={error}
            helperText={helper}
            className={className}
        />
    );
}

export interface ToggleFieldProps {
    label: string;
    checked: boolean;
    onChange: (checked: boolean) => void;
    helper?: string;
}

export function ToggleField({
    label,
    checked,
    onChange,
    helper,
}: ToggleFieldProps) {
    const { t } = useAppLanguage();
    const id = useId();

    return (
        <div className="ent-toggle">
            <label htmlFor={id}>
                {t(label)}
                {helper ? <div className="ent-field__helper">{t(helper)}</div> : null}
            </label>
            <input
                id={id}
                type="checkbox"
                role="switch"
                checked={checked}
                onChange={(event) => onChange(event.target.checked)}
            />
        </div>
    );
}
