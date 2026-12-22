import { defineConfig } from 'orval'

export default defineConfig({
  portal: {
    input: './openapi.json',
    output: {
      mode: 'tags-split',
      target: './src/shared/api/generated/endpoints',
      schemas: './src/shared/api/generated/models',
      client: 'react-query',
      httpClient: 'fetch',
      clean: true,
      override: {
        mutator: { path: './src/shared/api/http.ts', name: 'customFetch' },
      },
    },
  },
})
