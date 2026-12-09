import { useAppLanguage } from "../../layout/LanguageContext";
import "./FormField.css";

/**
 * FormField Component
 *
 * A reusable form field component for displaying labeled input fields
 * with support for placeholders, required indicators, helper text,
 * validation errors, and disabled states.
 *
 * Props:
 * - label: The label displayed above the input (required).
 * - name: The unique name and identifier of the input (required).
 * - type: The input type such as text, email, password, etc. (optional, defaults to "text").
 * - placeholder: Placeholder text displayed inside the input (optional).
 * - value: The current value of the input or select (required).
 * - onChange: Callback function triggered when the input value changes (required).
 * - error: Validation error message displayed below the input (optional).
 * - helperText: Supporting information displayed below the input (optional).
 * - required: Indicates whether the input is mandatory (optional, defaults to false).
 * - disabled: Disables the input field (optional, defaults to false).
 * - options: Renders a select control when options are provided.
 * - multiline: Renders a textarea instead of a single-line input.
 *
 * Usage:
 *
 * <FormField
 *   label="Email Address"
 *   name="email"
 *   type="email"
 *   placeholder="Enter your email"
 *   value={email}
 *   onChange={setEmail}
 *   helperText="Enter your registered email address"
 *   required
 * />
 *
 * This component is used to maintain consistent form field styling
 * and behavior across different forms in the application.
 */

interface FormFieldProps{
    label : string;
    name : string;
    type? : string;
    placeholder? : string;
    value : string | number;
    onChange : (value: string) => void;
    error? : string;
    helperText? : string;
    required? : boolean;
    disabled? : boolean;
    min?: string | number;
    max?: string | number;
    maxLength?: number;
    multiline?: boolean;
    options?: Array<{ value: string; label: string }>;
    className?: string;
}

function FormField({
    label,
    name,
    type="text",
    placeholder,
    value,
    onChange,
    error,
    helperText,
    required=false,
    disabled=false,
    min,
    max,
    maxLength,
    multiline=false,
    options,
    className="",
} : FormFieldProps ){
    const { t } = useAppLanguage();
    const wrapperClassName = ["form-field", className, error ? "form-field--error" : ""]
        .filter(Boolean)
        .join(" ");
    const controlClassName = `form-field__input ${error ? "form-field__input--error" : ""}`.trim();

    return(
        <div className={wrapperClassName}>
            <label className="form-field__label" htmlFor={name}>
                {t(label)}
                {required && <span className="form-field__required">*</span>}
            </label>

            {options ? (
                <select
                    id={name}
                    name={name}
                    value={String(value)}
                    onChange={(event) => onChange(event.target.value)}
                    required={required}
                    disabled={disabled}
                    className={controlClassName}
                    aria-invalid={Boolean(error)}
                >
                    {options.map((option) => (
                        <option key={option.value} value={option.value}>{t(option.label)}</option>
                    ))}
                </select>
            ) : multiline ? (
                <textarea
                    id={name}
                    name={name}
                    placeholder={placeholder ? t(placeholder) : undefined}
                    value={value}
                    onChange={(event) => onChange(event.target.value)}
                    required={required}
                    disabled={disabled}
                    maxLength={maxLength}
                    className={controlClassName}
                    aria-invalid={Boolean(error)}
                    rows={3}
                />
            ) : (
                <input
                    id={name}
                    name={name}
                    type={type}
                    placeholder={placeholder ? t(placeholder) : undefined}
                    value={value}
                    onChange={(event) => onChange(event.target.value)}
                    required={required}
                    disabled={disabled}
                    min={min}
                    max={max}
                    maxLength={maxLength}
                    className={controlClassName}
                    aria-invalid={Boolean(error)}
                />
            )}

            {error ? (
                <p className="form-field__error">{t(error)}</p>
            ) : helperText ? (
                <p className="form-field__helper">{t(helperText)}</p>
            ) : null}
        </div>
    );
}

export default FormField;
