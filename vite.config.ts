import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import { tanstackStart } from "@tanstack/react-start/plugin/vite";

export default defineConfig({
  plugins: [
    tanstackStart({
      router: {
        generatedRouteTree: "src/routeTree.gen.ts",
      },
    }),
    react(),
    tailwindcss(),
  ],
  resolve: {
    tsconfigPaths: true,
  },
  server: {
    watch: {
      // The .NET projects live inside this repository. Watching their build
      // output makes Vite crash with EBUSY whenever a backend build rewrites
      // apphost.exe, so keep the watcher on the frontend only.
      ignored: ["**/src/EnterpriseTaskManagement.*/**", "**/tests/**"],
    },
  },
});
