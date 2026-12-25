import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { ocrAssets } from './scripts/ocrAssets.mjs';

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react(), ocrAssets()],
  build: {
    rollupOptions: {
      output: {
        // Keep large document libraries out of shared UI and route chunks.
        manualChunks(id) {
          const path = id.replaceAll('\\', '/');
          if (path.includes('/node_modules/xlsx/')) return 'vendor-xlsx';
          if (path.includes('/node_modules/jspdf/')) return 'vendor-jspdf';
          if (path.includes('/node_modules/html2canvas/')) return 'vendor-html2canvas';
        },
        // pdfjs-dist ships its worker as .mjs. Some production proxies serve
        // that extension with a non-JavaScript MIME type, so publish module
        // assets as .js while preserving their ES module contents.
        assetFileNames: (assetInfo) =>
          assetInfo.name?.endsWith('.mjs')
            ? 'assets/[name]-[hash].js'
            : 'assets/[name]-[hash][extname]',
      },
    },
  },
  server: {
    proxy: {
      '/api': {
        target: 'http://localhost:5000',
        changeOrigin: true,
      },
    },
  },
  optimizeDeps: {
    include: ['react', 'react-dom'],
  },
});
