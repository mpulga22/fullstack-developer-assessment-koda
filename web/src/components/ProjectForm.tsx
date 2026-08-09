import { useId, useState, type FormEvent } from 'react';
import { ApiError, type FieldErrors } from '../api/client';
import {
  PROJECT_PRIORITIES,
  PROJECT_STATUSES,
  type Project,
  type ProjectPriority,
  type ProjectRequest,
  type ProjectStatus,
} from '../types';
import { DateField, SelectField, TextAreaField, TextField } from './FormFields';

interface ProjectFormProps {
  /** The project being edited, or null when creating. */
  project: Project | null;
  submitLabel: string;
  onSubmit: (values: ProjectRequest) => Promise<unknown>;
  onCancel: () => void;
}

interface FormValues {
  clientName: string;
  projectName: string;
  description: string;
  status: ProjectStatus;
  priority: ProjectPriority;
  startDate: string;
  dueDate: string;
}

/** Edit loads the project's current values; create starts from sensible defaults. */
function toFormValues(project: Project | null): FormValues {
  return {
    clientName: project?.clientName ?? '',
    projectName: project?.projectName ?? '',
    description: project?.description ?? '',
    status: project?.status ?? 'Planning',
    priority: project?.priority ?? 'Medium',
    startDate: project?.startDate ?? '',
    dueDate: project?.dueDate ?? '',
  };
}

/** Empty optional fields are sent as null rather than as empty strings. */
function toRequest(values: FormValues): ProjectRequest {
  return {
    clientName: values.clientName.trim(),
    projectName: values.projectName.trim(),
    description: values.description.trim() || null,
    status: values.status,
    priority: values.priority,
    startDate: values.startDate || null,
    dueDate: values.dueDate || null,
  };
}

/**
 * Create/edit form.
 *
 * The API is the authority on what is valid, so this form does not try to pre-empt
 * it: it submits, then renders each server error against the field it belongs to
 * rather than as one generic banner. The `required` attributes are a UX convenience
 * — the rules that actually matter (whitespace-only names, due-before-start) are
 * enforced on the server and surfaced from the response.
 */
export function ProjectForm({ project, submitLabel, onSubmit, onCancel }: ProjectFormProps) {
  const formId = useId();
  const [values, setValues] = useState<FormValues>(() => toFormValues(project));
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const idFor = (field: keyof FormValues) => `${formId}-${field}`;

  function update<TKey extends keyof FormValues>(key: TKey, value: FormValues[TKey]) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    setSaving(true);
    setFieldErrors({});
    setFormError(null);

    try {
      await onSubmit(toRequest(values));
      // The parent closes the dialog on success, so there is nothing to reset here.
    } catch (error) {
      if (error instanceof ApiError && error.hasFieldErrors) {
        setFieldErrors(error.fieldErrors);
      } else {
        setFormError(error instanceof ApiError ? error.message : 'Something went wrong. Please try again.');
      }
      setSaving(false);
    }
  }

  return (
    <form className="project-form" onSubmit={handleSubmit}>
      {formError && (
        <p className="alert alert--error" role="alert">
          {formError}
        </p>
      )}

      <TextField
        id={idFor('clientName')}
        label="Client Name"
        value={values.clientName}
        onChange={(value) => update('clientName', value)}
        error={fieldErrors['clientName']}
        required
      />

      <TextField
        id={idFor('projectName')}
        label="Project Name"
        value={values.projectName}
        onChange={(value) => update('projectName', value)}
        error={fieldErrors['projectName']}
        required
      />

      <TextAreaField
        id={idFor('description')}
        label="Description"
        value={values.description}
        onChange={(value) => update('description', value)}
        error={fieldErrors['description']}
      />

      <div className="field-row">
        <SelectField
          id={idFor('status')}
          label="Status"
          value={values.status}
          onChange={(value) => update('status', value as ProjectStatus)}
          options={PROJECT_STATUSES}
          error={fieldErrors['status']}
          required
        />

        <SelectField
          id={idFor('priority')}
          label="Priority"
          value={values.priority}
          onChange={(value) => update('priority', value as ProjectPriority)}
          options={PROJECT_PRIORITIES}
          error={fieldErrors['priority']}
          required
        />
      </div>

      <div className="field-row">
        <DateField
          id={idFor('startDate')}
          label="Start Date"
          value={values.startDate}
          onChange={(value) => update('startDate', value)}
          error={fieldErrors['startDate']}
        />

        <DateField
          id={idFor('dueDate')}
          label="Due Date"
          value={values.dueDate}
          onChange={(value) => update('dueDate', value)}
          error={fieldErrors['dueDate']}
        />
      </div>

      <div className="modal-actions">
        <button type="button" className="button button--ghost" onClick={onCancel} disabled={saving}>
          Cancel
        </button>
        <button type="submit" className="button button--primary" disabled={saving}>
          {saving ? 'Saving…' : submitLabel}
        </button>
      </div>
    </form>
  );
}
