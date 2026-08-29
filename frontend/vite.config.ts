import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Le backend ASP.NET Core écoute sur 5251 par défaut ; surchargeable via
// API_PROXY_TARGET pour suivre le port réellement choisi par le backend.
const apiTarget = process.env.API_PROXY_TARGET ?? 'http://localhost:5251';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: apiTarget,
        changeOrigin: true,
      },
    },
  },
});
