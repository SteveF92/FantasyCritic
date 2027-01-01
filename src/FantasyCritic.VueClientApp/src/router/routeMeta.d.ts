import 'vue-router';

declare module 'vue-router' {
  interface RouteMeta {
    title: string;
    isPublic?: boolean;
    publicOnly?: boolean;
    adminOnly?: boolean;
    delayScroll?: boolean;
    // For a page that keeps something like its filters in the query, rather than which part of it is showing.
    keepScrollOnQueryChange?: boolean;
    fullWidth?: boolean;
  }
}
