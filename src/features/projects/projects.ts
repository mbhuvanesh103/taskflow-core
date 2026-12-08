import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";

import { invalidateEntities, queryKeys, sharedQueryOptions } from "@/features/shared/query-keys";
import { apiClient } from "@/lib/api/client";
import { endpoints } from "@/lib/api/endpoints";
import type { ProjectDetail, ProjectStatus, ProjectSummary, PublicId } from "@/types/domain";

/**
 * Projects feature service module.
 *
 * Backend contracts mirrored exactly:
 * - POST   /api/Projects                              → CreateProjectRequest(Name, Code, DepartmentId, ManagerId, Description, Status, StartDateUtc, TargetEndDateUtc)
 * - GET    /api/Projects?search=&status=&departmentId=&managerId=
 *                                                      → GetAllProjectsResponse(Projects, Count, TotalCount)
 * - GET    /api/Projects/{publicId}                   → ProjectDetail(+ total/completed/pending/overdue tasks and distinct assignees)
 * - PUT    /api/Projects/{publicId}                   → UpdateProjectRequest(same shape, no id in body)
 * - DELETE /api/Projects/{publicId}                   → 204, soft delete (409 while tasks exist)
 *
 * Status is one of the real backend names: Planned, Active, OnHold, Completed,
 * Cancelled. Ownership is decided by the API from the token: a Manager creating
 * a project always becomes its manager regardless of what the body says, and a
 * Manager may only change projects they lead. The UI never asserts ownership.
 */

export interface GetAllProjectsResponse {
  projects: ProjectSummary[];
  count: number;
  totalCount: number;
}

export interface ProjectsListFilters {
  search?: string | undefined;
  status?: ProjectStatus | undefined;
  departmentId?: PublicId | undefined;
  managerId?: PublicId | undefined;
}

export interface ProjectPayload {
  name: string;
  code: string;
  departmentId: PublicId;
  managerId: PublicId;
  description: string | null;
  status: ProjectStatus;
  startDateUtc: string | null;
  targetEndDateUtc: string | null;
}

export const projectsListQuery = (options?: ProjectsListFilters & { enabled?: boolean }) => {
  // Keep the cache key aligned with exactly the filters sent to the server.
  // The empty search string is normalized to null so clearing the field does
  // not create a second cache entry with identical results.
  const filters = {
    search: options?.search?.trim() || null,
    status: options?.status ?? null,
    departmentId: options?.departmentId ?? null,
    managerId: options?.managerId ?? null,
  };

  const params: Record<string, string> = {};
  if (filters.search) params["search"] = filters.search;
  if (filters.status) params["status"] = filters.status;
  if (filters.departmentId) params["departmentId"] = filters.departmentId;
  if (filters.managerId) params["managerId"] = filters.managerId;

  return queryOptions({
    queryKey: [...queryKeys.projects, "list", filters] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<GetAllProjectsResponse>(endpoints.projects.list, {
        params: Object.keys(params).length > 0 ? params : undefined,
      });
      return data;
    },
    enabled: options?.enabled ?? true,
    ...sharedQueryOptions,
  });
};

export const projectDetailQuery = (publicId: PublicId) =>
  queryOptions({
    queryKey: [...queryKeys.projects, "detail", publicId] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<ProjectDetail>(endpoints.projects.byId(publicId));
      return data;
    },
    ...sharedQueryOptions,
  });

export function useCreateProject() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (payload: ProjectPayload) => {
      const { data } = await apiClient.post<ProjectSummary>(endpoints.projects.list, payload);
      return data;
    },
    onSuccess: () => invalidateEntities(queryClient, ["projects", "dashboard"]),
  });
}

export function useUpdateProject() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ publicId, ...payload }: ProjectPayload & { publicId: PublicId }) => {
      const { data } = await apiClient.put<ProjectSummary>(
        endpoints.projects.byId(publicId),
        payload,
      );
      return data;
    },
    onSuccess: () => invalidateEntities(queryClient, ["projects", "dashboard"]),
  });
}

/**
 * Soft delete: the server marks the row deleted and cancels the project, and
 * refuses with a 409 while the project still carries tasks.
 */
export function useDeleteProject() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (publicId: PublicId) => {
      await apiClient.delete(endpoints.projects.byId(publicId));
    },
    onSuccess: () => invalidateEntities(queryClient, ["projects", "tasks", "dashboard"]),
  });
}
