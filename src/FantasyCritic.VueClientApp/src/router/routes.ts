import { RouteRecordRaw } from 'vue-router';

import Conference from '@/pages/conference.vue';
import ConferenceHistory from '@/pages/conferenceHistory.vue';
import EditLeague from '@/pages/editLeague.vue';
import LeagueAllTimeStats from '@/pages/leagueAllTimeStats.vue';
import LeagueHistory from '@/pages/leagueHistory.vue';
import ManageDrafts from '@/pages/manageDrafts.vue';
import MasterGame from '@/pages/masterGame.vue';
import MasterGameEditor from '@/pages/masterGameEditor.vue';
import NotFound from '@/pages/notFound.vue';
import Publisher from '@/pages/publisher.vue';
import RoyaleGroup from '@/pages/royaleGroup.vue';
import RoyaleGroupQuarter from '@/pages/royaleGroupQuarter.vue';
import RoyaleHistory from '@/pages/royaleHistory.vue';
import RoyalePublisher from '@/pages/royalePublisher.vue';

function parseNumberParam(numberParam: string | string[]): number {
  const parsedParam = Number.parseInt(String(numberParam), 10);
  if (Number.isNaN(parsedParam)) {
    return 0;
  }

  return parsedParam;
}

export const routes: RouteRecordRaw[] = [
  { path: '/404', component: NotFound },
  { path: '/:pathMatch(.*)*', redirect: '/404' },
  {
    path: '/conference/:conferenceid/:year',
    component: Conference,
    name: 'conference',
    meta: {
      title: 'Conference',
      isPublic: true,
      delayScroll: true
    },
    props: (route) => {
      const parsedYear = parseNumberParam(route.params.year);

      return {
        conferenceid: route.params.conferenceid,
        year: parsedYear
      };
    }
  },
  {
    path: '/editLeague/:leagueid/:year',
    component: EditLeague,
    name: 'editLeague',
    meta: {
      title: 'Edit League'
    },
    props: (route) => {
      const parsedYear = parseNumberParam(route.params.year);

      return {
        leagueid: route.params.leagueid,
        year: parsedYear
      };
    }
  },
  {
    path: '/manageDrafts/:leagueid/:year',
    component: ManageDrafts,
    name: 'manageDrafts',
    meta: {
      title: 'Manage Drafts'
    },
    props: (route) => {
      const parsedYear = parseNumberParam(route.params.year);
      return {
        leagueid: route.params.leagueid,
        year: parsedYear
      };
    }
  },
  {
    path: '/leagueHistory/:leagueid/:year',
    component: LeagueHistory,
    name: 'leagueHistory',
    meta: {
      title: 'League History',
      isPublic: true
    },
    props: (route) => {
      const parsedYear = parseNumberParam(route.params.year);

      return {
        leagueid: route.params.leagueid,
        year: parsedYear
      };
    }
  },
  {
    path: '/leagueAllTimeStats/:leagueid',
    component: LeagueAllTimeStats,
    name: 'leagueAllTimeStats',
    meta: {
      title: 'League All-Time Stats',
      isPublic: true
    },
    props: true
  },
  {
    path: '/conferenceHistory/:conferenceid/:year',
    component: ConferenceHistory,
    name: 'conferenceHistory',
    meta: {
      title: 'Conference History',
      isPublic: true
    },
    props: (route) => {
      const parsedYear = parseNumberParam(route.params.year);

      return {
        conferenceid: route.params.conferenceid,
        year: parsedYear
      };
    }
  },
  {
    path: '/publisher/:publisherid',
    component: Publisher,
    name: 'publisher',
    meta: {
      title: 'Publisher',
      isPublic: true
    },
    props: true
  },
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
    path: '/royalePublisher/:publisherid',
    component: RoyalePublisher,
    name: 'royalePublisher',
    meta: {
      title: 'Royale Publisher',
      isPublic: true
    },
    props: true
  },
  {
    path: '/royaleHistory/:userid',
    component: RoyaleHistory,
    name: 'royaleHistory',
    meta: {
      title: 'Royale History',
      isPublic: true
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
  },
  {
    path: '/royaleGroup/:groupid',
    component: RoyaleGroup,
    name: 'royaleGroup',
    meta: {
      title: 'Royale Group',
      isPublic: true
    },
    props: true
  }
];
