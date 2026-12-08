import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { toast } from "sonner";

import { ProtectedRoute } from "@/auth/ProtectedRoute";
import { Can, useCapability } from "@/auth/RoleGate";
import { ConfirmDialog } from "@/components/common/ConfirmDialog";
import { DataTableShell, type ListState } from "@/components/common/DataTableShell";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { FormDialog } from "@/components/common/FormDialog";
import { LoadingState } from "@/components/common/LoadingState";
import { ListToolbar } from "@/components/common/ListToolbar";
import { SelectField } from "@/components/common/SelectField";
import { AppLayout, ListPageShell } from "@/components/layout/AppLayout";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { TableCell, TableRow } from "@/components/ui/table";
import {
  departmentDetailQuery,
  departmentsListQuery,
  useCreateDepartment,
  useDeleteDepartment,
  useUpdateDepartment,
} from "@/features/departments/departments";
import { usersListQuery } from "@/features/users/users";
import { describeApiError } from "@/lib/api/errors";
import { TextField } from "@/routes/users";
import type { DepartmentSummary } from "@/types/domain";

export const Route = createFileRoute("/departments")({
  head: () => ({
    meta: [
      { title: "Departments — TaskFlow Core" },
      {
        name: "description",
        content: "Browse and manage the departments that own projects and people.",
      },
      { property: "og:title", content: "Departments — TaskFlow Core" },
      {
        property: "og:description",
        content: "Department structure for the TaskFlow Core workspace.",
      },
    ],
  }),
  component: DepartmentsPage,
});

const STATUS_OPTIONS = [
  { value: "active", label: "Active" },
  { value: "inactive", label: "Inactive" },
];

/** Small debounce so typing does not issue one request per keystroke. */
function useDebouncedValue<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(timer);
  }, [value, delayMs]);

  return debounced;
}

function DepartmentsPage() {
  const canView = useCapability("viewDepartments");
  const canManage = useCapability("manageDepartments");

  const [searchInput, setSearchInput] = useState("");
  const search = useDebouncedValue(searchInput, 250);
  const [statusFilter, setStatusFilter] = useState("");

  const [creating, setCreating] = useState(false);
  const [editing, setEditing] = useState<DepartmentSummary | null>(null);
  const [viewing, setViewing] = useState<DepartmentSummary | null>(null);

  const list = useQuery(
    departmentsListQuery({
      search,
      isActive: statusFilter === "active" ? true : statusFilter === "inactive" ? false : undefined,
      enabled: canView,
    }),
  );

  // Search and the status filter are applied by the server; the client only
  // renders what the API already filtered.
  const rows = list.data?.departments ?? [];
  const filteredCount = list.data?.count ?? 0;
  const totalCount = list.data?.totalCount ?? 0;
  const hasFilters = Boolean(searchInput.trim() || statusFilter);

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

  const emptyTitle = hasFilters ? "No departments match" : "No departments to show";
  const emptyDescription = hasFilters
    ? "Try a different name, description or status."
    : "No departments have been created yet.";

  const emptyAction = hasFilters ? (
    <Button size="sm" type="button" variant="outline" onClick={() => clearFilters()}>
      Clear filters
    </Button>
  ) : canManage ? (
    <Button size="sm" onClick={() => setCreating(true)}>
      Add department
    </Button>
  ) : undefined;

  function clearFilters() {
    setSearchInput("");
    setStatusFilter("");
  }

  return (
    <ProtectedRoute>
      <AppLayout
        title="Departments"
        description="Search the live department list, then review, add or update each unit."
        actions={
          <Can do="manageDepartments">
            <Button size="sm" onClick={() => setCreating(true)}>
              Add department
            </Button>
          </Can>
        }
      >
        <Can
          do="viewDepartments"
          fallback={<RestrictedState description="Your role doesn't include department access." />}
        >
          <ListPageShell>
            <ListToolbar
              searchLabel="Search departments"
              search={searchInput}
              onSearch={setSearchInput}
              filters={
                <div className="w-full sm:w-44">
                  <SelectField
                    id="department-status-filter"
                    label="Status"
                    value={statusFilter}
                    onChange={setStatusFilter}
                    options={STATUS_OPTIONS}
                    placeholder="All statuses"
                  />
                </div>
              }
              actions={
                <>
                  <p aria-live="polite">{countLabel}</p>
                  {hasFilters ? (
                    <Button type="button" size="sm" variant="ghost" onClick={clearFilters}>
                      Clear filters
                    </Button>
                  ) : null}
                </>
              }
            />

            {described?.isForbidden ? (
              <RestrictedState description={described.message} />
            ) : (
              <>
                <div className="hidden md:block">
                  <DataTableShell
                    caption="Departments in your organisation"
                    columns={["Name", "Code", "Description", "Status", "Actions"]}
                    state={state}
                    tableClassName="min-w-[52rem]"
                    emptyTitle={emptyTitle}
                    emptyDescription={emptyDescription}
                    emptyAction={emptyAction}
                    onRetry={() => void list.refetch()}
                  >
                    {rows.map((department) => (
                      <TableRow key={department.publicId}>
                        <TableCell className="font-medium text-foreground">
                          {department.name}
                        </TableCell>
                        <TableCell className="font-mono text-xs text-muted-foreground">
                          {department.code}
                        </TableCell>
                        <TableCell className="max-w-[20rem] text-muted-foreground">
                          <span
                            className="line-clamp-2"
                            title={department.description ?? undefined}
                          >
                            {department.description ?? "—"}
                          </span>
                        </TableCell>
                        <TableCell>
                          <StatusBadge isActive={department.isActive} />
                        </TableCell>
                        <TableCell>
                          <div className="flex flex-wrap gap-2">
                            <Button
                              size="sm"
                              variant="outline"
                              onClick={() => setViewing(department)}
                              aria-label={`View ${department.name}`}
                            >
                              View
                            </Button>
                            {canManage ? (
                              <>
                                <Button
                                  size="sm"
                                  variant="outline"
                                  onClick={() => setEditing(department)}
                                  aria-label={`Edit ${department.name}`}
                                >
                                  Edit
                                </Button>
                                <DeleteDepartmentAction department={department} />
                              </>
                            ) : null}
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                  </DataTableShell>
                </div>

                <div className="md:hidden">
                  {state === "loading" ? (
                    <LoadingState label="Loading departments" />
                  ) : state === "error" ? (
                    <ErrorState onRetry={() => void list.refetch()} />
                  ) : state === "empty" ? (
                    <EmptyState
                      title={emptyTitle}
                      description={emptyDescription}
                      action={emptyAction}
                    />
                  ) : (
                    <div className="grid gap-3">
                      {rows.map((department) => (
                        <DepartmentCard
                          key={department.publicId}
                          department={department}
                          canManage={canManage}
                          onView={() => setViewing(department)}
                          onEdit={() => setEditing(department)}
                        />
                      ))}
                    </div>
                  )}
                </div>
              </>
            )}
          </ListPageShell>
        </Can>

        {creating ? <DepartmentDialog onClose={() => setCreating(false)} /> : null}
        {editing ? (
          <DepartmentDialog department={editing} onClose={() => setEditing(null)} />
        ) : null}
        {viewing ? (
          <DepartmentDetailsDialog
            department={viewing}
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

function StatusBadge({ isActive }: { isActive: boolean }) {
  return (
    <Badge variant={isActive ? "success" : "secondary"}>{isActive ? "Active" : "Inactive"}</Badge>
  );
}

function DepartmentCard({
  department,
  canManage,
  onView,
  onEdit,
}: {
  department: DepartmentSummary;
  canManage: boolean;
  onView: () => void;
  onEdit: () => void;
}) {
  return (
    <article className="rounded-lg border border-border bg-card p-4">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="truncate font-medium text-foreground">{department.name}</p>
          <p className="font-mono text-xs text-muted-foreground">{department.code}</p>
        </div>
        <StatusBadge isActive={department.isActive} />
      </div>

      {department.description ? (
        <p className="mt-2 line-clamp-2 text-sm text-muted-foreground">{department.description}</p>
      ) : null}

      <div className="mt-4 flex flex-wrap items-center gap-2">
        <Button size="sm" variant="outline" onClick={onView} aria-label={`View ${department.name}`}>
          View
        </Button>
        {canManage ? (
          <>
            <Button
              size="sm"
              variant="outline"
              onClick={onEdit}
              aria-label={`Edit ${department.name}`}
            >
              Edit
            </Button>
            <DeleteDepartmentAction department={department} />
          </>
        ) : null}
      </div>
    </article>
  );
}

function DepartmentDialog({
  department,
  onClose,
}: {
  department?: DepartmentSummary;
  onClose: () => void;
}) {
  const isEdit = Boolean(department);
  const [form, setForm] = useState({
    name: department?.name ?? "",
    code: department?.code ?? "",
    description: department?.description ?? "",
    isActive: department?.isActive ?? true,
  });
  const [touched, setTouched] = useState(false);

  const create = useCreateDepartment();
  const update = useUpdateDepartment();
  const mutation = isEdit ? update : create;

  const missing = {
    name: !form.name.trim() ? "Name is required." : undefined,
    code: !form.code.trim() ? "Code is required." : undefined,
  };
  const hasMissing = Object.values(missing).some(Boolean);

  function submit() {
    if (mutation.isPending) return;
    setTouched(true);
    if (hasMissing) return;

    const payload = {
      name: form.name.trim(),
      code: form.code.trim(),
      description: form.description.trim() ? form.description.trim() : null,
      isActive: form.isActive,
    };

    if (department) {
      update.mutate(
        { publicId: department.publicId, ...payload },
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

  return (
    <FormDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={isEdit ? `Edit ${department?.name}` : "Add a department"}
      description="Name and code must both be unique across the organisation; the server enforces that."
      submitLabel={isEdit ? "Save changes" : "Add department"}
      onSubmit={submit}
      isPending={mutation.isPending}
      error={mutation.error}
    >
      <TextField
        id="department-name"
        label="Name"
        value={form.name}
        onChange={(value) => setForm((prev) => ({ ...prev, name: value }))}
        required
        placeholder="e.g. Engineering"
        error={touched ? missing.name : undefined}
      />
      <TextField
        id="department-code"
        label="Code"
        value={form.code}
        onChange={(value) => setForm((prev) => ({ ...prev, code: value }))}
        required
        placeholder="e.g. ENG"
        hint="A short, unique identifier used in reports and pickers."
        error={touched ? missing.code : undefined}
      />
      <TextField
        id="department-description"
        label="Description"
        value={form.description}
        onChange={(value) => setForm((prev) => ({ ...prev, description: value }))}
        placeholder="Optional"
        multiline
      />
      <SelectField
        id="department-status"
        label="Status"
        value={form.isActive ? "active" : "inactive"}
        onChange={(value) => setForm((prev) => ({ ...prev, isActive: value === "active" }))}
        options={STATUS_OPTIONS}
        hint="Inactive departments cannot receive new members or projects."
      />
    </FormDialog>
  );
}

function DepartmentDetailsDialog({
  department,
  canManage,
  onClose,
  onEdit,
}: {
  department: DepartmentSummary;
  canManage: boolean;
  onClose: () => void;
  onEdit: () => void;
}) {
  // The detail view carries the aggregate figures; the member roster is only
  // requested when the viewer is authorized for people management, so
  // employees never fire a 403 call behind the scenes.
  const detail = useQuery(departmentDetailQuery(department.publicId));

  const members = useQuery(
    usersListQuery({ departmentId: department.publicId, enabled: canManage }),
  );

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{department.name}</DialogTitle>
          <DialogDescription>
            Department profile and current workload as held on the server.
          </DialogDescription>
        </DialogHeader>

        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
          <dt className="text-muted-foreground">Code</dt>
          <dd className="font-mono font-medium text-foreground">{department.code}</dd>
          <dt className="text-muted-foreground">Description</dt>
          <dd className="font-medium break-words text-foreground">
            {department.description ?? "—"}
          </dd>
          <dt className="text-muted-foreground">Status</dt>
          <dd>
            <StatusBadge isActive={department.isActive} />
          </dd>
        </dl>

        <div className="grid grid-cols-2 gap-3">
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Active employees</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p className="text-2xl font-semibold text-foreground">
                {detail.data?.activeEmployeeCount ?? 0}
              </p>
            )}
          </div>
          <div className="rounded-lg border border-border bg-muted/40 p-3">
            <p className="text-xs text-muted-foreground">Projects</p>
            {detail.isPending ? (
              <p className="mt-1 text-sm text-muted-foreground">Loading…</p>
            ) : detail.isError ? (
              <p className="mt-1 text-sm text-destructive">Not available</p>
            ) : (
              <p className="text-2xl font-semibold text-foreground">
                {detail.data?.projectCount ?? 0}
              </p>
            )}
          </div>
        </div>

        {canManage ? (
          <section>
            <h3 className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">
              Members
            </h3>
            {members.isPending ? (
              <p className="mt-2 text-sm text-muted-foreground">Loading members…</p>
            ) : members.isError ? (
              <p className="mt-2 text-sm text-muted-foreground">
                The member list is not available right now.
              </p>
            ) : (members.data?.users ?? []).length === 0 ? (
              <p className="mt-2 text-sm text-muted-foreground">No members are assigned yet.</p>
            ) : (
              <ul className="mt-2 grid gap-1.5">
                {(members.data?.users ?? []).map((member) => (
                  <li
                    key={member.publicId}
                    className="flex items-center justify-between gap-3 rounded-md border border-border px-3 py-2 text-sm"
                  >
                    <span className="min-w-0 truncate text-foreground">{member.fullName}</span>
                    <span className="flex items-center gap-2">
                      <Badge variant="outline">{member.role}</Badge>
                      <Badge variant={member.isActive ? "success" : "secondary"}>
                        {member.isActive ? "Active" : "Inactive"}
                      </Badge>
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        ) : null}
        {!department.isActive ? (
          <p className="rounded-md border border-border bg-muted/40 px-3 py-2 text-xs text-muted-foreground">
            This department is inactive. It cannot receive new members until it is activated.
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

function DeleteDepartmentAction({ department }: { department: DepartmentSummary }) {
  const remove = useDeleteDepartment();

  return (
    <ConfirmDialog
      trigger={
        <Button
          size="sm"
          variant="outline"
          disabled={remove.isPending}
          aria-label={`Remove ${department.name}`}
          className="text-destructive hover:bg-destructive/10 hover:text-destructive"
        >
          Remove
        </Button>
      }
      title={`Remove ${department.name}?`}
      description="The department is marked as removed and deactivated on the server, and kept for audit purposes. Deletion is refused while it still has members or projects."
      confirmLabel="Remove"
      pendingLabel="Removing…"
      isPending={remove.isPending}
      destructive
      onConfirm={() => {
        if (remove.isPending) return;
        remove.mutate(department.publicId, {
          onSuccess: () => toast.success(`${department.name} was removed.`),
          onError: (error) => {
            // A 409 here is expected while the department still owns members
            // or projects; the server's reason is shown verbatim.
            const described = describeApiError(error);
            toast.error(described.title, { description: described.message });
          },
        });
      }}
    />
  );
}
