import { useId } from 'react';
import { PROJECT_STATUSES, type ProjectStatus } from '../types';

export type StatusFilter = ProjectStatus | 'All';

interface FiltersProps {
  search: string;
  status: StatusFilter;
  onSearchChange: (value: string) => void;
  onStatusChange: (value: StatusFilter) => void;
  resultCount: number;
  totalCount: number;
}

/**
 * Optional extras from the priority list, added after the core CRUD was complete.
 *
 * Filtering runs in the browser over the already-loaded list. That is honest at this
 * size and keeps the API surface small; the moment the list needs paging, filtering
 * belongs in the API as query parameters instead.
 */
export function Filters({ search, status, onSearchChange, onStatusChange, resultCount, totalCount }: FiltersProps) {
  const searchId = useId();
  const statusId = useId();

  return (
    <div className="filters">
      <div className="field field--inline">
        <label className="field-label" htmlFor={searchId}>
          Search
        </label>
        <input
          id={searchId}
          className="input"
          type="search"
          placeholder="Client, project or description"
          value={search}
          onChange={(event) => onSearchChange(event.target.value)}
        />
      </div>

      <div className="field field--inline">
        <label className="field-label" htmlFor={statusId}>
          Status
        </label>
        <select
          id={statusId}
          className="input"
          value={status}
          onChange={(event) => onStatusChange(event.target.value as StatusFilter)}
        >
          <option value="All">All statuses</option>
          {PROJECT_STATUSES.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </select>
      </div>

      <p className="filters-count" aria-live="polite">
        {resultCount === totalCount
          ? `${totalCount} ${totalCount === 1 ? 'project' : 'projects'}`
          : `${resultCount} of ${totalCount} projects`}
      </p>
    </div>
  );
}
