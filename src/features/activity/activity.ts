import { queryOptions } from "@tanstack/react-query";

import { queryKeys, sharedQueryOptions } from "@/features/shared/query-keys";
import { apiClient } from "@/lib/api/client";
import { endpoints } from "@/lib/api/endpoints";
import type { ActivityEntry, ActivityEntityType } from "@/types/domain";

/**
 * Activity feature service module (Administrator-only on the backend — the
 * policy, not the UI, is the boundary).
 *
 * Backend contract mirrored exactly:
 * - GET /api/Activity?entityType=&limit= → GetActivityResponse(Activities, Count, TotalCount)
 *
 * Every entry is derived from the real audit stamps the persistence layer
 * writes on commit: creation, last modification, completion (tasks) and soft
 * deletion. Rows are ordered newest first; the endpoint never stores anything.
 */

export interface GetActivityResponse {
  activities: ActivityEntry[];
  count: number;
  totalCount: number;
}

export interface ActivityFilters {
  entityType?: ActivityEntityType | undefined;
  limit?: number | undefined;
}

export const activityListQuery = (options?: ActivityFilters & { enabled?: boolean }) => {
  const filters = {
    entityType: options?.entityType ?? null,
    limit: options?.limit ?? null,
  };

  const params: Record<string, string> = {};
  if (filters.entityType) params["entityType"] = filters.entityType;
  if (filters.limit) params["limit"] = String(filters.limit);

  return queryOptions({
    queryKey: [...queryKeys.activity, "list", filters] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<GetActivityResponse>(endpoints.activity.list, {
        params: Object.keys(params).length > 0 ? params : undefined,
      });
      return data;
    },
    enabled: options?.enabled ?? true,
    ...sharedQueryOptions,
  });
};
