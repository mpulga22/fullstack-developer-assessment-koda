import type { ReactNode } from 'react';

/**
 * Field primitives. Each one owns its own label association and error wiring
 * (`aria-invalid`, `aria-describedby`), so a form can state what a field *is*
 * without repeating the accessibility plumbing seven times.
 */

const errorIdFor = (id: string) => `${id}-error`;

interface FieldShellProps {
  id: string;
  label: string;
  error: string | undefined;
  required?: boolean;
  children: ReactNode;
}

function FieldShell({ id, label, error, required, children }: FieldShellProps) {
  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}
        {required && (
          <span className="field-required" aria-hidden="true">
            {' *'}
          </span>
        )}
      </label>
      {children}
      {error && (
        <p className="field-error" id={errorIdFor(id)}>
          {error}
        </p>
      )}
    </div>
  );
}

interface FieldProps {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  error?: string | undefined;
  required?: boolean;
}

export function TextField({ id, label, value, onChange, error, required }: FieldProps) {
  return (
    <FieldShell id={id} label={label} error={error} required={required}>
      <input
        id={id}
        className="input"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorIdFor(id) : undefined}
        required={required}
        autoComplete="off"
      />
    </FieldShell>
  );
}

export function TextAreaField({ id, label, value, onChange, error }: FieldProps) {
  return (
    <FieldShell id={id} label={label} error={error}>
      <textarea
        id={id}
        className="input"
        rows={3}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorIdFor(id) : undefined}
      />
    </FieldShell>
  );
}

export function DateField({ id, label, value, onChange, error }: FieldProps) {
  return (
    <FieldShell id={id} label={label} error={error}>
      <input
        id={id}
        type="date"
        className="input"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorIdFor(id) : undefined}
      />
    </FieldShell>
  );
}

interface SelectFieldProps extends FieldProps {
  options: readonly string[];
}

export function SelectField({ id, label, value, onChange, options, error, required }: SelectFieldProps) {
  return (
    <FieldShell id={id} label={label} error={error} required={required}>
      <select
        id={id}
        className="input"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorIdFor(id) : undefined}
      >
        {options.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
    </FieldShell>
  );
}
