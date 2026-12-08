import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// De proxy stuurt alles onder /api door naar de ASP.NET Core API.
// Voor de browser zijn frontend en API zo dezelfde origin (localhost:5173),
// dus de Identity-cookie gaat gewoon mee en CORS is lokaal niet nodig.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      "/api": "http://localhost:5176",
    },
  },
});
