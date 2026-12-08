import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { useState } from "react";

import { ProtectedRoute } from "@/auth/ProtectedRoute";
import { Can, useCapability } from "@/auth/RoleGate";
import { DataTableShell, type ListState } from "@/components/common/DataTableShell";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { SelectField } from "@/components/common/SelectField";
import { AppLayout, ListPageShell } from "@/components/layout/AppLayout";
import { Badge } from "@/components/ui/badge";
import { TableCell, TableRow } from "@/components/ui/table";
import { activityListQuery } from "@/features/activity/activity";
import { formatDateTime } from "@/lib/format";
import type { StatusTone } from "@/lib/status";
import {
  ACTIVITY_ACTIONS,
  ACTIVITY_ENTITY_TYPES,
  type ActivityAction,
  type ActivityEntityType,
  type ActivityEntry,
} from "@/types/domain";

export const Route = createFileRoute("/activity")({
  head: () => ({
    meta: [
      { title: "Activity — TaskFlow Core" },
      {
        name: "description",
        content:
          "Audit feed of what was created, changed, completed or removed across the workspace.",
      },
      { property: "og:title", content: "Activity — TaskFlow Core" },
      {
        property: "og:description",
        content: "Workspace audit history for TaskFlow Core operators.",
      },
    ],
  }),
  component: ActivityPage,
});

const ENTITY_FILTER_OPTIONS: { value: string; label: string }[] = [
  { value: "", label: "Everything" },
  ...ACTIVITY_ENTITY_TYPES.map((entityType) => ({
    value: entityType as string,
    label: `${entityType.charAt(0).toUpperCase()}${entityType.slice(1)}s`,
  })),
];

const ACTION_LABELS: Record<string, string> = {
  created: "Created",
  updated: "Updated",
  completed: "Completed",
  deleted: "Removed",
};

const ACTION_TONES: Record<string, StatusTone> = {
  created: "success",
  updated: "info",
  completed: "success",
  deleted: "danger",
};

function asAction(value: string): ActivityAction {
  return ACTIVITY_ACTIONS.find((action) => action === value) ?? "updated";
}

function ActivityPage() {
  const canView = useCapability("viewActivity");

  const [entityFilter, setEntityFilter] = useState("");

  // The default page is the newest 50 entries; the backend always guards
  // itself, this route only mirrors the AdminOnly reality to the user.
  const feed = useQuery(
    activityListQuery({
      entityType: (entityFilter || undefined) as ActivityEntityType | undefined,
      limit: 50,
      enabled: canView,
    }),
  );

  const rows = feed.data?.activities ?? [];
  const totalCount = feed.data?.totalCount ?? 0;

  const state: ListState = feed.isPending
    ? "loading"
    : feed.isError
      ? "error"
      : rows.length === 0
        ? "empty"
        : "ready";

  return (
    <ProtectedRoute>
      <AppLayout
        title="Activity"
        description="What was created, changed, completed or removed across the workspace, derived from real audit stamps. Soft-deleted records stay visible here so removals are never forgotten."
      >
        <Can
          do="viewActivity"
          fallback={
            <RestrictedState description="Only administrators can read the activity feed." />
          }
        >
          <ListPageShell>
            <div className="w-full sm:w-52">
              <SelectField
                id="activity-entity-filter"
                label="Area"
                value={entityFilter}
                onChange={setEntityFilter}
                options={ENTITY_FILTER_OPTIONS}
                placeholder="Everything"
              />
            </div>

            <p aria-live="polite" className="text-xs text-muted-foreground">
              {feed.data ? `Newest 50 of ${totalCount} entries in this workspace` : null}
            </p>

            {feed.isError ? (
              <ErrorState onRetry={() => void feed.refetch()} />
            ) : (
              <DataTableShell
                caption="Workspace audit history"
                columns={["When", "Area", "Action", "What", "By"]}
                state={state}
                tableClassName="min-w-[52rem]"
                emptyTitle={entityFilter ? "No activity in this area yet" : "Nothing logged yet"}
                emptyDescription="Changes to users, departments, projects and tasks will appear here as they happen."
                onRetry={() => void feed.refetch()}
              >
                {rows.map((entry, index) => (
                  <ActivityRow
                    key={`${entry.entityType}:${entry.entityPublicId}:${entry.action}:${index}`}
                    entry={entry}
                  />
                ))}
              </DataTableShell>
            )}
          </ListPageShell>
        </Can>
      </AppLayout>
    </ProtectedRoute>
  );
}

/** One audit entry; the row key is positional so repeated stamps stay unique. */
function ActivityRow({ entry }: { entry: ActivityEntry }) {
  const action = asAction(entry.action);

  return (
    <TableRow>
      <TableCell className="whitespace-nowrap text-muted-foreground">
        {formatDateTime(entry.timestampUtc)}
      </TableCell>
      <TableCell>
        <Badge variant="outline" className="capitalize">
          {entry.entityType}
        </Badge>
      </TableCell>
      <TableCell>
        <Badge variant={ACTION_TONES[action] ?? "secondary"}>
          {ACTION_LABELS[action] ?? entry.action}
        </Badge>
      </TableCell>
      <TableCell className="max-w-[28rem]">
        <span className="block truncate font-medium text-foreground" title={entry.entityLabel}>
          {entry.entityLabel}
        </span>
      </TableCell>
      <TableCell className="text-muted-foreground">{entry.actor ?? "system"}</TableCell>
    </TableRow>
  );
}
