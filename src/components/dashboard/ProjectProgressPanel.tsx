import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import { Skeleton } from "@/components/ui/skeleton";
import { describeApiError } from "@/lib/api/errors";
import { formatDateTime, formatRelativeTime } from "@/lib/format";
import { PROJECT_STATUS_TONE } from "@/lib/status";
import { PROJECT_STATUS_LABELS } from "@/types/domain";
import type { DashboardProjectInsight } from "@/types/dashboard";

/**
 * Project progress and recency, derived from real tasks. A project with no
 * tasks shows "No tasks yet" instead of a fabricated 0% progress bar.
 */
export function ProjectProgressPanel({
  items,
  isPending,
  error,
  onRetry,
  emptyDescription = "Create a project and add tasks to see progress here.",
}: {
  items: DashboardProjectInsight[] | undefined;
  isPending: boolean;
  error: unknown;
  onRetry: () => void;
  emptyDescription?: string | undefined;
}) {
  const described = error ? describeApiError(error) : null;

  return (
    <Card className="flex flex-col">
      <CardHeader>
        <CardTitle className="text-base">Project progress</CardTitle>
        <CardDescription>
          Task completion for the most recently updated projects in your scope.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex-1">
        {isPending ? (
          <div role="status" aria-live="polite" aria-label="Loading" className="space-y-5">
            {Array.from({ length: 4 }, (_, index) => (
              <div key={index} className="space-y-2">
                <div className="flex items-center justify-between gap-3">
                  <Skeleton className="h-4 w-1/2 rounded-sm" />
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
              description="Project progress is available to managers and admins."
            />
          ) : (
            <ErrorState
              className="min-h-[10rem]"
              description={described.message}
              onRetry={onRetry}
            />
          )
        ) : !items || items.length === 0 ? (
          <EmptyState
            className="min-h-[10rem]"
            title="No projects to show"
            description={emptyDescription}
          />
        ) : (
          <ul className="flex flex-col gap-5">
            {items.map((project) => (
              <li key={project.publicId} className="flex flex-col gap-2">
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div className="min-w-0">
                    <p
                      className="truncate text-sm font-medium text-foreground"
                      title={project.name}
                    >
                      {project.name}
                    </p>
                    <p className="font-mono text-xs text-muted-foreground">{project.code}</p>
                  </div>
                  <Badge variant={PROJECT_STATUS_TONE[project.status] ?? "secondary"}>
                    {PROJECT_STATUS_LABELS[project.status] ?? project.status}
                  </Badge>
                </div>

                {project.totalTasks === 0 ? (
                  <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
                    <span>No tasks yet — progress appears once work is added.</span>
                    {project.lastActivityAtUtc ? (
                      <span title={formatDateTime(project.lastActivityAtUtc)}>
                        Last activity {formatRelativeTime(project.lastActivityAtUtc)}
                      </span>
                    ) : null}
                  </div>
                ) : (
                  <>
                    <div className="flex items-center gap-3">
                      <Progress
                        value={project.completionPercent}
                        className="h-2 flex-1 bg-primary/15"
                        aria-label={`${project.name}: ${project.completionPercent}% of tasks completed`}
                      />
                      <span className="w-10 shrink-0 text-right text-xs font-medium tabular-nums text-foreground">
                        {project.completionPercent}%
                      </span>
                    </div>
                    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
                      <span>
                        {project.completedTasks.toLocaleString()} of{" "}
                        {project.totalTasks.toLocaleString()} tasks complete
                      </span>
                      {project.overdueTasks > 0 ? (
                        <Badge variant="danger">{project.overdueTasks} overdue</Badge>
                      ) : null}
                      {project.lastActivityAtUtc ? (
                        <span title={formatDateTime(project.lastActivityAtUtc)}>
                          Last activity {formatRelativeTime(project.lastActivityAtUtc)}
                        </span>
                      ) : null}
                    </div>
                  </>
                )}
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  );
}
