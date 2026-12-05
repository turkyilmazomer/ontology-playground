import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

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
    // The lazily loaded graph chunk is ~1.9 MB because of elkjs (layout engine); the initial bundle stays small.
    chunkSizeWarningLimit: 2000,
  },
  test: {
    environment: 'jsdom',
    globals: false,
    setupFiles: ['./src/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    coverage: {
      provider: 'v8',
      reporter: ['text-summary', 'cobertura'],
      reportsDirectory: 'coverage',
      include: ['src/**/*.{ts,tsx}'],
      exclude: ['src/**/*.test.{ts,tsx}', 'src/test/**', 'src/main.tsx', 'src/**/*.d.ts'],
      // CI gate: the run fails below these minimums.
      thresholds: { lines: 60, statements: 60 },
    },
  },
});
