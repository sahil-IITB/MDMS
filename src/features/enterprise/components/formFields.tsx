import { useId, type ChangeEvent } from "react";
import type { Option } from "../types/enterprise.constants";
import "./enterprise.css";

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
}: TextFieldProps) {
    const id = useId();
    const common = {
        id,
        value,
        placeholder,
        "aria-invalid": Boolean(error),
        onChange: (event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
            onChange(event.target.value),
    };

    return (
        <div
            className={`ent-field${error ? " ent-field--error" : ""}${full ? " ent-field--full" : ""}`}
        >
            <label htmlFor={id}>{label}</label>
            {multiline ? (
                <textarea rows={3} maxLength={maxLength} {...common} />
            ) : (
                <input
                    type={type}
                    min={min}
                    max={max}
                    maxLength={maxLength}
                    {...common}
                />
            )}
            {error ? (
                <span className="ent-field__error" role="alert">
                    {error}
                </span>
            ) : helper ? (
                <span className="ent-field__helper">{helper}</span>
            ) : null}
        </div>
    );
}

export interface SelectFieldProps extends BaseFieldProps {
    value: string;
    onChange: (value: string) => void;
    options: Option[];
}

export function SelectField({
    label,
    value,
    onChange,
    options,
    error,
    helper,
    full,
}: SelectFieldProps) {
    const id = useId();

    return (
        <div
            className={`ent-field${error ? " ent-field--error" : ""}${full ? " ent-field--full" : ""}`}
        >
            <label htmlFor={id}>{label}</label>
            <select
                id={id}
                value={value}
                aria-invalid={Boolean(error)}
                onChange={(event) => onChange(event.target.value)}
            >
                {options.map((option) => (
                    <option key={option.value} value={option.value}>
                        {option.label}
                    </option>
                ))}
            </select>
            {error ? (
                <span className="ent-field__error" role="alert">
                    {error}
                </span>
            ) : helper ? (
                <span className="ent-field__helper">{helper}</span>
            ) : null}
        </div>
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
    const id = useId();

    return (
        <div className="ent-toggle">
            <label htmlFor={id}>
                {label}
                {helper ? <div className="ent-field__helper">{helper}</div> : null}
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
