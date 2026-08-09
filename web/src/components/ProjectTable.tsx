import { formatDate, todayIso } from '../lib/dates';
import type { Project } from '../types';
import { Badge } from './Badge';

interface ProjectTableProps {
  projects: Project[];
  onEdit: (project: Project) => void;
  onDelete: (project: Project) => void;
}

/** Past its due date and not finished. */
function isOverdue(project: Project): boolean {
  return project.dueDate !== null && project.status !== 'Completed' && project.dueDate < todayIso();
}

export function ProjectTable({ projects, onEdit, onDelete }: ProjectTableProps) {
  return (
    <div className="table-wrapper">
      <table className="table">
        <caption className="visually-hidden">Projects, newest first</caption>
        <thead>
          <tr>
            <th scope="col">Client Name</th>
            <th scope="col">Project Name</th>
            <th scope="col">Status</th>
            <th scope="col">Priority</th>
            <th scope="col">Start Date</th>
            <th scope="col">Due Date</th>
            <th scope="col">
              <span className="visually-hidden">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {projects.map((project) => (
            <tr key={project.id}>
              <td>{project.clientName}</td>
              <td>
                <div className="cell-primary">{project.projectName}</div>
                {project.description && <p className="cell-description">{project.description}</p>}
              </td>
              {/* Badges carry the text label, so status and priority are never conveyed by colour alone. */}
              <td>
                <Badge value={project.status} />
              </td>
              <td>
                <Badge value={project.priority} />
              </td>
              <td className="cell-date">{formatDate(project.startDate)}</td>
              <td className="cell-date">
                {formatDate(project.dueDate)}
                {isOverdue(project) && <span className="overdue">Overdue</span>}
              </td>
              <td className="cell-actions">
                <button
                  type="button"
                  className="button button--ghost button--small"
                  onClick={() => onEdit(project)}
                  aria-label={`Edit ${project.projectName}`}
                >
                  Edit
                </button>
                <button
                  type="button"
                  className="button button--ghost button--small button--danger-text"
                  onClick={() => onDelete(project)}
                  aria-label={`Delete ${project.projectName}`}
                >
                  Delete
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
