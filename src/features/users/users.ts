import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";

import { invalidateEntities, queryKeys, sharedQueryOptions } from "@/features/shared/query-keys";
import { apiClient } from "@/lib/api/client";
import { endpoints } from "@/lib/api/endpoints";
import type { PublicId, UserRole, UserSummary } from "@/types/domain";

/**
 * Users feature service module. Every HTTP call for the User aggregate lives
 * here and goes through the shared apiClient — no component ever calls axios or
 * fetch directly. Identifiers are always the backend's PublicId (Guid string);
 * internal database ids are never modelled.
 *
 * Backend contracts mirrored exactly:
 * - POST   /api/Users                → CreateUserCommand(FirstName, LastName, Email, EmployeeCode, DepartmentId, Role?, IsActive?)
 * - GET    /api/Users                → GetAllUsersResponse(Users, Count, TotalCount)
 *          query: ?departmentId=&search=&role=&isActive=
 * - GET    /api/Users/{publicId}     → UserSummary-shaped response
 * - PUT    /api/Users/{publicId}     → UpdateUserCommand(FirstName, LastName, Email, DepartmentId, IsActive?, Role?, EmployeeCode?)
 * - DELETE /api/Users/{publicId}     → 204, server-side soft delete
 *
 * SECURITY: the caller identity, the caller's role and the password hash are
 * never part of a request or response here. Role and status changes are
 * authorized again by the API (Admin-only); the UI merely mirrors that.
 */

export interface GetAllUsersResponse {
  users: UserSummary[];
  count: number;
  totalCount: number;
}

export interface UsersListFilters {
  departmentId?: PublicId | undefined;
  search?: string | undefined;
  role?: UserRole | undefined;
  isActive?: boolean | undefined;
}

export interface CreateUserPayload {
  firstName: string;
  lastName: string;
  email: string;
  employeeCode: string;
  departmentId: PublicId;
  role: UserRole;
  isActive: boolean;
}

export interface UpdateUserPayload {
  firstName: string;
  lastName: string;
  email: string;
  employeeCode: string;
  departmentId: PublicId;
  role: UserRole;
  isActive: boolean;
}

export const usersListQuery = (options?: UsersListFilters & { enabled?: boolean }) => {
  // Keep the cache key aligned with exactly the filters sent to the server. The
  // empty search string is normalized to null so typing then clearing does not
  // create a second cache entry with identical results.
  const filters = {
    departmentId: options?.departmentId ?? null,
    search: options?.search?.trim() || null,
    role: options?.role ?? null,
    isActive: options?.isActive ?? null,
  };

  const params: Record<string, string | boolean> = {};
  if (filters.departmentId) params["departmentId"] = filters.departmentId;
  if (filters.search) params["search"] = filters.search;
  if (filters.role) params["role"] = filters.role;
  if (filters.isActive !== null) params["isActive"] = filters.isActive;

  return queryOptions({
    queryKey: [...queryKeys.users, "list", filters] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<GetAllUsersResponse>(endpoints.users.list, {
        params: Object.keys(params).length > 0 ? params : undefined,
      });
      return data;
    },
    enabled: options?.enabled ?? true,
    ...sharedQueryOptions,
  });
};

export const userDetailQuery = (publicId: PublicId) =>
  queryOptions({
    queryKey: [...queryKeys.users, "detail", publicId] as const,
    queryFn: async () => {
      const { data } = await apiClient.get<UserSummary>(endpoints.users.byId(publicId));
      return data;
    },
    ...sharedQueryOptions,
  });

export function useCreateUser() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (payload: CreateUserPayload) => {
      const { data } = await apiClient.post<UserSummary>(endpoints.users.list, payload);
      return data;
    },
    onSuccess: () => invalidateEntities(queryClient, ["users", "dashboard"]),
  });
}

export function useUpdateUser() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ publicId, ...payload }: UpdateUserPayload & { publicId: PublicId }) => {
      const { data } = await apiClient.put<UserSummary>(endpoints.users.byId(publicId), payload);
      return data;
    },
    onSuccess: () => invalidateEntities(queryClient, ["users", "dashboard"]),
  });
}

/** Soft delete: the server marks the row deleted; the row is never removed. */
export function useDeleteUser() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (publicId: PublicId) => {
      await apiClient.delete(endpoints.users.byId(publicId));
    },
    onSuccess: () => invalidateEntities(queryClient, ["users", "dashboard"]),
  });
}
