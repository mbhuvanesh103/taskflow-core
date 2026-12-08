import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { LayoutGrid, List } from "lucide-react";
import { useEffect, useState } from "react";
import { toast } from "sonner";

import { useAuth } from "@/auth/auth-context";
import { ProtectedRoute } from "@/auth/ProtectedRoute";
import { Can, useCapability } from "@/auth/RoleGate";
import { ConfirmDialog } from "@/components/common/ConfirmDialog";
import { DataTableShell, type ListState } from "@/components/common/DataTableShell";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { FormDialog } from "@/components/common/FormDialog";
import { ListToolbar } from "@/components/common/ListToolbar";
import { LoadingCards } from "@/components/common/LoadingState";
import { RelationSelect, SelectField } from "@/components/common/SelectField";
import { AppLayout, ListPageShell } from "@/components/layout/AppLayout";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { TableCell, TableRow } from "@/components/ui/table";
import { departmentsListQuery } from "@/features/departments/departments";
import {
  projectDetailQuery,
  projectsListQuery,
  useCreateProject,
  useDeleteProject,
  useUpdateProject,
} from "@/features/projects/projects";
import { usersListQuery } from "@/features/users/users";
import { describeApiError } from "@/lib/api/errors";
import { formatDate, fromDateInput, toDateInput } from "@/lib/format";
import { PROJECT_STATUS_TONE } from "@/lib/status";
import { TextField } from "@/routes/users";
import {
  PROJECT_STATUSES,
  PROJECT_STATUS_LABELS,
  type ProjectStatus,
  type ProjectSummary,
} from "@/types/domain";

export const Route = createFileRoute("/projects")({
  head: () => ({
    meta: [
      { title: "Projects — TaskFlow Core" },
      {
        name: "description",
        content: "Track and manage projects by status, owning department and responsible manager.",
      },
      { property: "og:title", content: "Projects — TaskFlow Core" },
      {
        property: "og:description",
        content: "Project portfolio for the TaskFlow Core workspace.",
      },
    ],
  }),
  component: ProjectsPage,
});

const STATUS_OPTIONS = PROJECT_STATUSES.map((status) => ({
  value: status as string,
  label: PROJECT_STATUS_LABELS[status],
}));

type ViewMode = "table" | "cards";

/** Small debounce so typing does not issue one request per keystroke. */
function useDebouncedValue<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(timer);
  }, [value, delayMs]);

  return debounced;
}

function ProjectsPage() {
  const canView = useCapability("viewProjects");
  const canManage = useCapability("manageProjects");
  // Reading the people list is a Manager-or-Admin right; the manager filter is
  // therefore only offered to roles that may use it anyway.
  const canReadUsers = useCapability("viewUsers");

  const [searchInput, setSearchInput] = useState("");
  const search = useDebouncedValue(searchInput, 250);
  const [statusFilter, setStatusFilter] = useState("");
  const [departmentFilter, setDepartmentFilter] = useState("");
  const [managerFilter, setManagerFilter] = useState("");
  const [view, setView] = useState<ViewMode>("table");

  const [creating, setCreating] = useState(false);
  const [editing, setEditing] = useState<ProjectSummary | null>(null);
  const [viewing, setViewing] = useState<ProjectSummary | null>(null);

  const list = useQuery(
    projectsListQuery({
      search,
      status: statusFilter ? (statusFilter as ProjectStatus) : undefined,
      departmentId: departmentFilter || undefined,
      managerId: managerFilter || undefined,
      enabled: canView,
    }),
  );
  const departments = useQuery(departmentsListQuery({ enabled: canView }));
  const managers = useQuery(usersListQuery({ enabled: canReadUsers }));

  const departmentNames = new Map<string, string>(
    (departments.data?.departments ?? []).map((department) => [
      department.publicId,
      department.name,
    ]),
  );
  const managerNames = new Map<string, string>(
    (managers.data?.users ?? []).map((person) => [person.publicId, person.fullName]),
  );

  // Status, search, department and manager are applied by the server; the
  // client only renders what the API already filtered.
  const rows = list.data?.projects ?? [];
  const filteredCount = list.data?.count ?? 0;
  const totalCount = list.data?.totalCount ?? 0;

  const hasFilters = Boolean(
    searchInput.trim() || statusFilter || departmentFilter || managerFilter,
  );

  const state: ListState = list.isPending
    ? "loading"
    : list.isError
      ? "error"
      : rows.length === 0
        ? "empty"
        : "ready";

  const described = list.isError ? describeApiError(list.error) : null;

  const countLabel = !list.data
    ? null
    : hasFilters
      ? `${filteredCount} of ${totalCount} match`
      : `${totalCount} in total`;

  const emptyTitle = hasFilters ? "No projects match" : "No projects to show";
  const emptyDescription = hasFilters
    ? "Try a different name, status, department or manager."
    : "Create the first project to start tracking work.";

  const emptyAction = hasFilters ? (
    <Button size="sm" type="button" variant="outline" onClick={() => clearFilters()}>
      Clear filters
    </Button>
  ) : canManage ? (
    <Button size="sm" onClick={() => setCreating(true)}>
      Add project
    </Button>
  ) : undefined;

  function clearFilters() {
    setSearchInput("");
    setStatusFilter("");
    setDepartmentFilter("");
    setManagerFilter("");
  }

  return (
    <ProtectedRoute>
      <AppLayout
        title="Projects"
        description="Search the live portfolio, then review, add or update each project. The server decides which ones you may change."
        actions={
          <Can do="manageProjects">
            <Button size="sm" onClick={() => setCreating(true)}>
              Add project
            </Button>
          </Can>
        }
      >
        <Can
          do="viewProjects"
          fallback={<RestrictedState description="Your role doesn't include project access." />}
        >
          <ListPageShell>
            <ListToolbar
              searchLabel="Search projects"
              search={searchInput}
              onSearch={setSearchInput}
              filters={
                <>
                  <div className="w-full sm:w-44">
                    <SelectField
                      id="project-status-filter"
                      label="Status"
                      value={statusFilter}
                      onChange={setStatusFilter}
                      options={STATUS_OPTIONS}
                      placeholder="All statuses"
                    />
                  </div>
                  <div className="w-full sm:w-52">
                    <RelationSelect
                      id="project-department-filter"
                      label="Department"
                      value={departmentFilter}
                      onChange={setDepartmentFilter}
                      options={(departments.data?.departments ?? []).map((department) => ({
                        value: department.publicId,
                        label: `${department.name} (${department.code})`,
                      }))}
                      isLoading={departments.isPending}
                      isError={departments.isError}
                      emptyMessage="No departments exist yet."
                      onRetry={() => void departments.refetch()}
                    />
                  </div>
                  {canReadUsers ? (
                    <div className="w-full sm:w-52">
                      <RelationSelect
                        id="project-manager-filter"
                        label="Manager"
                        value={managerFilter}
                        onChange={setManagerFilter}
                        options={(managers.data?.users ?? []).map((person) => ({
                          value: person.publicId,
                          label: person.fullName,
                        }))}
                        isLoading={managers.isPending}
                        isError={managers.isError}
                        emptyMessage="No people exist yet."
                        onRetry={() => void managers.refetch()}
                      />
                    </div>
                  ) : null}
                </>
              }
              actions={
                <>
                  <p aria-live="polite">{countLabel}</p>
                  {hasFilters ? (
                    <Button type="button" size="sm" variant="ghost" onClick={clearFilters}>
                      Clear filters
                    </Button>
                  ) : null}
                  <div
                    role="group"
                    aria-label="Project view"
                    className="inline-flex items-center rounded-md border border-border bg-background p-0.5"
                  >
                    <Button
                      type="button"
                      size="sm"
                      variant={view === "table" ? "secondary" : "ghost"}
                      className="h-7 px-2"
                      aria-pressed={view === "table"}
                      onClick={() => setView("table")}
                    >
                      <List aria-hidden="true" />
                      <span className="sr-only">Table view</span>
                    </Button>
                    <Button
                      type="button"
                      size="sm"
                      variant={view === "cards" ? "secondary" : "ghost"}
                      className="h-7 px-2"
                      aria-pressed={view === "cards"}
                      onClick={() => setView("cards")}
                    >
                      <LayoutGrid aria-hidden="true" />
                      <span className="sr-only">Card view</span>
                    </Button>
                  </div>
                </>
              }
            />

            {described?.isForbidden ? (
              <RestrictedState description={described.message} />
            ) : view === "table" ? (
              <DataTableShell
                caption="Projects in your organisation"
                columns={
                  canManage
                    ? ["Name", "Code", "Department", "Status", "Starts", "Target end", "Actions"]
                    : ["Name", "Code", "Department", "Status", "Starts", "Target end"]
                }
                state={state}
                tableClassName="min-w-[68rem]"
                emptyTitle={emptyTitle}
                emptyDescription={emptyDescription}
                emptyAction={emptyAction}
                onRetry={() => void list.refetch()}
              >
                {rows.map((project) => (
                  <TableRow key={project.publicId}>
                    <TableCell className="font-medium text-foreground">{project.name}</TableCell>
                    <TableCell className="font-mono text-xs text-muted-foreground">
                      {project.code}
                    </TableCell>
                    <TableCell className="text-muted-foreground">
                      {departmentNames.get(project.departmentId) ?? "—"}
                    </TableCell>
                    <TableCell>
                      <Badge variant={PROJECT_STATUS_TONE[project.status] ?? "secondary"}>
                        {PROJECT_STATUS_LABELS[project.status]}
                      </Badge>
                    </TableCell>
                    <TableCell className="whitespace-nowrap text-muted-foreground">
                      {formatDate(project.startDateUtc)}
                    </TableCell>
                    <TableCell className="whitespace-nowrap text-muted-foreground">
                      {formatDate(project.targetEndDateUtc)}
                    </TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-2">
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => setViewing(project)}
                          aria-label={`View ${project.name}`}
                        >
                          View
                        </Button>
                        {canManage ? (
                          <>
                            <Button
                              size="sm"
                              variant="outline"
                              onClick={() => setEditing(project)}
                              aria-label={`Edit ${project.name}`}
                            >
                              Edit
                            </Button>
                            <DeleteProjectAction project={project} />
                          </>
                        ) : null}
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </DataTableShell>
            ) : state === "loading" ? (
              <LoadingCards count={6} />
            ) : state === "error" ? (
              <ErrorState onRetry={() => void list.refetch()} />
            ) : state === "empty" ? (
              <EmptyState title={emptyTitle} description={emptyDescription} action={emptyAction} />
            ) : (
              <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
                <h2 className="sr-only">Project cards</h2>
                {rows.map((project) => (
                  <ProjectCard
                    key={project.publicId}
                    project={project}
                    departmentName={departmentNames.get(project.departmentId)}
                    canManage={canManage}
                    onView={() => setViewing(project)}
                    onEdit={() => setEditing(project)}
                  />
                ))}
              </div>
            )}
          </ListPageShell>
        </Can>

        {creating ? <ProjectDialog onClose={() => setCreating(false)} /> : null}
        {editing ? <ProjectDialog project={editing} onClose={() => setEditing(null)} /> : null}
        {viewing ? (
          <ProjectDetailsDialog
            project={viewing}
            departmentName={departmentNames.get(viewing.departmentId)}
            managerName={managerNames.get(viewing.managerId)}
            canManage={canManage}
            onClose={() => setViewing(null)}
            onEdit={() => {
              setViewing(null);
              setEditing(viewing);
            }}
          />
        ) : null}
      </AppLayout>
    </ProtectedRoute>
  );
}

function ProjectCard({
  project,
  departmentName,
  canManage,
  onView,
  onEdit,
}: {
  project: ProjectSummary;
  departmentName?: string | undefined;
  canManage: boolean;
  onView: () => void;
  onEdit: () => void;
}) {
  return (
    <Card className="flex flex-col">
      <CardHeader className="gap-2 pb-3">
        <div className="flex items-start justify-between gap-2">
          <div className="min-w-0">
            <CardTitle className="truncate text-base" title={project.name}>
              {project.name}
            </CardTitle>
            <p className="mt-1 font-mono text-xs text-muted-foreground">{project.code}</p>
          </div>
          <Badge variant={PROJECT_STATUS_TONE[project.status] ?? "secondary"}>
            {PROJECT_STATUS_LABELS[project.status]}
          </Badge>
        </div>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col gap-3 pt-0">
        <p className="line-clamp-2 text-sm text-muted-foreground">
          {project.description ?? "No description."}
        </p>
        <dl className="grid grid-cols-2 gap-2 text-xs">
          <div>
            <dt className="text-muted-foreground">Department</dt>
            <dd className="mt-0.5 font-medium text-foreground">{departmentName ?? "—"}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">Target end</dt>
            <dd className="mt-0.5 font-medium text-foreground">
              {formatDate(project.targetEndDateUtc)}
            </dd>
          </div>
          <div className="col-span-2">
            <dt className="text-muted-foreground">Starts</dt>
            <dd className="mt-0.5 font-medium text-foreground">
              {formatDate(project.startDateUtc)}
            </dd>
          </div>
        </dl>
        <div className="mt-auto flex flex-wrap gap-2 border-t border-border pt-3">
          <Button size="sm" variant="outline" onClick={onView} aria-label={`View ${project.name}`}>
            View
          </Button>
          {canManage ? (
            <Button
              size="sm"
              variant="outline"
              onClick={onEdit}
              aria-label={`Edit ${project.name}`}
            >
              Edit
            </Button>
          ) : null}
          {canManage ? <DeleteProjectAction project={project} /> : null}
        </div>
      </CardContent>
    </Card>
  );
}

function ProjectDetailsDialog({
  project,
  departmentName,
  managerName,
  canManage,
  onClose,
  onEdit,
}: {
  project: ProjectSummary;
  departmentName?: string | undefined;
  managerName?: string | undefined;
  canManage: boolean;
  onClose: () => void;
  onEdit: () => void;
}) {
  const detail = useQuery(projectDetailQuery(project.publicId));

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{project.name}</DialogTitle>
          <DialogDescription>
            Project profile and task workload as held on the server.
          </DialogDescription>
        </DialogHeader>

        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
          <dt className="text-muted-foreground">Code</dt>
          <dd className="font-mono font-medium text-foreground">{project.code}</dd>
          <dt className="text-muted-foreground">Description</dt>
          <dd className="font-medium break-words text-foreground">{project.description ?? "—"}</dd>
          <dt className="text-muted-foreground">Department</dt>
          <dd className="font-medium text-foreground">{departmentName ?? "—"}</dd>
          <dt className="text-muted-foreground">Status</dt>
          <dd>
            <Badge variant={PROJECT_STATUS_TONE[project.status] ?? "secondary"}>
              {PROJECT_STATUS_LABELS[project.status]}
            </Badge>
          </dd>
          <dt className="text-muted-foreground">Start date</dt>
          <dd className="font-medium text-foreground">{formatDate(project.startDateUtc)}</dd>
          <dt className="text-muted-foreground">Target end</dt>
          <dd className="font-medium text-foreground">{formatDate(project.targetEndDateUtc)}</dd>
          {managerName ? (
            <>
              <dt className="text-muted-foreground">Manager</dt>
              <dd className="font-medium text-foreground">{managerName}</dd>
            </>
          ) : null}
        </dl>

        <div className="grid grid-cols-2 gap-3">
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Total tasks</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p className="text-2xl font-semibold text-foreground">{detail.data.totalTasks}</p>
            )}
          </div>
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Completed</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p className="text-2xl font-semibold text-foreground">{detail.data.completedTasks}</p>
            )}
          </div>
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Pending</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p className="text-2xl font-semibold text-foreground">{detail.data.pendingTasks}</p>
            )}
          </div>
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Overdue</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p
                className={
                  detail.data.overdueTasks > 0
                    ? "text-2xl font-semibold text-destructive"
                    : "text-2xl font-semibold text-foreground"
                }
              >
                {detail.data.overdueTasks}
              </p>
            )}
          </div>
        </div>
        {!detail.isPending && !detail.isError ? (
          <p className="text-xs text-muted-foreground">
            {detail.data.assignedUserCount === 0
              ? "Nobody is assigned to this project's tasks yet."
              : `${detail.data.assignedUserCount} ${detail.data.assignedUserCount === 1 ? "person is" : "people are"} carrying the tasks of this project.`}
          </p>
        ) : null}

        <DialogFooter>
          {canManage ? (
            <Button type="button" variant="outline" onClick={onEdit}>
              Edit
            </Button>
          ) : null}
          <Button type="button" variant="outline" onClick={onClose}>
            Close
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function ProjectDialog({ project, onClose }: { project?: ProjectSummary; onClose: () => void }) {
  const isEdit = Boolean(project);
  const { user, hasRole } = useAuth();
  const isAdmin = hasRole("Admin");

  const [form, setForm] = useState({
    name: project?.name ?? "",
    code: project?.code ?? "",
    description: project?.description ?? "",
    departmentId: project?.departmentId ?? "",
    managerId: project?.managerId ?? (isAdmin ? "" : (user?.publicId ?? "")),
    status: (project?.status ?? "Planned") as ProjectStatus,
    startDateUtc: toDateInput(project?.startDateUtc ?? null),
    targetEndDateUtc: toDateInput(project?.targetEndDateUtc ?? null),
  });
  const [touched, setTouched] = useState(false);

  const departments = useQuery(departmentsListQuery());
  // Only Admins and Managers may read the people list, and only an Admin may
  // nominate a different manager — the API forces a Manager's own id otherwise.
  const managers = useQuery(usersListQuery({ enabled: isAdmin }));

  const create = useCreateProject();
  const update = useUpdateProject();
  const mutation = isEdit ? update : create;

  const dateError =
    form.startDateUtc && form.targetEndDateUtc && form.targetEndDateUtc < form.startDateUtc
      ? "Target end date can't be before the start date."
      : undefined;

  const missing = {
    name: !form.name.trim() ? "Name is required." : undefined,
    code: !form.code.trim() ? "Code is required." : undefined,
    departmentId: !form.departmentId ? "Department is required." : undefined,
    managerId: isAdmin && !form.managerId ? "Manager is required." : undefined,
  };
  const hasMissing = Object.values(missing).some(Boolean);

  function submit() {
    if (mutation.isPending) return;
    setTouched(true);
    if (hasMissing || dateError) return;

    const payload = {
      name: form.name.trim(),
      code: form.code.trim(),
      departmentId: form.departmentId,
      managerId: form.managerId || (user?.publicId ?? ""),
      description: form.description.trim() ? form.description.trim() : null,
      status: form.status,
      startDateUtc: fromDateInput(form.startDateUtc),
      targetEndDateUtc: fromDateInput(form.targetEndDateUtc),
    };

    if (project) {
      update.mutate(
        { publicId: project.publicId, ...payload },
        {
          onSuccess: () => {
            toast.success(`${payload.name} was updated.`);
            onClose();
          },
        },
      );
      return;
    }

    create.mutate(payload, {
      onSuccess: () => {
        toast.success(`${payload.name} was created.`);
        onClose();
      },
    });
  }

  const departmentsError = departments.isError ? describeApiError(departments.error) : null;
  const managersError = managers.isError ? describeApiError(managers.error) : null;

  return (
    <FormDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={isEdit ? `Edit ${project?.name}` : "Add a project"}
      description={
        isAdmin
          ? "The code must be unique; the server enforces that. The server rejects status changes on completed or cancelled projects."
          : "Projects you create are led by you — the server sets that automatically."
      }
      submitLabel={isEdit ? "Save changes" : "Add project"}
      onSubmit={submit}
      isPending={mutation.isPending}
      error={mutation.error}
    >
      <TextField
        id="project-name"
        label="Name"
        value={form.name}
        onChange={(value) => setForm((prev) => ({ ...prev, name: value }))}
        required
        placeholder="e.g. Customer portal refresh"
        error={touched ? missing.name : undefined}
      />
      <TextField
        id="project-code"
        label="Code"
        value={form.code}
        onChange={(value) => setForm((prev) => ({ ...prev, code: value }))}
        required
        placeholder="e.g. CPR-2026"
        hint="A short, unique identifier used in lists and task pickers."
        error={touched ? missing.code : undefined}
      />
      <TextField
        id="project-description"
        label="Description"
        value={form.description}
        onChange={(value) => setForm((prev) => ({ ...prev, description: value }))}
        placeholder="Optional"
        multiline
      />
      <RelationSelect
        id="project-department"
        label="Department"
        value={form.departmentId}
        onChange={(value) => setForm((prev) => ({ ...prev, departmentId: value }))}
        required
        options={(departments.data?.departments ?? []).map((department) => ({
          value: department.publicId,
          label: `${department.name} (${department.code})`,
        }))}
        isLoading={departments.isPending}
        isError={departments.isError}
        isForbidden={departmentsError?.isForbidden ?? false}
        emptyMessage="No departments exist yet — create one first."
        error={touched ? missing.departmentId : undefined}
        onRetry={() => void departments.refetch()}
      />
      {isAdmin ? (
        <RelationSelect
          id="project-manager"
          label="Manager"
          value={form.managerId}
          onChange={(value) => setForm((prev) => ({ ...prev, managerId: value }))}
          required
          options={(managers.data?.users ?? []).map((person) => ({
            value: person.publicId,
            label: `${person.fullName} (${person.employeeCode})`,
          }))}
          isLoading={managers.isPending}
          isError={managers.isError}
          isForbidden={managersError?.isForbidden ?? false}
          emptyMessage="No people exist yet — add someone first."
          error={touched ? missing.managerId : undefined}
          onRetry={() => void managers.refetch()}
        />
      ) : null}
      <SelectField
        id="project-status"
        label="Status"
        value={form.status}
        onChange={(value) => setForm((prev) => ({ ...prev, status: value as ProjectStatus }))}
        options={STATUS_OPTIONS}
        hint="Terminal statuses (completed, cancelled) can no longer be changed."
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <TextField
          id="project-start"
          label="Start date"
          type="date"
          value={form.startDateUtc}
          onChange={(value) => setForm((prev) => ({ ...prev, startDateUtc: value }))}
        />
        <TextField
          id="project-target-end"
          label="Target end date"
          type="date"
          value={form.targetEndDateUtc}
          onChange={(value) => setForm((prev) => ({ ...prev, targetEndDateUtc: value }))}
          error={touched ? dateError : undefined}
        />
      </div>
    </FormDialog>
  );
}

function DeleteProjectAction({ project }: { project: ProjectSummary }) {
  const remove = useDeleteProject();

  return (
    <ConfirmDialog
      trigger={
        <Button
          size="sm"
          variant="outline"
          disabled={remove.isPending}
          aria-label={`Remove ${project.name}`}
          className="text-destructive hover:bg-destructive/10 hover:text-destructive"
        >
          Remove
        </Button>
      }
      title={`Remove ${project.name}?`}
      description="The project is marked as removed and cancelled on the server, and kept for audit purposes. Deletion is refused while the project still has tasks."
      confirmLabel="Remove"
      pendingLabel="Removing…"
      isPending={remove.isPending}
      destructive
      onConfirm={() => {
        if (remove.isPending) return;
        remove.mutate(project.publicId, {
          onSuccess: () => toast.success(`${project.name} was removed.`),
          onError: (error) => {
            // A 409 here is expected while the project still has tasks; the
            // server's exact reason is shown.
            const described = describeApiError(error);
            toast.error(described.title, { description: described.message });
          },
        });
      }}
    />
  );
}
