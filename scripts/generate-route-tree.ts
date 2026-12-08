/**
 * One-off maintenance script: regenerates src/routeTree.gen.ts using the same
 * TanStack Router generator that vite runs, so the route tree stays in sync
 * with src/routes (adds /activity).
 * Run: bun run scripts/generate-route-tree.ts
 */
import { Generator, getConfig } from "@tanstack/router-generator";

const config = getConfig(
  {
    routesDirectory: "./src/routes",
    generatedRouteTree: "./src/routeTree.gen.ts",
  },
  process.cwd(),
);

const generator = new Generator({ config, root: process.cwd() });

await generator.run();

console.log("route tree regenerated");
