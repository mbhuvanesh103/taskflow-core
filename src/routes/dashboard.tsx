import { useQuery } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import {
  Activity,
  AlertTriangle,
  Building2,
  CalendarClock,
  CheckCircle2,
  FolderKanban,
  ListChecks,
  RefreshCw,
  Users,
} from "lucide-react";

import { useAuth } from "@/auth/auth-context";
import { ProtectedRoute } from "@/auth/ProtectedRoute";
import { Can, useCapability } from "@/auth/RoleGate";
import { ErrorState, RestrictedState } from "@/components/common/ErrorState";
import { LoadingCards } from "@/components/common/LoadingState";
import { BreakdownPanel } from "@/components/dashboard/BreakdownPanel";
import { KpiCard } from "@/components/dashboard/KpiCard";
import { ProjectProgressPanel } from "@/components/dashboard/ProjectProgressPanel";
import { SectionHeading } from "@/components/dashboard/SectionHeading";
import { TaskActivityPanel } from "@/components/dashboard/TaskActivityPanel";
import { WorkloadPanel } from "@/components/dashboard/WorkloadPanel";
import { AppLayout } from "@/components/layout/AppLayout";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import {
  dashboardPeopleQuery,
  dashboardProjectsQuery,
  dashboardSummaryQuery,
  dashboardTasksQuery,
} from "@/features/dashboard/queries";
import { describeApiError } from "@/lib/api/errors";
import { completionPercent, dashboardDescription, scopeLabel } from "@/lib/dashboard";
import { formatDateTime, formatRelativeTime } from "@/lib/format";
import {
  PROJECT_STATUS_BAR,
  PROJECT_STATUS_TONE,
  TASK_PRIORITY_BAR,
  TASK_PRIORITY_TONE,
  TASK_STATUS_BAR,
  TASK_STATUS_TONE,
} from "@/lib/status";
import { cn } from "@/lib/utils";
import { PROJECT_STATUS_LABELS, TASK_STATUS_LABELS } from "@/types/domain";
import type {
  DashboardCount,
  DashboardProjectMetrics,
  DashboardSummary,
  DashboardTaskMetrics,
} from "@/types/dashboard";

export const Route = createFileRoute("/dashboard")({
  head: () => ({
    meta: [
      { title: "Dashboard — TaskFlow Core" },
      {
        name: "description",
        content:
          "Live task, project, workload and people insights for the TaskFlow Core workspace.",
      },
      { property: "og:title", content: "Dashboard — TaskFlow Core" },
      {
        property: "og:description",
        content: "Task, project, workload and people insights for your organisation.",
      },
    ],
  }),
  component: DashboardPage,
});

function DashboardPage() {
  const { role } = useAuth();
  const canSeeProjects = useCapability("viewProjectDashboard");

  return (
    <ProtectedRoute>
      <AppLayout
        title="Dashboard"
        description={dashboardDescription(role)}
        actions={
          <>
            <Can do="viewTasks">
              <Button asChild size="sm" variant="outline">
                <Link to="/tasks">Open tasks</Link>
              </Button>
            </Can>
            {canSeeProjects ? (
              <Button asChild size="sm" variant="outline">
                <Link to="/projects">Open projects</Link>
              </Button>
            ) : null}
            <Can do="manageUsers">
              <Button asChild size="sm" variant="outline">
                <Link to="/users">Manage users</Link>
              </Button>
            </Can>
          </>
        }
      >
        <DashboardContent />
      </AppLayout>
    </ProtectedRoute>
  );
}

function DashboardContent() {
  const canSeeProjects = useCapability("viewProjectDashboard");
  const canSeePeople = useCapability("viewPeopleDashboard");

  const summary = useQuery(dashboardSummaryQuery());
  const tasks = useQuery(dashboardTasksQuery());
  const projects = useQuery(dashboardProjectsQuery(canSeeProjects));
  const people = useQuery(dashboardPeopleQuery(canSeePeople));

  const isFetching =
    summary.isFetching ||
    tasks.isFetching ||
    (canSeeProjects && projects.isFetching) ||
    (canSeePeople && people.isFetching);

  function refreshAll() {
    void Promise.all([
      summary.refetch(),
      tasks.refetch(),
      ...(canSeeProjects ? [projects.refetch()] : []),
      ...(canSeePeople ? [people.refetch()] : []),
    ]);
  }

  const summaryError = summary.isError ? describeApiError(summary.error) : null;
  const tasksError = tasks.isError ? describeApiError(tasks.error) : null;
  const projectsError = projects.isError ? describeApiError(projects.error) : null;
  const peopleError = people.isError ? describeApiError(people.error) : null;

  return (
    <div className="flex flex-col gap-8">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-border bg-card px-4 py-3">
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant="outline">{scopeLabel(summary.data?.scope)}</Badge>
          {summary.data?.generatedAtUtc ? (
            <span
              className="text-xs text-muted-foreground"
              title={formatDateTime(summary.data.generatedAtUtc)}
            >
              Updated {formatRelativeTime(summary.data.generatedAtUtc)}
            </span>
          ) : (
            <span className="text-xs text-muted-foreground">Waiting for the API…</span>
          )}
        </div>
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={refreshAll}
          disabled={isFetching}
          aria-label="Refresh dashboard"
        >
          <RefreshCw aria-hidden="true" className={cn("size-4", isFetching && "animate-spin")} />
          {isFetching ? "Refreshing…" : "Refresh"}
        </Button>
      </div>

      <HeadlineSection
        summary={summary.data?.summary}
        isPending={summary.isPending}
        error={summaryError}
        onRetry={() => void summary.refetch()}
        canSeeProjects={canSeeProjects}
        canSeePeople={canSeePeople}
      />

      <TaskInsightsSection
        metrics={tasks.data?.tasks}
        isPending={tasks.isPending}
        error={tasksError}
        onRetry={() => void tasks.refetch()}
      />

      {canSeeProjects ? (
        <ProjectInsightsSection
          metrics={projects.data?.projects}
          isPending={projects.isPending}
          error={projectsError}
          onRetry={() => void projects.refetch()}
          canSeePeople={canSeePeople}
        />
      ) : null}

      {canSeeProjects && !tasks.isError ? (
        <WorkloadSection
          workload={tasks.data?.tasks.workload}
          isPending={tasks.isPending}
          onRetry={() => void tasks.refetch()}
          canSeePeople={canSeePeople}
        />
      ) : null}

      {canSeePeople ? (
        <PeopleSection
          counts={people.data?.people.byRole}
          isPending={people.isPending}
          error={peopleError}
          onRetry={() => void people.refetch()}
        />
      ) : null}
    </div>
  );
}

function HeadlineSection({
  summary,
  isPending,
  error,
  onRetry,
  canSeeProjects,
  canSeePeople,
}: {
  summary: DashboardSummary | undefined;
  isPending: boolean;
  error: ReturnType<typeof describeApiError> | null;
  onRetry: () => void;
  canSeeProjects: boolean;
  canSeePeople: boolean;
}) {
  return (
    <section aria-labelledby="headline-heading" className="flex flex-col gap-4">
      <SectionHeading
        id="headline-heading"
        title="At a glance"
        description="The counts that matter for your scope, computed live from the API."
      />

      {isPending ? <LoadingCards count={canSeePeople ? 11 : canSeeProjects ? 7 : 5} /> : null}

      {error ? (
        error.isForbidden ? (
          <RestrictedState description="Your role doesn't include the dashboard summary." />
        ) : (
          <ErrorState description={error.message} onRetry={onRetry} />
        )
      ) : null}

      {summary ? (
        <HeadlineMetrics
          summary={summary}
          canSeeProjects={canSeeProjects}
          canSeePeople={canSeePeople}
        />
      ) : null}
    </section>
  );
}

function HeadlineMetrics({
  summary,
  canSeeProjects,
  canSeePeople,
}: {
  summary: DashboardSummary;
  canSeeProjects: boolean;
  canSeePeople: boolean;
}) {
  const completion = completionPercent(summary.completedTasks, summary.totalTasks);

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <h3 className="text-sm font-semibold text-foreground">Work</h3>
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
          <KpiCard
            label="Total tasks"
            value={summary.totalTasks}
            hint="In your scope"
            icon={ListChecks}
            tone="primary"
          />
          <KpiCard
            label="Completed"
            value={summary.completedTasks}
            hint={`${completion}% of tasks`}
            icon={CheckCircle2}
            tone="success"
          />
          <KpiCard
            label="Pending"
            value={summary.pendingTasks}
            hint="Not completed"
            icon={Activity}
            tone="info"
          />
          <KpiCard
            label="Overdue"
            value={summary.overdueTasks}
            hint="Past due, still open"
            icon={AlertTriangle}
            tone="danger"
          />
          <KpiCard
            label="Due today"
            value={summary.dueTodayTasks}
            hint="UTC calendar day"
            icon={CalendarClock}
            tone="warning"
          />
        </div>
      </div>

      <Card>
        <CardHeader className="pb-3">
          <div className="flex flex-wrap items-start justify-between gap-2">
            <div>
              <CardTitle className="text-base">Task completion</CardTitle>
              <CardDescription>Completed tasks as a share of all tasks in scope.</CardDescription>
            </div>
            <span className="text-2xl font-semibold tracking-tight tabular-nums text-foreground">
              {completion}%
            </span>
          </div>
        </CardHeader>
        <CardContent>
          <Progress
            value={completion}
            className="h-2.5 bg-primary/15"
            aria-label={`${completion}% of tasks completed`}
          />
          <p className="mt-2 text-xs text-muted-foreground">
            {summary.totalTasks === 0
              ? "No tasks in scope yet."
              : `${summary.completedTasks.toLocaleString()} of ${summary.totalTasks.toLocaleString()} tasks completed · ${summary.pendingTasks.toLocaleString()} open`}
          </p>
        </CardContent>
      </Card>

      {canSeeProjects ? (
        <div className="flex flex-col gap-3">
          <h3 className="text-sm font-semibold text-foreground">Portfolio</h3>
          <div className="grid gap-4 sm:grid-cols-2">
            <KpiCard
              label="Projects"
              value={summary.totalProjects}
              hint="Total in scope"
              icon={FolderKanban}
              tone="info"
            />
            <KpiCard
              label="Active projects"
              value={summary.activeProjects}
              hint="Status: Active"
              icon={Activity}
              tone="success"
            />
          </div>
        </div>
      ) : null}

      {canSeePeople ? (
        <div className="flex flex-col gap-3">
          <h3 className="text-sm font-semibold text-foreground">People & departments</h3>
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <KpiCard
              label="Total users"
              value={summary.totalUsers}
              hint="Non-deleted accounts"
              icon={Users}
              tone="info"
            />
            <KpiCard
              label="Active users"
              value={summary.activeUsers}
              hint="Can sign in and be assigned work"
              icon={Users}
              tone="success"
            />
            <KpiCard
              label="Departments"
              value={summary.totalDepartments}
              hint="Non-deleted departments"
              icon={Building2}
              tone="info"
            />
            <KpiCard
              label="Active departments"
              value={summary.activeDepartments}
              hint="Available for new work"
              icon={Building2}
              tone="success"
            />
          </div>
        </div>
      ) : null}
    </div>
  );
}

function TaskInsightsSection({
  metrics,
  isPending,
  error,
  onRetry,
}: {
  metrics: DashboardTaskMetrics | undefined;
  isPending: boolean;
  error: ReturnType<typeof describeApiError> | null;
  onRetry: () => void;
}) {
  return (
    <section aria-labelledby="task-insights-heading" className="flex flex-col gap-4">
      <SectionHeading
        id="task-insights-heading"
        title="Task insights"
        description="Status, priority, overdue work and the most recent activity in your scope."
        action={
          <Button asChild variant="ghost" size="sm">
            <Link to="/tasks">View tasks</Link>
          </Button>
        }
      />

      {error ? (
        error.isForbidden ? (
          <RestrictedState description="Your role doesn't include task insights." />
        ) : (
          <ErrorState description={error.message} onRetry={onRetry} />
        )
      ) : (
        <>
          <div className="grid gap-4 lg:grid-cols-2 xl:grid-cols-3">
            <BreakdownPanel
              title="Tasks by status"
              description="Todo, In progress, Review, Completed, Blocked."
              counts={metrics?.byStatus}
              labels={TASK_STATUS_LABELS}
              tones={TASK_STATUS_TONE}
              barClasses={TASK_STATUS_BAR}
              isPending={isPending}
              error={undefined}
              onRetry={onRetry}
            />
            <BreakdownPanel
              title="Tasks by priority"
              description="Low, Medium, High, Critical."
              counts={metrics?.byPriority}
              tones={TASK_PRIORITY_TONE}
              barClasses={TASK_PRIORITY_BAR}
              isPending={isPending}
              error={undefined}
              onRetry={onRetry}
            />
            <TaskActivityPanel
              title="Overdue tasks"
              description="Open work whose due date has passed."
              items={metrics?.overdueTasks}
              timestamp={(item) => item.dueDateUtc}
              timestampPrefix="Due"
              emptyTitle="Nothing overdue"
              emptyDescription="No open task in your scope is past its due date."
              isPending={isPending}
              error={undefined}
              onRetry={onRetry}
              showOverdueBadge
            />
          </div>

          <div className="grid gap-4 lg:grid-cols-2">
            <TaskActivityPanel
              title="Recently created"
              description="The newest tasks in your scope."
              items={metrics?.recentlyCreated}
              timestamp={(item) => item.createdAtUtc}
              timestampPrefix="Created"
              emptyTitle="No recent tasks"
              emptyDescription="New tasks will appear here."
              isPending={isPending}
              error={undefined}
              onRetry={onRetry}
              showStatus
            />
            <TaskActivityPanel
              title="Recently completed"
              description="The most recent completions in your scope."
              items={metrics?.recentlyCompleted}
              timestamp={(item) => item.completedAtUtc}
              timestampPrefix="Completed"
              emptyTitle="No completed tasks yet"
              emptyDescription="Completed work will appear here."
              isPending={isPending}
              error={undefined}
              onRetry={onRetry}
            />
          </div>
        </>
      )}
    </section>
  );
}

function ProjectInsightsSection({
  metrics,
  isPending,
  error,
  onRetry,
  canSeePeople,
}: {
  metrics: DashboardProjectMetrics | undefined;
  isPending: boolean;
  error: ReturnType<typeof describeApiError> | null;
  onRetry: () => void;
  canSeePeople: boolean;
}) {
  return (
    <section aria-labelledby="project-insights-heading" className="flex flex-col gap-4">
      <SectionHeading
        id="project-insights-heading"
        title="Project insights"
        description={
          canSeePeople
            ? "Portfolio shape and task completion for every project in the organization."
            : "Portfolio shape and task completion for the projects you lead."
        }
        action={
          <Button asChild variant="ghost" size="sm">
            <Link to="/projects">View projects</Link>
          </Button>
        }
      />

      {error ? (
        error.isForbidden ? (
          <RestrictedState description="Project insights are available to managers and admins." />
        ) : (
          <ErrorState description={error.message} onRetry={onRetry} />
        )
      ) : (
        <div className="grid gap-4 lg:grid-cols-2">
          <BreakdownPanel
            title="Projects by status"
            description="Planned, Active, On hold, Completed, Cancelled."
            counts={metrics?.byStatus}
            labels={PROJECT_STATUS_LABELS}
            tones={PROJECT_STATUS_TONE}
            barClasses={PROJECT_STATUS_BAR}
            isPending={isPending}
            error={undefined}
            onRetry={onRetry}
            emptyTitle="No projects yet"
            emptyDescription="Create a project to see the portfolio."
          />
          <ProjectProgressPanel
            items={metrics?.recent}
            isPending={isPending}
            error={undefined}
            onRetry={onRetry}
            emptyDescription={
              canSeePeople
                ? "Add projects and tasks to see progress here."
                : "Projects you lead and their tasks will appear here."
            }
          />
        </div>
      )}
    </section>
  );
}

function WorkloadSection({
  workload,
  isPending,
  onRetry,
  canSeePeople,
}: {
  workload: DashboardTaskMetrics["workload"] | undefined;
  isPending: boolean;
  onRetry: () => void;
  canSeePeople: boolean;
}) {
  return (
    <section aria-labelledby="workload-heading" className="flex flex-col gap-4">
      <SectionHeading
        id="workload-heading"
        title="Workload"
        description={
          canSeePeople
            ? "Open tasks by assignee across the organization, highest first."
            : "Open tasks by assignee within the projects you lead, highest first."
        }
      />
      <WorkloadPanel
        items={workload}
        isPending={isPending}
        error={undefined}
        onRetry={onRetry}
        description={
          canSeePeople
            ? "Active tasks carried by each person, with overdue counts."
            : "Active tasks carried by each person in your projects, with overdue counts."
        }
      />
    </section>
  );
}

function PeopleSection({
  counts,
  isPending,
  error,
  onRetry,
}: {
  counts: DashboardCount[] | undefined;
  isPending: boolean;
  error: ReturnType<typeof describeApiError> | null;
  onRetry: () => void;
}) {
  return (
    <section aria-labelledby="people-heading" className="flex flex-col gap-4">
      <SectionHeading
        id="people-heading"
        title="People"
        description="Role distribution across non-deleted accounts."
        action={
          <Button asChild variant="ghost" size="sm">
            <Link to="/users">Manage users</Link>
          </Button>
        }
      />

      {error ? (
        error.isForbidden ? (
          <RestrictedState description="People insights are available to admins only." />
        ) : (
          <ErrorState description={error.message} onRetry={onRetry} />
        )
      ) : (
        <div className="lg:max-w-xl">
          <BreakdownPanel
            title="People by role"
            description="Employee, Manager, Admin."
            counts={counts}
            isPending={isPending}
            error={undefined}
            onRetry={onRetry}
            emptyTitle="No people yet"
            emptyDescription="Add people to see the role distribution."
          />
        </div>
      )}
    </section>
  );
}
