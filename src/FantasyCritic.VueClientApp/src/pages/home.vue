<template>
  <div v-if="userInfo && !userInfo.emailConfirmed" class="alert alert-warning">
    <div>Your email address has not been confirmed. You cannot accept league invites via email until you do so.</div>
    <div>Check your email account for an email from us.</div>
    <span>
      If you are having issues, check out our
      <a href="/faq#technical" target="_blank">FAQ</a>
      page.
    </span>
  </div>

  <div v-if="userInfo" class="text-well welcome-area">
    <h1 class="welcome-header">Welcome {{ userInfo.displayName }}!</h1>
    <div class="row welcome-main">
      <div class="col-12 col-lg-4 mb-3 mb-lg-0 welcome-actions-col">
        <div class="welcome-actions" role="toolbar" aria-label="Quick actions">
          <b-button size="sm" variant="outline-primary" :to="{ name: 'createLeague' }" class="welcome-action-btn">Create a League</b-button>
          <b-button v-if="isPlusUser" size="sm" variant="outline-primary" :to="{ name: 'createConference' }" class="welcome-action-btn">Create a Conference</b-button>
          <b-button size="sm" variant="outline-primary" :to="{ name: 'criticsRoyale' }" class="welcome-action-btn">Play Critics Royale</b-button>
          <b-button v-show="isFactChecker || isAdmin" size="sm" variant="outline-warning" :to="{ name: 'adminConsole' }" class="welcome-action-btn">
            Admin Console
            <b-badge v-if="adminTaskTotalCount" variant="danger" class="ms-1">{{ adminTaskTotalCount }}</b-badge>
          </b-button>
        </div>
      </div>
      <div class="col-lg-8 col-12 welcome-announcements-col">
        <section v-if="latestAnnouncement" class="site-announcements" aria-label="Site announcements">
          <h2 class="site-announcements-heading">
            Announcements
            <router-link :to="{ name: 'siteUpdates' }">(See All)</router-link>
            <b-link href="/api/general/siteannouncementsrss" class="site-announcements-rss-link" target="_blank" rel="noopener">(RSS)</b-link>
          </h2>
          <siteAnnouncement :announcement="latestAnnouncement" class="mb-2" />
        </section>
      </div>
    </div>
  </div>

  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else-if="!homePageLoaded" />
  <template v-else>
    <div class="row">
      <div class="col-lg-8 col-md-12">
        <b-card v-if="userInfo" title="Leagues" title-tag="h2">
          <b-tabs pills class="league-tabs">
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

      <div class="col-lg-4 col-md-12">
        <hr class="d-md-block d-lg-none" />
        <TopBidsAndDrops :top-bids-and-drops="topBidsAndDrops" :process-date="topBidsAndDropsProcessDate"></TopBidsAndDrops>
      </div>
    </div>

    <hr />

    <div class="row">
      <div class="col-lg-8 col-md-12">
        <b-card v-if="gameNews">
          <gameNews :game-news="gameNews" mode="user" />
        </b-card>
      </div>

      <div class="col-lg-4 col-md-12">
        <hr class="d-md-block d-lg-none" />
        <b-card title="Popular Public Leagues" title-tag="h2">
          <div class="mb-2"><router-link :to="{ name: 'publicLeagues' }">View All</router-link></div>

          <div v-if="publicLeagues.length > 0" class="row">
            <div class="col-12 px-0">
              <b-table v-model:sort-by="sortBy" :items="publicLeagues" :fields="publicLeagueFields" bordered striped responsive small>
                <template #cell(leagueName)="data">
                  <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: selectedYear } }">{{ data.item.leagueName }}</router-link>
                  <font-awesome-icon
                    v-if="!data.item.anyDraftStarted"
                    v-b-popover.hover.top="'This league has not started a draft yet for this year.'"
                    icon="hourglass-half"
                    class="not-started-icon" />
                </template>
              </b-table>
            </div>
          </div>
        </b-card>
      </div>
    </div>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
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
import LeagueInviteTable from '@/components/home/leagueInviteTable.vue';
import LeagueTable from '@/components/home/leagueTable.vue';
import TopBidsAndDrops from '@/components/home/topBidsAndDropsWidget.vue';
import GameNews from '@/components/shared/gameNews.vue';
import SiteAnnouncement from '@/components/shared/siteAnnouncement.vue';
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
  topBidsAndDrops: TopBidsAndDropsGameViewModel[] | null;
  siteAnnouncements: SiteAnnouncementViewModel[];
}

export default defineComponent({
  setup() {
    const publicLeagueFields: TableField<PublicLeagueYearViewModel>[] = [
      { key: 'leagueName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'numberOfFollowers', label: 'Followers', sortable: true, thClass: 'bg-primary' }
    ];

    //loadAnnouncements has no alert: the announcements are extra, so a failure just leaves them out.
    return { publicLeagueFields, load: useRequest(), loadAnnouncements: useRequest() };
  },
  components: {
    LeagueTable,
    LeagueInviteTable,
    ConferenceTable,
    GameNews,
    SiteAnnouncement,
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
      topBidsAndDrops: null,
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
      const result = await this.loadAnnouncements.makeRequest(() => generalClient.siteAnnouncements(), 'Failed to load the site announcements.');
      if (result.ok) {
        this.siteAnnouncements = result.value;
      }
    },
    onLeagueUnfollowed(leagueID: string) {
      this.myFollowedLeagues = this.myFollowedLeagues.filter((x) => x.leagueID !== leagueID);
    },
    async fetchHomePageData() {
      const result = await this.load.makeRequest(() => combinedDataClient.homePageData(), 'Failed to load your home page.');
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

.welcome-actions-col {
  display: flex;
  justify-content: center;
  /* Size the button toolbar by column width so we can switch grid columns without tying it to full-page breakpoints */
  container-type: inline-size;
  container-name: welcome-actions;
}

.welcome-actions {
  display: grid;
  grid-template-columns: 1fr;
  gap: 0.5rem;
}

/* Wide enough actions column: two compact columns */
@container welcome-actions (min-width: 26rem) {
  .welcome-actions {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

/* Odd count in 2-col mode: last button spans full width */
@container welcome-actions (min-width: 26rem) {
  .welcome-actions .welcome-action-btn:last-child:nth-child(odd) {
    grid-column: 1 / -1;
  }
}

@media (min-width: 992px) {
  /* Equal-height columns (row default stretch); center the button grid vertically vs. announcements */
  .welcome-actions-col {
    display: flex;
    flex-direction: column;
    justify-content: center;
    align-items: stretch;
  }

  .welcome-actions {
    margin-top: 0;
    max-width: none;
  }
}

.site-announcements {
  margin-top: 0.75rem;
  margin-bottom: 0.35rem;
}

.site-announcements-heading {
  font-size: 1.1rem;
  font-weight: bold;
  margin-bottom: 0.5rem;
  text-align: center;
}

.site-announcements-rss-link {
  margin-left: 0.35rem;
}

@media (min-width: 992px) {
  .site-announcements-heading {
    text-align: left;
  }
}

div :deep(div.card) {
  background: rgba(50, 50, 50, 0.8);
}

div :deep(.card-title) {
  font-size: 25px;
}

div :deep(.tab-header) {
  margin-bottom: 5px;
}

div :deep(.welcome-action-btn) {
  padding-top: 10px;
}
</style>
