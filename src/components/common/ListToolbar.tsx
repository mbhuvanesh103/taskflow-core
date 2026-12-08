import { Search, X } from "lucide-react";
import type { ReactNode } from "react";

import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

/**
 * Shared list toolbar: a client-side search field over the rows already loaded
 * (the API exposes no search parameter, so nothing is faked) plus a slot for
 * page-specific filters and actions.
 */
export function ListToolbar({
  searchId = "list-search",
  searchLabel,
  search,
  onSearch,
  filters,
  actions,
}: {
  searchId?: string;
  searchLabel: string;
  search: string;
  onSearch: (value: string) => void;
  filters?: ReactNode | undefined;
  actions?: ReactNode | undefined;
}) {
  return (
    <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-end sm:justify-between">
      <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-end">
        <div className="w-full sm:max-w-xs">
          <Label htmlFor={searchId}>{searchLabel}</Label>
          <div className="relative mt-1.5">
            <Search
              aria-hidden="true"
              className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground"
            />
            <Input
              id={searchId}
              type="search"
              value={search}
              placeholder="Type to filter…"
              onChange={(event) => onSearch(event.target.value)}
              className="pr-9 pl-9"
            />
            {search ? (
              <button
                type="button"
                onClick={() => onSearch("")}
                aria-label={`Clear ${searchLabel.toLowerCase()}`}
                className="absolute top-1/2 right-1.5 grid size-6 -translate-y-1/2 cursor-pointer place-items-center rounded-sm text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              >
                <X aria-hidden="true" className="size-3.5" />
              </button>
            ) : null}
          </div>
        </div>
        {filters}
      </div>
      {actions ? (
        <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
          {actions}
        </div>
      ) : null}
    </div>
  );
}

/** Matches text against several fields, case-insensitively. */
export function matchesSearch(search: string, ...fields: readonly (string | null | undefined)[]) {
  const term = search.trim().toLowerCase();
  if (!term) return true;
  return fields.some((field) => (field ?? "").toLowerCase().includes(term));
}
