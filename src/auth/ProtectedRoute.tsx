import { useNavigate, useRouterState } from "@tanstack/react-router";
import { useEffect, type ReactNode } from "react";

import { useAuth } from "@/auth/auth-context";
import { LoadingState } from "@/components/common/LoadingState";

/**
 * Real route protection (Phase 14): an unauthenticated visitor is sent to
 * /login, carrying the blocked URL so sign-in can return them there. The
 * redirect runs once per unauthenticated render and /login is never protected,
 * so no loop is possible.
 */
export function ProtectedRoute({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  const navigate = useNavigate();
  const location = useRouterState({ select: (state) => state.location });

  useEffect(() => {
    if (status === "unauthenticated" && location.pathname !== "/login") {
      // Send only the pathname and search (not the full origin) so the redirect
      // param can never carry a nested /login URL that compounds on repeat.
      // `location.search` is the parsed search object; `searchStr` is its
      // serialized form and is what a string concatenation must use.
      const redirectTo = location.pathname + location.searchStr;
      void navigate({ to: "/login", search: { redirect: redirectTo }, replace: true });
    }
  }, [location, navigate, status]);

  if (status !== "authenticated") {
    return (
      <div className="flex min-h-screen items-center justify-center px-4">
        <LoadingState label="Checking your session" className="w-full max-w-sm" />
      </div>
    );
  }

  return <>{children}</>;
}
