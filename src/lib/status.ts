import type { ProjectStatus, TaskPriority, TaskStatus } from "@/types/domain";

/**
 * One place that maps domain enums to visual tones, so status and priority
 * colours mean the same thing on every screen. Tones line up with the Badge
 * variants in `components/ui/badge.tsx`.
 */
export type StatusTone = "success" | "warning" | "info" | "danger" | "secondary" | "outline";

const projectStatusTone: Record<ProjectStatus, StatusTone> = {
  Planned: "info",
  Active: "success",
  OnHold: "warning",
  Completed: "secondary",
  Cancelled: "danger",
};

const taskStatusTone: Record<TaskStatus, StatusTone> = {
  Todo: "secondary",
  InProgress: "info",
  Review: "warning",
  Completed: "success",
  Blocked: "danger",
};

const taskPriorityTone: Record<TaskPriority, StatusTone> = {
  Low: "secondary",
  Medium: "info",
  High: "warning",
  Critical: "danger",
};

const projectStatusBar: Record<ProjectStatus, string> = {
  Planned: "bg-info",
  Active: "bg-success",
  OnHold: "bg-warning",
  Completed: "bg-muted-foreground/50",
  Cancelled: "bg-destructive",
};

const taskStatusBar: Record<TaskStatus, string> = {
  Todo: "bg-muted-foreground/50",
  InProgress: "bg-info",
  Review: "bg-warning",
  Completed: "bg-success",
  Blocked: "bg-destructive",
};

const taskPriorityBar: Record<TaskPriority, string> = {
  Low: "bg-muted-foreground/50",
  Medium: "bg-info",
  High: "bg-warning",
  Critical: "bg-destructive",
};

export const PROJECT_STATUS_TONE: Record<string, StatusTone> = projectStatusTone;
export const TASK_STATUS_TONE: Record<string, StatusTone> = taskStatusTone;
export const TASK_PRIORITY_TONE: Record<string, StatusTone> = taskPriorityTone;

export const PROJECT_STATUS_BAR: Record<string, string> = projectStatusBar;
export const TASK_STATUS_BAR: Record<string, string> = taskStatusBar;
export const TASK_PRIORITY_BAR: Record<string, string> = taskPriorityBar;
