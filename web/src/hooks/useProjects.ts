import { useCallback, useEffect, useState } from 'react';
import { ApiError } from '../api/client';
import { projectsApi } from '../api/projects';
import type { Project, ProjectRequest } from '../types';

type LoadState = 'loading' | 'ready' | 'error';

/**
 * Owns the project collection and keeps it in step with the API.
 *
 * Loading failures are captured as state, because nothing else can react to them.
 * Write failures are deliberately re-thrown: the form that submitted the change is
 * the only place that knows which field to attach a server error to.
 */
export function useProjects() {
  const [projects, setProjects] = useState<Project[]>([]);
  const [loadState, setLoadState] = useState<LoadState>('loading');
  const [loadError, setLoadError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    setLoadState('loading');
    setLoadError(null);

    try {
      setProjects(await projectsApi.list());
      setLoadState('ready');
    } catch (error) {
      setLoadError(error instanceof ApiError ? error.message : 'Could not load projects.');
      setLoadState('error');
    }
  }, []);

  useEffect(() => {
    void reload();
  }, [reload]);

  const createProject = useCallback(async (values: ProjectRequest) => {
    const created = await projectsApi.create(values);
    setProjects((current) => [created, ...current]);
    return created;
  }, []);

  const updateProject = useCallback(async (id: number, values: ProjectRequest) => {
    const updated = await projectsApi.update(id, values);
    setProjects((current) => current.map((project) => (project.id === id ? updated : project)));
    return updated;
  }, []);

  const deleteProject = useCallback(
    async (id: number) => {
      try {
        await projectsApi.remove(id);
        setProjects((current) => current.filter((project) => project.id !== id));
      } catch (error) {
        if (error instanceof ApiError && error.status === 404) {
          // Already deleted, most likely in another tab. The user's intent is
          // satisfied, but the rest of the list may be stale too — so resync from
          // the server rather than just dropping this one row.
          await reload();
          return;
        }

        throw error;
      }
    },
    [reload],
  );

  return { projects, loadState, loadError, reload, createProject, updateProject, deleteProject };
}
