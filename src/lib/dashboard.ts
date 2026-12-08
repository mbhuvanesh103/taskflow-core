import type { UserRole } from "@/types/domain";

/** Completed tasks as a whole-number percentage, or 0 when there is no work. */
export function completionPercent(completed: number, total: number): number {
  if (total <= 0) return 0;
  return Math.round((completed / total) * 100);
}

/** Human-readable label for the server-derived dashboard scope. */
export function scopeLabel(scope: string | null | undefined): string {
  switch (scope) {
    case "Organization":
      return "Organization-wide";
    case "ManagedProjects":
      return "Projects you lead";
    case "AssignedTasks":
      return "Your assignments";
    default:
      return "Your scope";
  }
}

/** Page description tailored to the caller's server-validated role. */
export function dashboardDescription(role: UserRole | null): string {
  switch (role) {
    case "Admin":
      return "Organization-wide task, project and people insights, computed live from the API.";
    case "Manager":
      return "Tasks and progress for the projects you lead, plus your team's workload.";
    case "Employee":
      return "Your assigned tasks and personal progress, computed live from the API.";
    default:
      return "A live snapshot of the work visible to your role.";
  }
}
