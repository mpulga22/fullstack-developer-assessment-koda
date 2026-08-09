import { useMemo, useState } from 'react';
import { ConfirmDialog } from './components/ConfirmDialog';
import { Filters, type StatusFilter } from './components/Filters';
import { Modal } from './components/Modal';
import { ProjectForm } from './components/ProjectForm';
import { ProjectTable } from './components/ProjectTable';
import { useProjects } from './hooks/useProjects';
import type { Project } from './types';

/** Which dialog, if any, is open — and the project it acts on. */
type Dialog =
  | { kind: 'none' }
  | { kind: 'create' }
  | { kind: 'edit'; project: Project }
  | { kind: 'delete'; project: Project };

export default function App() {
  const { projects, loadState, loadError, reload, createProject, updateProject, deleteProject } = useProjects();

  const [dialog, setDialog] = useState<Dialog>({ kind: 'none' });
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('All');

  const visibleProjects = useMemo(() => {
    const needle = search.trim().toLowerCase();

    return projects.filter((project) => {
      const matchesStatus = statusFilter === 'All' || project.status === statusFilter;
      const matchesSearch =
        needle === '' ||
        [project.clientName, project.projectName, project.description ?? ''].some((value) =>
          value.toLowerCase().includes(needle),
        );

      return matchesStatus && matchesSearch;
    });
  }, [projects, search, statusFilter]);

  const closeDialog = () => setDialog({ kind: 'none' });

  return (
    <div className="app">
      <header className="app-header">
        <div>
          <h1 className="app-title">Client Project Tracker</h1>
          <p className="app-subtitle">Track client work from planning through to completion.</p>
        </div>
        <button type="button" className="button button--primary" onClick={() => setDialog({ kind: 'create' })}>
          New project
        </button>
      </header>

      <main>
        <Filters
          search={search}
          status={statusFilter}
          onSearchChange={setSearch}
          onStatusChange={setStatusFilter}
          resultCount={visibleProjects.length}
          totalCount={projects.length}
        />

        {loadState === 'loading' && <p className="placeholder">Loading projects…</p>}

        {/* If the API is unreachable the app stays usable and explains itself. */}
        {loadState === 'error' && (
          <div className="alert alert--error" role="alert">
            <span>{loadError}</span>
            <button type="button" className="button button--ghost button--small" onClick={() => void reload()}>
              Try again
            </button>
          </div>
        )}

        {loadState === 'ready' && projects.length === 0 && (
          <div className="placeholder">
            <p className="placeholder-title">No projects found.</p>
            <p>Create your first project to get started.</p>
          </div>
        )}

        {loadState === 'ready' && projects.length > 0 && visibleProjects.length === 0 && (
          <p className="placeholder">No projects match the current filters.</p>
        )}

        {loadState === 'ready' && visibleProjects.length > 0 && (
          <ProjectTable
            projects={visibleProjects}
            onEdit={(project) => setDialog({ kind: 'edit', project })}
            onDelete={(project) => setDialog({ kind: 'delete', project })}
          />
        )}
      </main>

      {dialog.kind === 'create' && (
        <Modal title="New project" onClose={closeDialog}>
          <ProjectForm
            project={null}
            submitLabel="Create project"
            onCancel={closeDialog}
            onSubmit={async (values) => {
              await createProject(values);
              closeDialog();
            }}
          />
        </Modal>
      )}

      {dialog.kind === 'edit' && (
        <Modal title="Edit project" onClose={closeDialog}>
          <ProjectForm
            project={dialog.project}
            submitLabel="Save changes"
            onCancel={closeDialog}
            onSubmit={async (values) => {
              await updateProject(dialog.project.id, values);
              closeDialog();
            }}
          />
        </Modal>
      )}

      {dialog.kind === 'delete' && (
        <ConfirmDialog
          title="Delete project"
          message={`Delete "${dialog.project.projectName}" for ${dialog.project.clientName}? This cannot be undone.`}
          confirmLabel="Delete"
          onCancel={closeDialog}
          onConfirm={async () => {
            await deleteProject(dialog.project.id);
            closeDialog();
          }}
        />
      )}
    </div>
  );
}
