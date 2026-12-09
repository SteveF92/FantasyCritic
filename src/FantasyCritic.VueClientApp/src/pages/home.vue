<template>
  <div v-if="userInfo && !userInfo.emailConfirmed" class="alert alert-warning">
    <div>Your email address has not been confirmed. You cannot accept league invites via email until you do so.</div>
    <div>Check your email account for an email from us.</div>
    <span>
      If you are having issues, check out our
      <a href="/faq#general" target="_blank">FAQ</a>
      page.
    </span>
  </div>

  <div v-if="userInfo" class="text-well welcome-area">
    <h1 class="welcome-header">Welcome {{ userInfo.displayName }}!</h1>
    <nav aria-label="Quick actions">
      <ul role="list" class="welcome-actions list-unstyled">
        <li><router-link :to="{ name: 'createLeague' }" class="btn btn-sm btn-primary">Create a League</router-link></li>
        <li v-if="isPlusUser"><router-link :to="{ name: 'createConference' }" class="btn btn-sm btn-primary">Create a Conference</router-link></li>
        <li><router-link :to="{ name: 'criticsRoyale' }" class="btn btn-sm btn-primary">Play Critics Royale</router-link></li>
        <li v-if="isFactChecker || isAdmin">
          <router-link :to="{ name: 'adminConsole' }" class="btn btn-sm btn-secondary">
            Admin Console
            <b-badge v-if="adminTaskTotalCount" variant="danger" class="ms-1">{{ adminTaskTotalCount }}</b-badge>
          </router-link>
        </li>
      </ul>
    </nav>
    <latestAnnouncement v-if="isLargeScreen && latestAnnouncement" :announcement="latestAnnouncement" class="welcome-announcement" />
  </div>

  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else-if="!homePageLoaded" />
  <div v-else class="row g-4">
    <div class="col-lg-8 col-md-12">
      <b-card v-if="userInfo" title="Leagues" title-tag="h2">
        <b-tabs ref="leagueTabs" pills class="league-tabs" :class="{ 'league-tabs-grid': !leagueTabsFitOneLine }">
          <b-tab title="My Leagues" title-item-class="tab-header">
            <leagueTable v-if="myStandardLeagues.length > 0" :leagues="myStandardLeagues" :league-icon="'user'" :show-archive="true"></leagueTable>
            <p v-else class="mb-0">You are not in any leagues! Why not create one?</p>
          </b-tab>
          <b-tab v-if="invitedLeagues.length > 0" title-item-class="tab-header">
            <template #title>
              League Invites
              <font-awesome-icon icon="exclamation-circle" size="lg" />
            </template>
            <leagueInviteTable :invites="invitedLeagues"></leagueInviteTable>
          </b-tab>
          <b-tab v-if="myConferences.length > 0" title="My Conferences" title-item-class="tab-header">
            <conferenceTable :conferences="myConferences"></conferenceTable>
          </b-tab>
          <b-tab title="Followed Leagues" title-item-class="tab-header">
            <leagueTable v-if="myFollowedLeagues.length > 0" :leagues="myFollowedLeagues" :league-icon="'users'" :show-unfollow="true" @league-unfollowed="onLeagueUnfollowed"></leagueTable>
            <p v-else class="mb-0">You are not following any public leagues!</p>
          </b-tab>
          <b-tab v-if="myArchivedLeagues.length > 0" title="Archived Leagues" title-item-class="tab-header">
            <leagueTable :leagues="myArchivedLeagues" :league-icon="'archive'" :show-un-archive="true"></leagueTable>
          </b-tab>
          <b-tab v-if="myTestLeagues.length > 0" title="Test Leagues" title-item-class="tab-header">
            <leagueTable :leagues="myTestLeagues" :league-icon="'atom'"></leagueTable>
          </b-tab>
        </b-tabs>
      </b-card>
    </div>

    <div v-if="!isLargeScreen && latestAnnouncement" class="col-12">
      <latestAnnouncement :announcement="latestAnnouncement" class="text-well" />
    </div>

    <div class="col-lg-4 col-md-12">
      <TopBidsAndDrops :top-bids-and-drops="topBidsAndDrops" :process-date="topBidsAndDropsProcessDate"></TopBidsAndDrops>
    </div>

    <div class="col-lg-8 col-md-12">
      <b-card v-if="gameNews">
        <gameNews :game-news="gameNews" mode="user" />
      </b-card>
    </div>

    <div class="col-lg-4 col-md-12">
      <b-card title="Popular Public Leagues" title-tag="h2">
        <div class="mb-2"><router-link :to="{ name: 'publicLeagues' }">View All</router-link></div>
        <b-table v-if="publicLeagues.length > 0" v-model:sort-by="sortBy" :items="publicLeagues" :fields="publicLeagueFields" bordered striped responsive small>
          <template #cell(leagueName)="data">
            <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: selectedYear } }">{{ data.item.leagueName }}</router-link>
            <font-awesome-icon v-if="!data.item.anyDraftStarted" v-b-popover.hover.top="'This league has not started a draft yet for this year.'" icon="hourglass-half" class="not-started-icon" />
          </template>
        </b-table>
      </b-card>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, useTemplateRef, type ComponentPublicInstance } from 'vue';
import { mapState } from 'pinia';
import { type BTableSortBy, type TableField } from 'bootstrap-vue-next';

import {
  combinedDataClient,
  generalClient,
  type CompleteLeagueInviteViewModel,
  type GameNewsViewModel,
  type LeagueWithStatusViewModel,
  type MinimalConferenceViewModel,
  type PublicLeagueYearViewModel,
  type SiteAnnouncementViewModel,
  type TopBidsAndDropsGameViewModel
} from '@/api/clients';
import { useAdminStore } from '@/store/adminStore';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ConferenceTable from '@/components/home/conferenceTable.vue';
import LatestAnnouncement from '@/components/home/latestAnnouncement.vue';
import LeagueInviteTable from '@/components/home/leagueInviteTable.vue';
import LeagueTable from '@/components/home/leagueTable.vue';
import TopBidsAndDrops from '@/components/home/topBidsAndDropsWidget.vue';
import GameNews from '@/components/shared/gameNews.vue';
import { useFitsOneLine } from '@/composables/useFitsOneLine';
import { useMediaQuery } from '@/composables/useMediaQuery';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'home',
  meta: {
    title: 'Home'
  }
});

interface HomeData {
  homePageLoaded: boolean;
  myLeagues: LeagueWithStatusViewModel[];
  invitedLeagues: CompleteLeagueInviteViewModel[];
  myFollowedLeagues: LeagueWithStatusViewModel[];
  myConferences: MinimalConferenceViewModel[];
  selectedYear: number;
  publicLeagues: PublicLeagueYearViewModel[];
  sortBy: BTableSortBy[];
  gameNews: GameNewsViewModel | null;
  topBidsAndDropsProcessDate: string | null;
  topBidsAndDrops: TopBidsAndDropsGameViewModel[];
  siteAnnouncements: SiteAnnouncementViewModel[];
}

export default defineComponent({
  setup() {
    const publicLeagueFields: TableField<PublicLeagueYearViewModel>[] = [
      { key: 'leagueName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'numberOfFollowers', label: 'Followers', sortable: true, thClass: 'bg-primary' }
    ];

    //loadAnnouncements has no alert: the announcements are extra, so a failure just leaves them out.
    //Below lg the announcement goes under the leagues, so a phone opens on the leagues, not the announcement.
    //The league tabs go to a grid when they'd wrap: a ragged second row of tabs looks like a mistake.
    const leagueTabs = useTemplateRef<ComponentPublicInstance>('leagueTabs');
    const leagueTabsFitOneLine = useFitsOneLine(() => leagueTabs.value?.$el as HTMLElement | undefined, '.nav', 'league-tabs-grid');

    return {
      publicLeagueFields,
      load: useRequest(),
      loadAnnouncements: useRequest(),
      isLargeScreen: useMediaQuery('(min-width: 992px)'),
      leagueTabsFitOneLine
    };
  },
  components: {
    LeagueTable,
    LeagueInviteTable,
    ConferenceTable,
    GameNews,
    LatestAnnouncement,
    LoadingSpinner,
    TopBidsAndDrops
  },
  data(): HomeData {
    return {
      homePageLoaded: false,
      myLeagues: [],
      invitedLeagues: [],
      myFollowedLeagues: [],
      myConferences: [],
      selectedYear: useInterLeagueStore().supportedYears.filter((x) => x.openForPlay)[0].year,
      publicLeagues: [],
      sortBy: [{ key: 'numberOfFollowers', order: 'desc' }],
      gameNews: null,
      topBidsAndDropsProcessDate: null,
      topBidsAndDrops: [],
      siteAnnouncements: []
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'userInfo', 'isAdmin', 'isFactChecker']),
    ...mapState(useAdminStore, ['adminTaskCounts']),
    adminTaskTotalCount() {
      return this.adminTaskCounts ? this.adminTaskCounts.totalCount : 0;
    },
    myStandardLeagues() {
      return this.myLeagues.filter((x) => !x.testLeague && !x.archived);
    },
    myArchivedLeagues() {
      return this.myLeagues.filter((x) => !x.testLeague && x.archived);
    },
    myTestLeagues() {
      return this.myLeagues.filter((x) => x.testLeague);
    },
    latestAnnouncement(): SiteAnnouncementViewModel | undefined {
      return this.siteAnnouncements[0];
    }
  },
  async created() {
    const adminStore = useAdminStore();
    await Promise.all([this.fetchHomePageData(), this.fetchSiteAnnouncements(), adminStore.fetchAdminTaskCounts()]);
  },
  methods: {
    async fetchSiteAnnouncements() {
      const result = await this.loadAnnouncements.makeRequest(() => generalClient.siteAnnouncements(), 'Something went wrong when fetching site announcements.');
      if (result.ok) {
        this.siteAnnouncements = result.value;
      }
    },
    onLeagueUnfollowed(leagueID: string) {
      this.myFollowedLeagues = this.myFollowedLeagues.filter((x) => x.leagueID !== leagueID);
    },
    async fetchHomePageData() {
      const result = await this.load.makeRequest(() => combinedDataClient.homePageData(), 'Something went wrong when loading the home page.');
      if (!result.ok) {
        return;
      }

      const response = result.value;

      //My Leagues
      this.myLeagues = response.myLeagues.filter((x) => x.userIsInLeague);
      this.myFollowedLeagues = response.myLeagues.filter((x) => x.userIsFollowingLeague);

      //Invited Leagues
      this.invitedLeagues = response.myInvites;

      //My Conferences
      this.myConferences = response.myConferences;

      //Game News
      this.gameNews = response.myGameNews;

      //Top Bids and Drops
      if (response.topBidsAndDrops) {
        this.topBidsAndDropsProcessDate = response.topBidsAndDrops.processDate;
        const allData = response.topBidsAndDrops.data;
        const yearWithMostData = response.topBidsAndDrops.yearWithMostData;
        this.topBidsAndDrops = allData[yearWithMostData];
      } else {
        this.topBidsAndDrops = [];
      }

      //Public Leagues
      this.publicLeagues = response.publicLeagues;

      this.homePageLoaded = true;
    }
  }
});
</script>

<style scoped>
.welcome-header {
  text-align: center;
}
.not-started-icon {
  margin-left: 8px;
  color: #888;
}
.welcome-area {
  margin-top: 10px;
  margin-bottom: 20px;
}

.welcome-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 0.5rem;
  margin-bottom: 0;
}

.welcome-actions .btn {
  margin-right: 0;
}

@media (min-width: 992px) {
  .welcome-actions .btn {
    padding-inline: 1rem;
  }
}

/* Below lg the actions take two columns of equal buttons, the last of an odd number both */
@media (max-width: 991.98px) {
  .welcome-actions {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    max-width: 32rem;
    margin: 0 auto;
  }

  .welcome-actions .btn {
    width: 100%;
    height: 100%;
  }

  .welcome-actions li:last-child:nth-child(odd) {
    grid-column: 1 / -1;
  }
}

.welcome-announcement {
  margin-top: 1.25rem;
}

div :deep(div.card) {
  background: rgba(50, 50, 50, 0.8);
}

div :deep(.card h2) {
  font-size: 25px;
}

div :deep(.tab-header) {
  margin-bottom: 5px;
}

/* The league tabs are outlined while unselected, so they read as tabs to pick from rather than plain text */
.league-tabs :deep(.nav-pills) {
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

.league-tabs :deep(.nav-pills .tab-header) {
  margin-bottom: 0;
}

.league-tabs :deep(.nav-pills .nav-link) {
  border: 1px solid var(--bs-primary);
}

.league-tabs :deep(.nav-pills .nav-link:not(.active)) {
  background-color: transparent;
}

.league-tabs :deep(.nav-pills .nav-link:not(.active):hover) {
  background-color: rgba(var(--bs-primary-rgb), 0.15);
}

/* Where the tabs would wrap (league-tabs-grid, from useFitsOneLine), they take two columns of equal width,
   as the quick actions do, the last of an odd number both */
.league-tabs-grid :deep(.nav-pills) {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  max-width: 32rem;
  margin-inline: auto;
}

.league-tabs-grid :deep(.nav-pills .nav-link) {
  width: 100%;
  height: 100%;
}

.league-tabs-grid :deep(.nav-pills .tab-header:last-child:nth-child(odd)) {
  grid-column: 1 / -1;
}
</style>
