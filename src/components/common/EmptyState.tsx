import { Inbox } from "lucide-react";
import type { ReactNode } from "react";

import { cn } from "@/lib/utils";

/** Reusable "nothing here yet" state for lists and dashboards. */
export function EmptyState({
  title = "Nothing to show yet",
  description,
  action,
  icon,
  className,
}: {
  title?: string | undefined;
  description?: string | undefined;
  action?: ReactNode | undefined;
  icon?: ReactNode | undefined;
  className?: string | undefined;
}) {
  return (
    <div
      role="status"
      className={cn(
        "flex min-h-[14rem] flex-col items-center justify-center gap-2 rounded-lg border border-dashed border-border bg-card px-6 py-12 text-center",
        className,
      )}
    >
      <span className="mb-1 grid size-10 place-items-center rounded-full bg-muted text-muted-foreground">
        {icon ?? <Inbox aria-hidden="true" className="size-5" />}
      </span>
      <h3 className="text-sm font-semibold text-foreground">{title}</h3>
      {description ? <p className="max-w-sm text-sm text-muted-foreground">{description}</p> : null}
      {action ? <div className="mt-3">{action}</div> : null}
    </div>
  );
}
