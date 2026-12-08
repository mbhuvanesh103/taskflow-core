import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { describeApiError } from "@/lib/api/errors";
import { cn } from "@/lib/utils";
import type { StatusTone } from "@/lib/status";
import type { DashboardCount } from "@/types/dashboard";

/**
 * A grouped counter panel (status, priority, role, …). Bars show each bucket's
 * share of the total, so the visual length and the printed count always agree.
 */
export function BreakdownPanel({
  title,
  description,
  counts,
  labels,
  tones,
  barClasses,
  isPending,
  error,
  onRetry,
  emptyTitle = "No activity yet",
  emptyDescription = "Counters appear as work is recorded.",
}: {
  title: string;
  description: string;
  counts: DashboardCount[] | undefined;
  labels?: Record<string, string> | undefined;
  tones?: Record<string, StatusTone> | undefined;
  barClasses?: Record<string, string> | undefined;
  isPending: boolean;
  error: unknown;
  onRetry: () => void;
  emptyTitle?: string | undefined;
  emptyDescription?: string | undefined;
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
          <div role="status" aria-live="polite" aria-label="Loading" className="space-y-3">
            {Array.from({ length: 4 }, (_, index) => (
              <Skeleton key={index} className="h-6 w-full rounded-md" />
            ))}
          </div>
        ) : described ? (
          described.isForbidden ? (
            <RestrictedState
              className="min-h-[10rem]"
              description="Your role doesn't include these figures."
            />
          ) : (
            <ErrorState
              className="min-h-[10rem]"
              description={described.message}
              onRetry={onRetry}
            />
          )
        ) : !counts || counts.length === 0 ? (
          <EmptyState className="min-h-[10rem]" title={emptyTitle} description={emptyDescription} />
        ) : (
          <CountList counts={counts} labels={labels} tones={tones} barClasses={barClasses} />
        )}
      </CardContent>
    </Card>
  );
}

function CountList({
  counts,
  labels,
  tones,
  barClasses,
}: {
  counts: DashboardCount[];
  labels?: Record<string, string> | undefined;
  tones?: Record<string, StatusTone> | undefined;
  barClasses?: Record<string, string> | undefined;
}) {
  const total = counts.reduce((sum, entry) => sum + entry.count, 0);

  return (
    <ul className="flex flex-col gap-3">
      {counts.map((entry) => {
        const label = labels?.[entry.key] ?? entry.key;
        const share = total === 0 ? 0 : (entry.count / total) * 100;
        const width = entry.count === 0 ? 0 : Math.max(4, share);

        return (
          <li
            key={entry.key}
            className="flex items-center gap-3"
            title={`${label}: ${entry.count.toLocaleString()} (${Math.round(share)}%)`}
          >
            <span className="w-24 shrink-0 truncate text-sm text-foreground sm:w-28">{label}</span>
            <span aria-hidden="true" className="h-2 flex-1 overflow-hidden rounded-full bg-muted">
              <span
                className={cn("block h-full rounded-full", barClasses?.[entry.key] ?? "bg-primary")}
                style={{ width: `${width}%` }}
              />
            </span>
            <Badge
              variant={tones?.[entry.key] ?? "secondary"}
              className="min-w-9 justify-center tabular-nums"
            >
              {entry.count.toLocaleString()}
            </Badge>
          </li>
        );
      })}
    </ul>
  );
}
