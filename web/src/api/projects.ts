import { request } from './client';
import type { Project, ProjectRequest } from '../types';

/** Every call the app makes against /projects, in one place. */
export const projectsApi = {
  list: () => request<Project[]>('/projects'),

  create: (project: ProjectRequest) =>
    request<Project>('/projects', { method: 'POST', body: JSON.stringify(project) }),

  update: (id: number, project: ProjectRequest) =>
    request<Project>(`/projects/${id}`, { method: 'PUT', body: JSON.stringify(project) }),

  remove: (id: number) => request<void>(`/projects/${id}`, { method: 'DELETE' }),
};
