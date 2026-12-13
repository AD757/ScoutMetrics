import { QueryClient } from "@tanstack/react-query";

/** Bump this string on each deploy to bust stale browser caches. */
export const CACHE_VERSION = 'v2';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 1000 * 60 * 5, // 5 minutes — shortlist and other mutable data
      retry: 1,
    },
  },
});

export default queryClient;
