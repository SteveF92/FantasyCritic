import { RouteRecordRaw } from 'vue-router';

import MasterGame from '@/pages/masterGame.vue';
import MasterGameEditor from '@/pages/masterGameEditor.vue';
import NotFound from '@/pages/notFound.vue';
import RoyaleGroupQuarter from '@/pages/royaleGroupQuarter.vue';

export const routes: RouteRecordRaw[] = [
  { path: '/404', component: NotFound },
  { path: '/:pathMatch(.*)*', redirect: '/404' },
  {
    path: '/mastergame/:mastergameid',
    component: MasterGame,
    name: 'mastergame',
    meta: {
      title: 'Master Game',
      isPublic: true
    },
    props: true
  },
  {
    path: '/mastergameeditor/:mastergameid',
    component: MasterGameEditor,
    name: 'masterGameEditor',
    meta: {
      title: 'Master Game Editor'
    },
    props: true
  },
  {
    path: '/royaleGroup/:groupid/:year/:quarter',
    component: RoyaleGroupQuarter,
    name: 'royaleGroupQuarter',
    meta: {
      title: 'Royale Group Quarter',
      isPublic: true
    },
    props: (route) => {
      const year = Number.parseInt(String(route.params.year));
      const quarter = Number.parseInt(String(route.params.quarter));
      if (Number.isInteger(year) && Number.isInteger(quarter)) {
        return { groupid: route.params.groupid, year, quarter };
      }
    }
  }
];
