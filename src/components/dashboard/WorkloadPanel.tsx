import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { describeApiError } from "@/lib/api/errors";
import { initials } from "@/lib/format";
import type { DashboardWorkloadItem } from "@/types/dashboard";

/**
 * Assignee workload inside the caller's scope. Only rendered for Admins and
 * Managers; the API returns `null` for an Employee, who may only read their own
 * assignments.
 */
export function WorkloadPanel({
  items,
  isPending,
  error,
  onRetry,
  description,
}: {
  items: DashboardWorkloadItem[] | null | undefined;
  isPending: boolean;
  error: unknown;
  onRetry: () => void;
  description: string;
}) {
  const described = error ? describeApiError(error) : null;
  const maxActive = Math.max(1, ...(items ?? []).map((item) => item.activeTasks));

  return (
    <Card className="flex flex-col">
      <CardHeader>
        <CardTitle className="text-base">Team workload</CardTitle>
        <CardDescription>{description}</CardDescription>
      </CardHeader>
      <CardContent className="flex-1">
        {isPending ? (
          <div role="status" aria-live="polite" aria-label="Loading" className="space-y-5">
            {Array.from({ length: 4 }, (_, index) => (
              <div key={index} className="space-y-2">
                <div className="flex items-center justify-between gap-3">
                  <div className="flex items-center gap-2">
                    <Skeleton className="size-8 rounded-full" />
                    <Skeleton className="h-4 w-28 rounded-sm" />
                  </div>
                  <Skeleton className="h-5 w-16 rounded-full" />
                </div>
                <Skeleton className="h-2 w-full rounded-full" />
              </div>
            ))}
          </div>
        ) : described ? (
          described.isForbidden ? (
            <RestrictedState
              className="min-h-[10rem]"
              description="Workload is available to managers and admins."
            />
          ) : (
            <ErrorState
              className="min-h-[10rem]"
              description={described.message}
              onRetry={onRetry}
            />
          )
        ) : items === null ? (
          <RestrictedState
            className="min-h-[10rem]"
            description="Workload is available to managers and admins."
          />
        ) : !items || items.length === 0 ? (
          <EmptyState
            className="min-h-[10rem]"
            title="No active assignments"
            description="Open tasks assigned to people will appear here."
          />
        ) : (
          <ul className="flex flex-col gap-5">
            {items.map((item) => (
              <li key={item.userPublicId} className="flex flex-col gap-2">
                <div className="flex items-center justify-between gap-3">
                  <div className="flex min-w-0 items-center gap-2">
                    <span
                      aria-hidden="true"
                      className="grid size-8 shrink-0 place-items-center rounded-full bg-muted text-xs font-semibold text-muted-foreground"
                    >
                      {initials(item.userName)}
                    </span>
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-foreground">
                        {item.userName}
                      </p>
                      <p className="text-xs text-muted-foreground">
                        {item.activeTasks.toLocaleString()} open ·{" "}
                        {item.completedTasks.toLocaleString()} completed
                      </p>
                    </div>
                  </div>
                  <Badge
                    variant={item.overdueTasks > 0 ? "danger" : "secondary"}
                    className="shrink-0 tabular-nums"
                  >
                    {item.overdueTasks > 0
                      ? `${item.overdueTasks.toLocaleString()} overdue`
                      : `${item.activeTasks.toLocaleString()} open`}
                  </Badge>
                </div>
                <div aria-hidden="true" className="h-2 overflow-hidden rounded-full bg-muted">
                  <div
                    className="h-full rounded-full bg-primary"
                    style={{ width: `${(item.activeTasks / maxActive) * 100}%` }}
                  />
                </div>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  );
}
