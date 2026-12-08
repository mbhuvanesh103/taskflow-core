import { useQuery } from "@tanstack/react-query";
import { AlertTriangle, Bell, CalendarClock, Clock } from "lucide-react";

import { useAuth } from "@/auth/auth-context";
import { useCapability } from "@/auth/RoleGate";
import { notificationsQuery } from "@/features/notifications/notifications";
import { formatDate } from "@/lib/format";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import type { NotificationItem } from "@/types/domain";

const SEVERITY_STYLES: Record<NotificationItem["severity"], string> = {
  high: "text-destructive",
  medium: "text-amber-600 dark:text-amber-400",
  low: "text-muted-foreground",
};

function iconFor(item: NotificationItem) {
  const className = cn("mt-0.5 size-4 shrink-0", SEVERITY_STYLES[item.severity]);
  switch (item.type) {
    case "overdue-task":
      return <AlertTriangle aria-hidden="true" className={className} />;
    case "due-soon-task":
      return <Clock aria-hidden="true" className={className} />;
    case "project-past-target-end":
      return <CalendarClock aria-hidden="true" className={className} />;
  }
}

function timestampLabel(item: NotificationItem) {
  return item.type === "project-past-target-end"
    ? `Target end ${formatDate(item.timestampUtc)}`
    : `Due ${formatDate(item.timestampUtc)}`;
}

/**
 * Header bell backed by the derived-notifications endpoint. All roles may
 * receive notifications; the server decides what each caller can see. Polls
 * every minute while the app is visible; hides itself when signed out.
 */
export function NotificationsBell() {
  const { user } = useAuth();
  const canView = useCapability("viewTasks");

  const notifications = useQuery(
    notificationsQuery({ enabled: Boolean(user) && canView, refetchIntervalMs: 60_000 }),
  );

  if (!user) return null;

  const items = notifications.data?.notifications ?? [];
  const count = notifications.data?.count ?? 0;

  return (
    <Popover>
      <PopoverTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          size="icon"
          className="relative size-9 hover:bg-accent"
          aria-label={`Notifications (${count})`}
        >
          <Bell aria-hidden="true" className="size-4" />
          {count > 0 ? (
            <span
              aria-hidden="true"
              className="absolute -top-0.5 -right-0.5 grid h-4 min-w-4 place-items-center rounded-full bg-destructive px-1 text-[10px] font-semibold text-destructive-foreground"
            >
              {count > 9 ? "9+" : count}
            </span>
          ) : null}
        </Button>
      </PopoverTrigger>
      <PopoverContent align="end" className="w-80 p-0">
        <div className="flex items-center justify-between border-b border-border px-4 py-2">
          <p className="text-sm font-semibold text-foreground">Notifications</p>
          <p aria-live="polite" className="text-xs text-muted-foreground">
            {notifications.isPending ? "Loading…" : count === 0 ? "All clear" : `${count} active`}
          </p>
        </div>
        <div className="max-h-80 overflow-y-auto" role="region" aria-label="Notification list">
          {notifications.isError ? (
            <p className="px-4 py-6 text-center text-sm text-muted-foreground">
              Notifications are currently unavailable.
            </p>
          ) : notifications.isPending ? (
            <p className="px-4 py-6 text-center text-sm text-muted-foreground">Loading…</p>
          ) : items.length === 0 ? (
            <p className="px-4 py-6 text-center text-sm text-muted-foreground">
              Nothing needs your attention right now.
            </p>
          ) : (
            <ul className="flex flex-col divide-y divide-border">
              {items.map((item) => (
                <li key={`${item.type}:${item.entityPublicId}`} className="flex gap-2 px-4 py-2.5">
                  {iconFor(item)}
                  <div className="min-w-0">
                    <p className="text-sm font-medium text-foreground">{item.message}</p>
                    <p className="mt-0.5 text-xs text-muted-foreground">{timestampLabel(item)}</p>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </PopoverContent>
    </Popover>
  );
}
