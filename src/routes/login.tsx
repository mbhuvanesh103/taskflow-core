import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { AlertCircle, Eye, EyeOff, Loader2 } from "lucide-react";
import { useEffect, useState } from "react";
import { toast } from "sonner";

import { useAuth } from "@/auth/auth-context";
import { FieldError } from "@/components/common/ValidationSummary";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ApiError } from "@/lib/api/client";

export const Route = createFileRoute("/login")({
  validateSearch: (search: Record<string, unknown>): { redirect?: string } =>
    typeof search["redirect"] === "string" ? { redirect: search["redirect"] } : {},
  head: () => ({
    meta: [
      { title: "Sign in — TaskFlow Core" },
      {
        name: "description",
        content:
          "Sign in to the TaskFlow Core workspace to review projects, tasks, people and departments.",
      },
      { property: "og:title", content: "Sign in — TaskFlow Core" },
      {
        property: "og:description",
        content: "Secure sign-in for the TaskFlow Core workspace.",
      },
    ],
  }),
  component: LoginPage,
});

/** Only in-app paths are accepted as a post-login destination. */
function safeRedirect(target: string | undefined): string {
  if (!target || !target.startsWith("/") || target.startsWith("//")) return "/dashboard";
  if (target.startsWith("/login")) return "/dashboard";
  return target;
}

function LoginPage() {
  const { login, status } = useAuth();
  const navigate = useNavigate();
  const search = Route.useSearch();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const destination = safeRedirect(search.redirect);

  // Already signed in (or just signed in) — leave the sign-in screen.
  useEffect(() => {
    if (status === "authenticated") {
      void navigate({ to: destination, replace: true });
    }
  }, [destination, navigate, status]);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) return;
    setFormError(null);
    const nextErrors: { email?: string; password?: string } = {};
    if (!email.trim()) nextErrors.email = "Email is required.";
    else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()))
      nextErrors.email = "Enter a valid email address.";
    if (!password) nextErrors.password = "Password is required.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    setSubmitting(true);
    try {
      await login({ email: email.trim(), password });
      setPassword("");
      toast.success("Signed in");
      void navigate({ to: destination, replace: true });
    } catch (error) {
      const message =
        error instanceof ApiError
          ? error.status === 401
            ? "Email or password is incorrect."
            : typeof error.status !== "number"
              ? "Unable to connect to the server. Please check your internet connection and try again."
              : error.message
          : "Sign in failed. Please try again.";
      setFormError(message);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden bg-gradient-to-br from-muted/60 via-background to-muted/30 px-4 py-12">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-x-0 top-0 h-64 bg-[radial-gradient(ellipse_at_top,var(--color-primary)_0%,transparent_70%)] opacity-[0.06]"
      />

      <div className="relative w-full max-w-sm">
        <div className="mb-6 flex items-center justify-center gap-2.5">
          <span className="grid size-10 place-items-center rounded-lg bg-primary text-sm font-semibold text-primary-foreground shadow-sm">
            TC
          </span>
          <div className="leading-tight">
            <p className="text-sm font-semibold text-foreground">TaskFlow Core</p>
            <p className="text-xs text-muted-foreground">Workspace</p>
          </div>
        </div>

        <Card className="shadow-lg">
          <CardHeader>
            <h1 className="text-2xl font-semibold tracking-tight text-foreground">Sign in</h1>
            <CardDescription>
              Use your work email to access the TaskFlow Core workspace.
            </CardDescription>
          </CardHeader>
          <CardContent>
            <form
              className="flex flex-col gap-4"
              onSubmit={handleSubmit}
              noValidate
              aria-busy={submitting}
            >
              {formError ? (
                <div
                  role="alert"
                  className="flex gap-3 rounded-md border border-destructive/40 bg-destructive/5 px-4 py-3 text-sm"
                >
                  <AlertCircle
                    aria-hidden="true"
                    className="mt-0.5 size-4 shrink-0 text-destructive"
                  />
                  <p className="text-foreground">{formError}</p>
                </div>
              ) : null}

              <div>
                <Label htmlFor="email">Work email</Label>
                <Input
                  id="email"
                  type="email"
                  autoComplete="email"
                  autoFocus
                  required
                  disabled={submitting}
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  aria-invalid={Boolean(errors.email)}
                  aria-describedby={errors.email ? "email-error" : undefined}
                  className="mt-1.5"
                />
                <FieldError id="email-error" message={errors.email} />
              </div>

              <div>
                <Label htmlFor="password">Password</Label>
                <div className="relative mt-1.5">
                  <Input
                    id="password"
                    type={showPassword ? "text" : "password"}
                    autoComplete="current-password"
                    required
                    disabled={submitting}
                    value={password}
                    onChange={(event) => setPassword(event.target.value)}
                    aria-invalid={Boolean(errors.password)}
                    aria-describedby={errors.password ? "password-error" : undefined}
                    className="pr-10"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((visible) => !visible)}
                    disabled={submitting}
                    aria-label={showPassword ? "Hide password" : "Show password"}
                    aria-pressed={showPassword}
                    className="absolute top-1/2 right-1 grid size-7 -translate-y-1/2 cursor-pointer place-items-center rounded-sm text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:pointer-events-none disabled:opacity-50"
                  >
                    {showPassword ? (
                      <EyeOff aria-hidden="true" className="size-4" />
                    ) : (
                      <Eye aria-hidden="true" className="size-4" />
                    )}
                  </button>
                </div>
                <FieldError id="password-error" message={errors.password} />
              </div>

              <Button
                type="submit"
                className="mt-1 w-full"
                disabled={submitting}
                aria-busy={submitting}
              >
                {submitting ? (
                  <>
                    <Loader2 aria-hidden="true" className="animate-spin" />
                    Signing in…
                  </>
                ) : (
                  "Sign in"
                )}
              </Button>

              <p className="text-center text-xs text-muted-foreground">
                Your credentials are sent directly to the TaskFlow Core API.
              </p>
            </form>
          </CardContent>
        </Card>

        <p className="mt-4 text-center text-xs text-muted-foreground">
          Need access? Contact your workspace administrator.
        </p>
      </div>
    </div>
  );
}
