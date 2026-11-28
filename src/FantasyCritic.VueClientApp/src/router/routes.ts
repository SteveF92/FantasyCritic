import { RouteRecordRaw } from 'vue-router';

import NotFound from '@/pages/notFound.vue';

export const routes: RouteRecordRaw[] = [
  { path: '/404', component: NotFound },
  { path: '/:pathMatch(.*)*', redirect: '/404' }
];
