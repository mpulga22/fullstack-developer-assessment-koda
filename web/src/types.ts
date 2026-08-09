/**
 * Wire types for the API.
 *
 * The status and priority lists mirror fixed server-side enums — the API rejects
 * anything outside them, so these arrays exist to drive the dropdowns and to keep
 * the values out of scattered string literals. They must not gain values the server
 * does not have.
 */

export const PROJECT_STATUSES = ['Planning', 'In Progress', 'On Hold', 'Completed'] as const;
export type ProjectStatus = (typeof PROJECT_STATUSES)[number];

export const PROJECT_PRIORITIES = ['Low', 'Medium', 'High'] as const;
export type ProjectPriority = (typeof PROJECT_PRIORITIES)[number];

export interface Project {
  id: number;
  clientName: string;
  projectName: string;
  description: string | null;
  status: ProjectStatus;
  priority: ProjectPriority;
  /** ISO date, `yyyy-MM-dd`. */
  startDate: string | null;
  /** ISO date, `yyyy-MM-dd`. */
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Payload for both create and update — `PUT` is a full replacement. */
export interface ProjectRequest {
  clientName: string;
  projectName: string;
  description: string | null;
  status: ProjectStatus;
  priority: ProjectPriority;
  startDate: string | null;
  dueDate: string | null;
}
