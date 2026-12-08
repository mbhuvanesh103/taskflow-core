import { queryOptions } from "@tanstack/react-query";

import { queryKeys, sharedQueryOptions } from "@/features/shared/query-keys";
import { apiClient } from "@/lib/api/client";
import { endpoints } from "@/lib/api/endpoints";
import type { NotificationItem } from "@/types/domain";

/**
 * Notifications feature service module.
 *
 * Backend contract mirrored exactly:
 * - GET /api/Notifications → GetNotificationsResponse(Notifications, Count)
 *
 * Nothing is stored server-side: the API derives the caller's notifications
 * from current real data (overdue tasks, tasks due within 24 hours, open
 * projects past their target end) and enforces the caller's scope itself. The
 * endpoint therefore accepts no filters; the component polls it to stay live.
 */

export interface GetNotificationsResponse {
  notifications: NotificationItem[];
  count: number;
}

export const notificationsQuery = (options?: { enabled?: boolean; refetchIntervalMs?: number }) =>
  queryOptions({
    queryKey: [...queryKeys.notifications, "list"] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<GetNotificationsResponse>(endpoints.notifications.list);
      return data;
    },
    enabled: options?.enabled ?? true,
    refetchInterval: options?.refetchIntervalMs ?? 60_000,
    refetchIntervalInBackground: false,
    ...sharedQueryOptions,
  });
