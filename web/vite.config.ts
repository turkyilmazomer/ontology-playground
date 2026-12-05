import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Under Aspire, WithReference(api) injects API_HTTP / API_HTTPS. Standalone dev falls back to the Api launch profile.
const apiTarget = process.env.API_HTTPS ?? process.env.API_HTTP ?? 'http://localhost:5080';
const proxyToApi = { target: apiTarget, changeOrigin: true };

export default defineConfig({
  plugins: [react()],
  server: {
    port: process.env.PORT ? Number(process.env.PORT) : undefined,
    proxy: {
      '/api': proxyToApi,
      '/health': proxyToApi,
    },
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
  },
});
