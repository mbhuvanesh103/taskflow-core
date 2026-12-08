import { ChevronLeft, ChevronRight } from "lucide-react";
import type { ReactNode } from "react";

import { LoadingRows } from "@/components/common/LoadingState";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorState } from "@/components/common/ErrorState";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { cn } from "@/lib/utils";

export type ListState = "loading" | "error" | "empty" | "ready" | "restricted";

/**
 * Reusable table shell for every management page: caption, column headers, and
 * the shared loading / empty / error branches in one place.
 */
export function DataTableShell({
  caption,
  columns,
  state,
  children,
  emptyTitle,
  emptyDescription,
  emptyAction,
  onRetry,
  className,
  tableClassName,
}: {
  caption: string;
  columns: readonly string[];
  state: ListState;
  children?: ReactNode;
  emptyTitle?: string;
  emptyDescription?: string;
  emptyAction?: ReactNode;
  onRetry?: () => void;
  className?: string;
  tableClassName?: string;
}) {
  if (state === "loading") return <LoadingRows columns={columns.length} />;
  if (state === "error") return <ErrorState onRetry={onRetry} />;
  if (state === "empty") {
    return (
      <EmptyState
        title={emptyTitle}
        description={emptyDescription}
        action={emptyAction}
        className={className}
      />
    );
  }

  return (
    <div
      className={cn("w-full overflow-hidden rounded-lg border border-border bg-card", className)}
    >
      <Table className={cn("min-w-[40rem] [&_td]:px-3 [&_th]:px-3", tableClassName)}>
        <caption className="sr-only">{caption}</caption>
        <TableHeader className="bg-muted/40">
          <TableRow className="hover:bg-transparent">
            {columns.map((column) => (
              <TableHead
                key={column}
                scope="col"
                className="h-11 text-xs font-medium tracking-wide text-muted-foreground uppercase"
              >
                {column}
              </TableHead>
            ))}
          </TableRow>
        </TableHeader>
        <TableBody>{children}</TableBody>
      </Table>
    </div>
  );
}

/** Reusable page-size aware pagination bar matching the API's PagedResult. */
export function PaginationBar({
  page,
  pageSize,
  totalCount,
  onPageChange,
}: {
  page: number;
  pageSize: number;
  totalCount: number;
  onPageChange?: (page: number) => void;
}) {
  const totalPages = Math.max(1, Math.ceil(totalCount / Math.max(1, pageSize)));
  const from = totalCount === 0 ? 0 : (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, totalCount);

  return (
    <nav
      aria-label="Pagination"
      className="flex flex-wrap items-center justify-between gap-3 text-sm text-muted-foreground"
    >
      <p aria-live="polite">
        Showing {from}–{to} of {totalCount}
      </p>
      <div className="flex items-center gap-2">
        <Button
          size="sm"
          variant="outline"
          disabled={page <= 1}
          onClick={() => onPageChange?.(page - 1)}
        >
          <ChevronLeft aria-hidden="true" />
          Previous
        </Button>
        <span className="px-1 tabular-nums">
          Page {page} of {totalPages}
        </span>
        <Button
          size="sm"
          variant="outline"
          disabled={page >= totalPages}
          onClick={() => onPageChange?.(page + 1)}
        >
          Next
          <ChevronRight aria-hidden="true" />
        </Button>
      </div>
    </nav>
  );
}
