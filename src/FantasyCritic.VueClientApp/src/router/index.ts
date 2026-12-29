import { createRouter, RouteLocationRaw, RouterScrollBehavior, START_LOCATION } from 'vue-router';
import { handleHotUpdate, routes } from 'vue-router/auto-routes';

import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useLeagueStore } from '@/store/leagueStore';
import { pinia } from '@/store/pinia';
import { usePublisherStore } from '@/store/publisherStore';
import { getKebabCasePath } from '@/utilities/kebabCasePath';
import { createWebHistoryWithModals, removeAllModalHistoryEntries } from '@/utilities/modalHistory';

export function parseNumberParam(numberParam: string | string[]): number {
  const parsedParam = Number.parseInt(String(numberParam), 10);
  if (Number.isNaN(parsedParam)) {
    return 0;
  }

  return parsedParam;
}

const scrollBehavior: RouterScrollBehavior = (to, from, savedPosition) => {
  if (savedPosition) {
    return savedPosition;
  }

  if (!to.hash) {
    // Only the query changed, as when the games list keeps its filters there: still the same page, so stay put. Not when
    // a hash goes too: that's Back from a link within the page, to where it started.
    return to.path === from.path && !from.hash ? false : { left: 0, top: 0 };
  }

  // The router scrolls the window itself, which ignores the page's scroll padding, so it's applied here: below the top
  // nav where it stays at the window's top.
  const topNavHeight = Number.parseFloat(getComputedStyle(document.documentElement).scrollPaddingTop) || 0;
  const anchor: ScrollToOptions & { el: string } = { el: to.hash, top: topNavHeight, behavior: 'smooth' };
  if (!to.meta.delayScroll || to.path === from.path) {
    return anchor;
  }

  return new Promise((resolve) => {
    setTimeout(() => resolve(anchor), 500);
  });
};

const router = createRouter({
  scrollBehavior,
  history: createWebHistoryWithModals(),
  routes
});

// This will update routes at runtime without reloading the page
if (import.meta.hot) {
  handleHotUpdate(router);
}

router.beforeEach(async function (toRoute, fromRoute): Promise<RouteLocationRaw | boolean> {
  if (toRoute.name === 'notFound') {
    const routeSegments = router.getRoutes().map((x) => x.path.split('/')[1]);
    const kebabCasePath = getKebabCasePath(toRoute.path, routeSegments);
    if (kebabCasePath && router.resolve(kebabCasePath).name !== 'notFound') {
      return { path: kebabCasePath, query: toRoute.query, hash: toRoute.hash };
    }
  }

  const authStore = useAuthStore(pinia);
  const interLeagueStore = useInterLeagueStore(pinia);
  const leagueStore = useLeagueStore(pinia);
  const publisherStore = usePublisherStore(pinia);

  if (toRoute.path !== fromRoute.path) {
    publisherStore.clearPublisherStoreData();
    leagueStore.clearLeagueStoreData();
  }

  await Promise.all([interLeagueStore.ensureLoaded(), authStore.ensureUserLoaded()]);

  if (authStore.isAuth) {
    if (toRoute.meta.publicOnly) {
      return '/home';
    }

    if (toRoute.meta.adminOnly && !authStore.canAccessAdminPages) {
      return '/home';
    }

    return true;
  }

  if (toRoute.meta.isPublic) {
    return true;
  }

  window.location.href = '/Account/Login';
  return false;
});

router.beforeResolve(removeAllModalHistoryEntries);

router.afterEach((toRoute, fromRoute, failure) => {
  // A jump within the page (a hash or a query) keeps the title the page set for itself, such as the league's name.
  if (failure || (fromRoute !== START_LOCATION && toRoute.path === fromRoute.path)) {
    return;
  }

  if (toRoute.meta.title) {
    document.title = toRoute.meta.title + ' - Fantasy Critic';
  }
});

export default router;
