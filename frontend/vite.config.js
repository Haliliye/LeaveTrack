import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// The backend runs on https://localhost:5001 by default with a
// self-signed dev certificate. VITE_API_URL in a .env.local file can
// override this if your API's port differs (Swagger shows the real one).
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
  },
});
