import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { describeApiError } from "@/lib/api/errors";
import { formatDateTime, formatRelativeTime } from "@/lib/format";
import { TASK_PRIORITY_TONE, TASK_STATUS_TONE } from "@/lib/status";
import { TASK_STATUS_LABELS } from "@/types/domain";
import type { DashboardTaskActivity } from "@/types/dashboard";

/**
 * A compact task list used for "recently created", "recently completed" and
 * "overdue" insights. The exact instant is exposed through `title` while the
 * visible label stays short and scannable.
 */
export function TaskActivityPanel({
  title,
  description,
  items,
  timestamp,
  timestampPrefix,
  emptyTitle,
  emptyDescription,
  isPending,
  error,
  onRetry,
  showStatus = false,
  showOverdueBadge = false,
}: {
  title: string;
  description: string;
  items: DashboardTaskActivity[] | undefined;
  timestamp: (item: DashboardTaskActivity) => string | null;
  timestampPrefix?: string | undefined;
  emptyTitle: string;
  emptyDescription: string;
  isPending: boolean;
  error: unknown;
  onRetry: () => void;
  showStatus?: boolean | undefined;
  showOverdueBadge?: boolean | undefined;
}) {
  const described = error ? describeApiError(error) : null;

  return (
    <Card className="flex flex-col">
      <CardHeader>
        <CardTitle className="text-base">{title}</CardTitle>
        <CardDescription>{description}</CardDescription>
      </CardHeader>
      <CardContent className="flex-1">
        {isPending ? (
          <div role="status" aria-live="polite" aria-label="Loading" className="space-y-4">
            {Array.from({ length: 4 }, (_, index) => (
              <div key={index} className="flex items-start justify-between gap-4">
                <div className="flex-1 space-y-2">
                  <Skeleton className="h-4 w-3/4 rounded-sm" />
                  <Skeleton className="h-3 w-1/2 rounded-sm" />
                </div>
                <Skeleton className="h-3 w-16 rounded-sm" />
              </div>
            ))}
          </div>
        ) : described ? (
          described.isForbidden ? (
            <RestrictedState
              className="min-h-[10rem]"
              description="Your role doesn't include these tasks."
            />
          ) : (
            <ErrorState
              className="min-h-[10rem]"
              description={described.message}
              onRetry={onRetry}
            />
          )
        ) : !items || items.length === 0 ? (
          <EmptyState className="min-h-[10rem]" title={emptyTitle} description={emptyDescription} />
        ) : (
          <ul className="divide-y divide-border">
            {items.map((item) => {
              const value = timestamp(item);

              return (
                <li
                  key={item.publicId}
                  className="flex items-start justify-between gap-3 py-3 first:pt-0 last:pb-0"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-foreground" title={item.title}>
                      {item.title}
                    </p>
                    <p className="mt-0.5 truncate text-xs text-muted-foreground">
                      {item.projectName ?? "Project unavailable"}
                    </p>
                    <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
                      {showStatus ? (
                        <Badge variant={TASK_STATUS_TONE[item.status] ?? "secondary"}>
                          {TASK_STATUS_LABELS[item.status] ?? item.status}
                        </Badge>
                      ) : null}
                      <Badge variant={TASK_PRIORITY_TONE[item.priority] ?? "secondary"}>
                        {item.priority}
                      </Badge>
                    </div>
                  </div>
                  <div className="shrink-0 text-right">
                    <p className="text-xs text-muted-foreground" title={formatDateTime(value)}>
                      {timestampPrefix ? `${timestampPrefix} ` : ""}
                      {formatRelativeTime(value)}
                    </p>
                    {showOverdueBadge ? (
                      <Badge variant="danger" className="mt-1">
                        Overdue
                      </Badge>
                    ) : null}
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </CardContent>
    </Card>
  );
}
