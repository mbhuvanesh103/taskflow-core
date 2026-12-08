import type { LucideIcon } from "lucide-react";

import { Card } from "@/components/ui/card";
import { cn } from "@/lib/utils";

export type KpiTone = "primary" | "success" | "warning" | "info" | "danger";

const toneClasses: Record<KpiTone, string> = {
  primary: "bg-primary/10 text-primary",
  success: "bg-success/10 text-success",
  warning: "bg-warning/10 text-warning",
  info: "bg-info/10 text-info",
  danger: "bg-destructive/10 text-destructive",
};

/**
 * One headline metric. A `null` value means the API deliberately withheld the
 * figure for this role, so it is rendered as "Not available" rather than 0.
 */
export function KpiCard({
  label,
  value,
  hint,
  icon: Icon,
  tone = "primary",
  suffix = "",
}: {
  label: string;
  value: number | null;
  hint?: string | undefined;
  icon: LucideIcon;
  tone?: KpiTone;
  suffix?: string;
}) {
  return (
    <Card className="p-5">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
            {label}
          </p>
          <p className="mt-2 text-3xl font-semibold tracking-tight tabular-nums text-foreground">
            {value === null ? (
              <span className="text-base font-medium text-muted-foreground">Not available</span>
            ) : (
              <>
                {value.toLocaleString()}
                {suffix}
              </>
            )}
          </p>
        </div>
        <span
          aria-hidden="true"
          className={cn("grid size-9 shrink-0 place-items-center rounded-lg", toneClasses[tone])}
        >
          <Icon className="size-4" />
        </span>
      </div>
      {hint ? <p className="mt-2 text-xs text-muted-foreground">{hint}</p> : null}
    </Card>
  );
}
