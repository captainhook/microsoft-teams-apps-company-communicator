// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react()],

  // Keep the existing REACT_APP_* environment variable names (used by the ARM
  // deployment) in addition to Vite's default VITE_ prefix, exposed via import.meta.env.
  envPrefix: ['VITE_', 'REACT_APP_'],

  css: {
    preprocessorOptions: {
      // Use Dart Sass's modern compiler API; the legacy JS API is deprecated and
      // otherwise emits a deprecation warning on every build/test run.
      scss: { api: 'modern-compiler' },
    },
  },

  build: {
    // Match the directory the ASP.NET host serves from (Startup: RootPath = "ClientApp/build")
    // and the publish target in the .csproj.
    outDir: 'build',
    emptyOutDir: true,
  },

  server: {
    // Dev server port the ASP.NET host proxies to (Startup: UseProxyToSpaDevelopmentServer).
    port: 3000,
  },

  test: {
    environment: 'jsdom',
  },
});
