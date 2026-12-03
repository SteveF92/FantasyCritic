import 'vue-router';

declare module 'vue-router' {
  interface RouteMeta {
    title: string;
    isPublic?: boolean;
    publicOnly?: boolean;
    adminOnly?: boolean;
    delayScroll?: boolean;
    fullWidth?: boolean;
  }
}
