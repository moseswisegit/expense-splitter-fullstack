import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Port du profil « http » de ExpenseSplitter.Api, en clair et sans
// redirection HTTPS. Surchargeable via API_PROXY_TARGET.
const apiTarget = process.env.API_PROXY_TARGET ?? 'http://localhost:5196';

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
