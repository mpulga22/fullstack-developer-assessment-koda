import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');

  return {
    plugins: [react()],
    server: {
      port: 5173,
      // Proxying API routes keeps the browser on one origin, so local development
      // never depends on CORS being configured correctly.
      // Override API_PROXY_TARGET when the API is not on its default port.
      proxy: {
        '/projects': {
          target: env.API_PROXY_TARGET || 'http://localhost:5000',
          changeOrigin: true,
        },
      },
    },
  };
});
