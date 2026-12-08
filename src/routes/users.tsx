import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { useEffect, useMemo, useState, type ReactNode } from "react";
import { toast } from "sonner";

import { ProtectedRoute } from "@/auth/ProtectedRoute";
import { useAuth } from "@/auth/auth-context";
import { Can, useCapability } from "@/auth/RoleGate";
import { ConfirmDialog } from "@/components/common/ConfirmDialog";
import { DataTableShell, PaginationBar, type ListState } from "@/components/common/DataTableShell";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { FormDialog } from "@/components/common/FormDialog";
import { LoadingState } from "@/components/common/LoadingState";
import { ListToolbar } from "@/components/common/ListToolbar";
import { RelationSelect, SelectField } from "@/components/common/SelectField";
import { FieldError } from "@/components/common/ValidationSummary";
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
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { TableCell, TableRow } from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import { departmentsListQuery } from "@/features/departments/departments";
import {
  useCreateUser,
  useDeleteUser,
  useUpdateUser,
  usersListQuery,
} from "@/features/users/users";
import { describeApiError } from "@/lib/api/errors";
import { formatDate, initials } from "@/lib/format";
import { USER_ROLES, type UserRole, type UserSummary } from "@/types/domain";

export const Route = createFileRoute("/users")({
  head: () => ({
    meta: [
      { title: "Users — TaskFlow Core" },
      {
        name: "description",
        content: "Search, review and manage the people in your organisation.",
      },
      { property: "og:title", content: "Users — TaskFlow Core" },
      {
        property: "og:description",
        content: "People directory for the TaskFlow Core workspace.",
      },
    ],
  }),
  component: UsersPage,
});

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const EMPLOYEE_CODE_PATTERN = /^EMP[0-9]{6}$/;
const PAGE_SIZE = 10;

const ROLE_OPTIONS = USER_ROLES.map((role) => ({ value: role, label: role }));
const STATUS_OPTIONS = [
  { value: "active", label: "Active" },
  { value: "inactive", label: "Inactive" },
];

const ROLE_TONE: Record<UserRole, "default" | "info" | "outline"> = {
  Employee: "outline",
  Manager: "info",
  Admin: "default",
};

interface UserFormState {
  firstName: string;
  lastName: string;
  email: string;
  employeeCode: string;
  departmentId: string;
  role: UserRole;
  isActive: boolean;
}

const EMPTY_FORM: UserFormState = {
  firstName: "",
  lastName: "",
  email: "",
  employeeCode: "",
  departmentId: "",
  role: "Employee",
  isActive: true,
};

function asRole(value: string): UserRole | undefined {
  return (USER_ROLES as readonly string[]).includes(value) ? (value as UserRole) : undefined;
}

/** Small debounce so typing does not issue one request per keystroke. */
function useDebouncedValue<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(timer);
  }, [value, delayMs]);

  return debounced;
}

function UsersPage() {
  const canView = useCapability("viewUsers");
  const canManage = useCapability("manageUsers");

  const [searchInput, setSearchInput] = useState("");
  const search = useDebouncedValue(searchInput, 250);
  const [roleFilter, setRoleFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);

  const [creating, setCreating] = useState(false);
  const [editing, setEditing] = useState<UserSummary | null>(null);
  const [viewing, setViewing] = useState<UserSummary | null>(null);

  const list = useQuery(
    usersListQuery({
      search,
      role: asRole(roleFilter),
      isActive: statusFilter === "active" ? true : statusFilter === "inactive" ? false : undefined,
      enabled: canView,
    }),
  );

  // The delete guard needs the whole directory, not the filtered page. This
  // query shares its cache key with the list when no filters are active.
  const directory = useQuery(usersListQuery({ enabled: canManage }));

  const activeAdminCount = useMemo(
    () =>
      (directory.data?.users ?? []).filter((user) => user.role === "Admin" && user.isActive).length,
    [directory.data],
  );

  useEffect(() => {
    setPage(1);
  }, [search, roleFilter, statusFilter]);

  const rows = list.data?.users ?? [];
  const filteredCount = list.data?.count ?? 0;
  const totalCount = list.data?.totalCount ?? 0;
  const pageCount = Math.max(1, Math.ceil(filteredCount / PAGE_SIZE));
  const currentPage = Math.min(page, pageCount);
  const pagedRows = rows.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE);

  const hasFilters = Boolean(searchInput.trim() || roleFilter || statusFilter);

  const state: ListState = list.isPending
    ? "loading"
    : list.isError
      ? "error"
      : pagedRows.length === 0
        ? "empty"
        : "ready";

  const described = list.isError ? describeApiError(list.error) : null;

  const countLabel = !list.data
    ? null
    : hasFilters
      ? `${list.data.count} of ${list.data.totalCount} match`
      : `${list.data.totalCount} in total`;

  const emptyTitle = hasFilters ? "No people match" : "No people to show";
  const emptyDescription = hasFilters
    ? "Try a different name, email, employee code, role or status."
    : "Nobody has been added to the directory yet.";

  const emptyAction = hasFilters ? (
    <Button size="sm" variant="outline" onClick={() => clearFilters()}>
      Clear filters
    </Button>
  ) : canManage ? (
    <Button size="sm" onClick={() => setCreating(true)}>
      Add person
    </Button>
  ) : undefined;

  function clearFilters() {
    setSearchInput("");
    setRoleFilter("");
    setStatusFilter("");
    setPage(1);
  }

  return (
    <ProtectedRoute>
      <AppLayout
        title="Users"
        description="Search the live directory, then review, add or update people and their access."
        actions={
          <Can do="manageUsers">
            <Button size="sm" onClick={() => setCreating(true)}>
              Add person
            </Button>
          </Can>
        }
      >
        <Can
          do="viewUsers"
          fallback={
            <RestrictedState description="Only managers and admins can view the people directory." />
          }
        >
          <ListPageShell>
            <ListToolbar
              searchLabel="Search people"
              search={searchInput}
              onSearch={setSearchInput}
              filters={
                <>
                  <div className="w-full sm:w-44">
                    <SelectField
                      id="user-role-filter"
                      label="Role"
                      value={roleFilter}
                      onChange={setRoleFilter}
                      options={ROLE_OPTIONS}
                      placeholder="All roles"
                    />
                  </div>
                  <div className="w-full sm:w-44">
                    <SelectField
                      id="user-status-filter"
                      label="Status"
                      value={statusFilter}
                      onChange={setStatusFilter}
                      options={STATUS_OPTIONS}
                      placeholder="All statuses"
                    />
                  </div>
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
                </>
              }
            />

            {described?.isForbidden ? (
              <RestrictedState description={described.message} />
            ) : (
              <>
                <div className="hidden md:block">
                  <DataTableShell
                    caption="People in your organisation"
                    columns={[
                      "Name",
                      "Email",
                      "Employee code",
                      "Role",
                      "Department",
                      "Status",
                      "Actions",
                    ]}
                    state={state}
                    tableClassName="min-w-[64rem]"
                    emptyTitle={emptyTitle}
                    emptyDescription={emptyDescription}
                    emptyAction={emptyAction}
                    onRetry={() => void list.refetch()}
                  >
                    {pagedRows.map((user) => (
                      <TableRow key={user.publicId}>
                        <TableCell>
                          <div className="flex items-center gap-2.5">
                            <span
                              aria-hidden="true"
                              className="grid size-8 shrink-0 place-items-center rounded-full bg-muted text-xs font-semibold text-muted-foreground"
                            >
                              {initials(user.fullName)}
                            </span>
                            <span className="font-medium text-foreground">{user.fullName}</span>
                          </div>
                        </TableCell>
                        <TableCell className="text-muted-foreground">{user.email}</TableCell>
                        <TableCell className="font-mono text-xs text-muted-foreground">
                          {user.employeeCode}
                        </TableCell>
                        <TableCell>
                          <RoleBadge role={user.role} />
                        </TableCell>
                        <TableCell className="text-muted-foreground">
                          {user.departmentName ?? "—"}
                        </TableCell>
                        <TableCell>
                          <StatusBadge isActive={user.isActive} />
                        </TableCell>
                        <TableCell>
                          <div className="flex flex-wrap gap-2">
                            <Button
                              size="sm"
                              variant="outline"
                              onClick={() => setViewing(user)}
                              aria-label={`View ${user.fullName}`}
                            >
                              View
                            </Button>
                            {canManage ? (
                              <>
                                <Button
                                  size="sm"
                                  variant="outline"
                                  onClick={() => setEditing(user)}
                                  aria-label={`Edit ${user.fullName}`}
                                >
                                  Edit
                                </Button>
                                <DeleteUserAction user={user} activeAdminCount={activeAdminCount} />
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
                    <LoadingState label="Loading people" />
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
                      {pagedRows.map((user) => (
                        <UserCard
                          key={user.publicId}
                          user={user}
                          canManage={canManage}
                          activeAdminCount={activeAdminCount}
                          onView={() => setViewing(user)}
                          onEdit={() => setEditing(user)}
                        />
                      ))}
                    </div>
                  )}
                </div>

                {state === "ready" && filteredCount > PAGE_SIZE ? (
                  <PaginationBar
                    page={currentPage}
                    pageSize={PAGE_SIZE}
                    totalCount={filteredCount}
                    onPageChange={setPage}
                  />
                ) : null}
              </>
            )}
          </ListPageShell>
        </Can>

        {creating ? <CreateUserDialog onClose={() => setCreating(false)} /> : null}
        {editing ? <EditUserDialog user={editing} onClose={() => setEditing(null)} /> : null}
        {viewing ? (
          <UserDetailsDialog
            user={viewing}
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

function RoleBadge({ role }: { role: UserRole }) {
  return <Badge variant={ROLE_TONE[role]}>{role}</Badge>;
}

function StatusBadge({ isActive }: { isActive: boolean }) {
  return (
    <Badge variant={isActive ? "success" : "secondary"}>{isActive ? "Active" : "Inactive"}</Badge>
  );
}

function UserCard({
  user,
  canManage,
  activeAdminCount,
  onView,
  onEdit,
}: {
  user: UserSummary;
  canManage: boolean;
  activeAdminCount: number;
  onView: () => void;
  onEdit: () => void;
}) {
  return (
    <article className="rounded-lg border border-border bg-card p-4">
      <div className="flex items-start justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2.5">
          <span
            aria-hidden="true"
            className="grid size-8 shrink-0 place-items-center rounded-full bg-muted text-xs font-semibold text-muted-foreground"
          >
            {initials(user.fullName)}
          </span>
          <div className="min-w-0">
            <p className="truncate font-medium text-foreground">{user.fullName}</p>
            <p className="break-all text-sm text-muted-foreground">{user.email}</p>
          </div>
        </div>
        <StatusBadge isActive={user.isActive} />
      </div>

      <dl className="mt-3 grid grid-cols-[auto_1fr] gap-x-3 gap-y-1.5 text-sm">
        <dt className="text-muted-foreground">Employee code</dt>
        <dd className="font-mono text-xs text-muted-foreground">{user.employeeCode}</dd>
        <dt className="text-muted-foreground">Role</dt>
        <dd>
          <RoleBadge role={user.role} />
        </dd>
        <dt className="text-muted-foreground">Department</dt>
        <dd className="text-foreground">{user.departmentName ?? "—"}</dd>
      </dl>

      <div className="mt-4 flex flex-wrap items-center gap-2">
        <Button size="sm" variant="outline" onClick={onView} aria-label={`View ${user.fullName}`}>
          View
        </Button>
        {canManage ? (
          <>
            <Button
              size="sm"
              variant="outline"
              onClick={onEdit}
              aria-label={`Edit ${user.fullName}`}
            >
              Edit
            </Button>
            <DeleteUserAction user={user} activeAdminCount={activeAdminCount} />
          </>
        ) : null}
      </div>
    </article>
  );
}

/** Department picker shared by both dialogs; options come from the real API. */
function DepartmentPicker({
  value,
  onChange,
  error,
  currentName,
}: {
  value: string;
  onChange: (value: string) => void;
  error?: string | undefined;
  currentName?: string | null | undefined;
}) {
  const departments = useQuery(departmentsListQuery());
  const described = departments.isError ? describeApiError(departments.error) : null;

  const options = (departments.data?.departments ?? []).map((department) => ({
    value: department.publicId,
    label: `${department.name} (${department.code})`,
  }));

  // An existing member can belong to a department that is missing from the
  // active options (for example a legacy row), so never silently drop it.
  if (value && !options.some((option) => option.value === value)) {
    options.unshift({
      value,
      label: currentName ? `${currentName} (current)` : "Current department",
    });
  }

  return (
    <RelationSelect
      id="user-department"
      label="Department"
      value={value}
      onChange={onChange}
      required
      options={options}
      isLoading={departments.isPending}
      isError={departments.isError}
      isForbidden={described?.isForbidden ?? false}
      emptyMessage="No departments exist yet — create one first."
      error={error}
      onRetry={() => void departments.refetch()}
    />
  );
}

function CreateUserDialog({ onClose }: { onClose: () => void }) {
  const [form, setForm] = useState<UserFormState>(EMPTY_FORM);
  const [touched, setTouched] = useState(false);
  const create = useCreateUser();

  const emailValue = form.email.trim();
  const employeeCodeValue = form.employeeCode.trim();
  const missing = {
    firstName: !form.firstName.trim() ? "First name is required." : undefined,
    lastName: !form.lastName.trim() ? "Last name is required." : undefined,
    email: !emailValue
      ? "Email is required."
      : !EMAIL_PATTERN.test(emailValue)
        ? "Enter a valid email address."
        : undefined,
    employeeCode: !employeeCodeValue
      ? "Employee code is required."
      : !EMPLOYEE_CODE_PATTERN.test(employeeCodeValue)
        ? "Use EMP followed by six digits, for example EMP000123."
        : undefined,
    departmentId: !form.departmentId ? "Department is required." : undefined,
  };
  const hasMissing = Object.values(missing).some(Boolean);

  function submit() {
    if (create.isPending) return;
    setTouched(true);
    if (hasMissing) return;
    create.mutate(
      {
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: emailValue,
        employeeCode: employeeCodeValue,
        departmentId: form.departmentId,
        role: form.role,
        isActive: form.isActive,
      },
      {
        onSuccess: (user) => {
          toast.success(`${user.fullName} was added.`);
          onClose();
        },
      },
    );
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title="Add a person"
      description="Create the account with the role and status you choose. The server validates duplicates and authorization."
      submitLabel="Add person"
      onSubmit={submit}
      isPending={create.isPending}
      error={create.error}
    >
      <div className="grid gap-4 sm:grid-cols-2">
        <TextField
          id="user-first-name"
          label="First name"
          value={form.firstName}
          onChange={(value) => setForm((prev) => ({ ...prev, firstName: value }))}
          required
          autoComplete="given-name"
          error={touched ? missing.firstName : undefined}
        />
        <TextField
          id="user-last-name"
          label="Last name"
          value={form.lastName}
          onChange={(value) => setForm((prev) => ({ ...prev, lastName: value }))}
          required
          autoComplete="family-name"
          error={touched ? missing.lastName : undefined}
        />
      </div>
      <TextField
        id="user-email"
        label="Email"
        type="email"
        value={form.email}
        onChange={(value) => setForm((prev) => ({ ...prev, email: value }))}
        required
        autoComplete="email"
        error={touched ? missing.email : undefined}
      />
      <TextField
        id="user-employee-code"
        label="Employee code"
        value={form.employeeCode}
        onChange={(value) => setForm((prev) => ({ ...prev, employeeCode: value }))}
        required
        placeholder="EMP000123"
        hint="Format: EMP followed by six digits. It must be unique."
        error={touched ? missing.employeeCode : undefined}
      />
      <DepartmentPicker
        value={form.departmentId}
        onChange={(value) => setForm((prev) => ({ ...prev, departmentId: value }))}
        error={touched ? missing.departmentId : undefined}
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <SelectField
          id="user-role"
          label="Role"
          value={form.role}
          onChange={(value) => setForm((prev) => ({ ...prev, role: asRole(value) ?? "Employee" }))}
          options={ROLE_OPTIONS}
          hint="Admin and Manager permissions are enforced by the API."
        />
        <SelectField
          id="user-status"
          label="Account status"
          value={form.isActive ? "active" : "inactive"}
          onChange={(value) => setForm((prev) => ({ ...prev, isActive: value === "active" }))}
          options={STATUS_OPTIONS}
          hint="Inactive accounts cannot sign in."
        />
      </div>
    </FormDialog>
  );
}

function EditUserDialog({ user, onClose }: { user: UserSummary; onClose: () => void }) {
  const { user: currentUser } = useAuth();
  const [first = "", ...rest] = user.fullName.split(" ");
  const [form, setForm] = useState<UserFormState>({
    firstName: first,
    lastName: rest.join(" "),
    email: user.email,
    employeeCode: user.employeeCode,
    departmentId: user.departmentId,
    role: user.role,
    isActive: user.isActive,
  });
  const [touched, setTouched] = useState(false);
  const update = useUpdateUser();

  const isSelf = currentUser?.publicId === user.publicId;
  const emailValue = form.email.trim();
  const employeeCodeValue = form.employeeCode.trim();
  const missing = {
    firstName: !form.firstName.trim() ? "First name is required." : undefined,
    lastName: !form.lastName.trim() ? "Last name is required." : undefined,
    email: !emailValue
      ? "Email is required."
      : !EMAIL_PATTERN.test(emailValue)
        ? "Enter a valid email address."
        : undefined,
    employeeCode: !employeeCodeValue
      ? "Employee code is required."
      : !EMPLOYEE_CODE_PATTERN.test(employeeCodeValue)
        ? "Use EMP followed by six digits, for example EMP000123."
        : undefined,
    departmentId: !form.departmentId ? "Department is required." : undefined,
  };
  const hasMissing = Object.values(missing).some(Boolean);

  function submit() {
    if (update.isPending) return;
    setTouched(true);
    if (hasMissing) return;
    update.mutate(
      {
        publicId: user.publicId,
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: emailValue,
        employeeCode: employeeCodeValue,
        departmentId: form.departmentId,
        role: form.role,
        isActive: form.isActive,
      },
      {
        onSuccess: (updated) => {
          toast.success(`${updated.fullName} was updated.`);
          onClose();
        },
      },
    );
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={`Edit ${user.fullName}`}
      description="Update the profile, department, role and account status. The server checks every change."
      submitLabel="Save changes"
      onSubmit={submit}
      isPending={update.isPending}
      error={update.error}
    >
      <div className="grid gap-4 sm:grid-cols-2">
        <TextField
          id="user-first-name"
          label="First name"
          value={form.firstName}
          onChange={(value) => setForm((prev) => ({ ...prev, firstName: value }))}
          required
          autoComplete="given-name"
          error={touched ? missing.firstName : undefined}
        />
        <TextField
          id="user-last-name"
          label="Last name"
          value={form.lastName}
          onChange={(value) => setForm((prev) => ({ ...prev, lastName: value }))}
          required
          autoComplete="family-name"
          error={touched ? missing.lastName : undefined}
        />
      </div>
      <TextField
        id="user-email"
        label="Email"
        type="email"
        value={form.email}
        onChange={(value) => setForm((prev) => ({ ...prev, email: value }))}
        required
        autoComplete="email"
        error={touched ? missing.email : undefined}
      />
      <TextField
        id="user-employee-code"
        label="Employee code"
        value={form.employeeCode}
        onChange={(value) => setForm((prev) => ({ ...prev, employeeCode: value }))}
        required
        hint="Format: EMP followed by six digits. It must be unique."
        error={touched ? missing.employeeCode : undefined}
      />
      <DepartmentPicker
        value={form.departmentId}
        currentName={user.departmentName}
        onChange={(value) => setForm((prev) => ({ ...prev, departmentId: value }))}
        error={touched ? missing.departmentId : undefined}
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <SelectField
          id="user-role"
          label="Role"
          value={form.role}
          onChange={(value) => setForm((prev) => ({ ...prev, role: asRole(value) ?? "Employee" }))}
          options={ROLE_OPTIONS}
          disabled={isSelf}
          hint={
            isSelf
              ? "You cannot change your own role here. Ask another administrator."
              : "Role changes are authorized and checked by the API."
          }
        />
        <SelectField
          id="user-status"
          label="Account status"
          value={form.isActive ? "active" : "inactive"}
          onChange={(value) => setForm((prev) => ({ ...prev, isActive: value === "active" }))}
          options={STATUS_OPTIONS}
          hint="The last active administrator cannot be deactivated."
        />
      </div>
      {isSelf ? (
        <p className="rounded-md border border-border bg-muted/40 px-3 py-2 text-xs text-muted-foreground">
          You are editing your own account. The server keeps at least one active administrator, so
          it will reject a change that would remove the final one.
        </p>
      ) : null}
    </FormDialog>
  );
}

function UserDetailsDialog({
  user,
  canManage,
  onClose,
  onEdit,
}: {
  user: UserSummary;
  canManage: boolean;
  onClose: () => void;
  onEdit: () => void;
}) {
  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{user.fullName}</DialogTitle>
          <DialogDescription>
            Profile, role and account status as held on the server.
          </DialogDescription>
        </DialogHeader>

        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
          <DetailRow label="Email">{user.email}</DetailRow>
          <DetailRow label="Employee code">
            <span className="font-mono text-xs">{user.employeeCode}</span>
          </DetailRow>
          <DetailRow label="Role">
            <RoleBadge role={user.role} />
          </DetailRow>
          <DetailRow label="Department">{user.departmentName ?? "—"}</DetailRow>
          <DetailRow label="Status">
            <StatusBadge isActive={user.isActive} />
          </DetailRow>
          <DetailRow label="Created">{formatDate(user.createdAtUtc)}</DetailRow>
        </dl>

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

function DetailRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <>
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="font-medium break-words text-foreground">{children}</dd>
    </>
  );
}

function DeleteUserAction({
  user,
  activeAdminCount,
}: {
  user: UserSummary;
  activeAdminCount: number;
}) {
  const remove = useDeleteUser();
  const { user: currentUser } = useAuth();

  const isSelf = currentUser?.publicId === user.publicId;
  const isLastActiveAdmin = user.role === "Admin" && user.isActive && activeAdminCount <= 1;

  if (isSelf || isLastActiveAdmin) {
    return (
      <div className="flex flex-col items-start gap-1">
        <Button size="sm" variant="outline" disabled aria-disabled="true">
          Remove
        </Button>
        <span className="text-xs text-muted-foreground">
          {isSelf
            ? "You can't remove your own account."
            : "The last active admin can't be removed."}
        </span>
      </div>
    );
  }

  return (
    <ConfirmDialog
      trigger={
        <Button
          size="sm"
          variant="outline"
          disabled={remove.isPending}
          aria-label={`Remove ${user.fullName}`}
          className="text-destructive hover:bg-destructive/10 hover:text-destructive"
        >
          Remove
        </Button>
      }
      title={`Remove ${user.fullName}?`}
      description="The account is marked as removed on the server and kept for audit purposes. It disappears from this list."
      details={
        <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1">
          <dt className="text-muted-foreground">Email</dt>
          <dd className="font-medium break-all">{user.email}</dd>
          <dt className="text-muted-foreground">Role</dt>
          <dd className="font-medium">{user.role}</dd>
        </dl>
      }
      confirmLabel="Remove"
      pendingLabel="Removing…"
      isPending={remove.isPending}
      destructive
      onConfirm={() => {
        if (remove.isPending) return;
        remove.mutate(user.publicId, {
          onSuccess: () => toast.success(`${user.fullName} was removed.`),
          onError: (error) => {
            const described = describeApiError(error);
            toast.error(described.title, { description: described.message });
          },
        });
      }}
    />
  );
}

/** Small labelled text input with inline error wiring. */
export function TextField({
  id,
  label,
  value,
  onChange,
  type = "text",
  required = false,
  hint,
  error,
  placeholder,
  autoComplete,
  multiline = false,
  rows = 3,
}: {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  type?: string;
  required?: boolean;
  hint?: string | undefined;
  error?: string | undefined;
  placeholder?: string | undefined;
  autoComplete?: string | undefined;
  multiline?: boolean;
  rows?: number;
}) {
  const describedBy = [error ? `${id}-error` : null, hint ? `${id}-hint` : null]
    .filter(Boolean)
    .join(" ");

  return (
    <div>
      <Label htmlFor={id}>
        {label}
        {required ? <span aria-hidden="true"> *</span> : null}
      </Label>
      {multiline ? (
        <Textarea
          id={id}
          value={value}
          rows={rows}
          placeholder={placeholder}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy || undefined}
          onChange={(event) => onChange(event.target.value)}
          className="mt-1.5 resize-y"
        />
      ) : (
        <Input
          id={id}
          type={type}
          value={value}
          placeholder={placeholder}
          autoComplete={autoComplete}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy || undefined}
          onChange={(event) => onChange(event.target.value)}
          className="mt-1.5"
        />
      )}
      {hint ? (
        <p id={`${id}-hint`} className="mt-1 text-xs text-muted-foreground">
          {hint}
        </p>
      ) : null}
      <FieldError id={`${id}-error`} message={error} />
    </div>
  );
}
