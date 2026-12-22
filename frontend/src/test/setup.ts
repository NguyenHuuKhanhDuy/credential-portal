import '@testing-library/jest-dom/vitest'

// jsdom has no ResizeObserver; the scroll hints observe size changes.
if (typeof globalThis.ResizeObserver === 'undefined') {
  globalThis.ResizeObserver = class {
    observe() {}
    unobserve() {}
    disconnect() {}
  }
}
