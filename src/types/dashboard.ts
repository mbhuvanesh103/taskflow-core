/**
 * Frontend mirrors of the Phase 12 Dashboard read models
 * (Application/Common/Models/Dashboard/*). Counts only — never entities,
 * internal ids, or personal data. `null` means "not entitled", not zero.
 */

import type { ProjectStatus, TaskPriority, TaskStatus } from "@/types/domain";

export interface DashboardCount {
  key: string;
  count: number;
}

/** Mirrors DashboardSummary.cs */
export interface DashboardSummary {
  totalUsers: number | null;
  activeUsers: number | null;
  totalDepartments: number | null;
  activeDepartments: number | null;
  totalProjects: number | null;
  activeProjects: number | null;
  totalTasks: number;
  completedTasks: number;
  pendingTasks: number;
  overdueTasks: number;
  dueTodayTasks: number;
}

/** Mirrors DashboardTaskActivity.cs */
export interface DashboardTaskActivity {
  publicId: string;
  title: string;
  projectId: string;
  projectName: string | null;
  priority: TaskPriority;
  status: TaskStatus;
  dueDateUtc: string | null;
  completedAtUtc: string | null;
  createdAtUtc: string | null;
}

/** Mirrors DashboardWorkloadItem.cs */
export interface DashboardWorkloadItem {
  userPublicId: string;
  userName: string;
  activeTasks: number;
  overdueTasks: number;
  completedTasks: number;
}

/** Mirrors DashboardTaskMetrics.cs */
export interface DashboardTaskMetrics {
  total: number;
  completed: number;
  pending: number;
  overdue: number;
  dueToday: number;
  unassigned: number;
  byStatus: DashboardCount[];
  byPriority: DashboardCount[];
  recentlyCreated: DashboardTaskActivity[];
  recentlyCompleted: DashboardTaskActivity[];
  overdueTasks: DashboardTaskActivity[];
  workload: DashboardWorkloadItem[] | null;
}

/** Mirrors DashboardProjectInsight.cs */
export interface DashboardProjectInsight {
  publicId: string;
  name: string;
  code: string;
  status: ProjectStatus;
  lastActivityAtUtc: string | null;
  totalTasks: number;
  completedTasks: number;
  overdueTasks: number;
  completionPercent: number;
}

/** Mirrors DashboardProjectMetrics.cs */
export interface DashboardProjectMetrics {
  total: number;
  active: number;
  taskTotal: number;
  taskCompleted: number;
  byStatus: DashboardCount[];
  recent: DashboardProjectInsight[];
}

/** Mirrors DashboardUserMetrics.cs */
export interface DashboardUserMetrics {
  totalUsers: number;
  activeUsers: number;
  inactiveUsers: number;
  byRole: DashboardCount[];
  totalDepartments: number;
  activeDepartments: number;
}

export interface GetDashboardSummaryResponse {
  summary: DashboardSummary;
  scope: string;
  generatedAtUtc: string;
}

export interface GetTaskDashboardResponse {
  tasks: DashboardTaskMetrics;
  scope: string;
  generatedAtUtc: string;
}

export interface GetProjectDashboardResponse {
  projects: DashboardProjectMetrics;
  scope: string;
  generatedAtUtc: string;
}

export interface GetUserDashboardResponse {
  people: DashboardUserMetrics;
  scope: string;
  generatedAtUtc: string;
}
