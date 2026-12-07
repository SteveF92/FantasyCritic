<template>
  <h1>Admin Console</h1>
  <b-alert v-if="action.errorInfo" variant="danger" :model-value="true">'{{ jobAttempted }}' failed: {{ action.errorInfo }}</b-alert>
  <b-alert v-else-if="action.isBusy" variant="info" :model-value="true">Request is processing...</b-alert>
  <b-alert v-else-if="jobAttempted && lastQueuedJob" variant="success" :model-value="true">'{{ jobAttempted }}' queued.</b-alert>
  <b-alert v-else-if="jobAttempted" variant="success" :model-value="true">'{{ jobAttempted }}' successfully run.</b-alert>

  <div class="row">
    <div :class="hasRightColumn ? 'col-lg-4' : 'col-12'">
      <section v-if="isFactChecker" class="mb-3">
        <h2>Master Games</h2>
        <div class="button-row">
          <b-button size="sm" variant="info" :to="{ name: 'activeMasterGameRequests' }">
            Requests
            <b-badge v-if="masterGameRequestCount" variant="danger" class="ms-1">{{ masterGameRequestCount }}</b-badge>
          </b-button>
          <b-button size="sm" variant="info" :to="{ name: 'activeMasterGameChangeRequests' }">
            Change requests
            <b-badge v-if="masterGameChangeRequestCount" variant="danger" class="ms-1">{{ masterGameChangeRequestCount }}</b-badge>
          </b-button>
          <b-button size="sm" variant="info" :to="{ name: 'masterGameCreator' }">Add new</b-button>
          <b-button size="sm" variant="warning" :aria-expanded="showMergeMasterGame" aria-controls="mergeMasterGameForm" @click="showMergeMasterGame = !showMergeMasterGame">Merge</b-button>
          <b-button size="sm" variant="info" :to="{ name: 'pendingMasterGameUpdates' }">Pending Discord updates</b-button>
        </div>
        <form v-show="showMergeMasterGame" id="mergeMasterGameForm" class="mt-2" @submit.prevent="mergeMasterGame">
          <div class="mb-3">
            <label for="removeMasterGameID" class="form-label">Master Game ID (To Remove)</label>
            <input id="removeMasterGameID" v-model="removeMasterGameID" type="text" autocomplete="off" class="form-control form-control-sm" />
          </div>
          <div class="mb-3">
            <label for="mergeIntoMasterGameID" class="form-label">Master Game ID (To Merge Into)</label>
            <input id="mergeIntoMasterGameID" v-model="mergeIntoMasterGameID" type="text" autocomplete="off" class="form-control form-control-sm" />
          </div>
          <b-button type="submit" variant="danger" size="sm" :disabled="!canMergeMasterGame">Merge Games</b-button>
        </form>
      </section>

      <section v-if="isAdmin" class="mb-3">
        <h2>Site Management</h2>
        <div class="button-row">
          <b-button size="sm" variant="info" :to="{ name: 'adminSupportTickets' }">
            Support tickets
            <b-badge v-if="supportTicketCount" variant="danger" class="ms-1">{{ supportTicketCount }}</b-badge>
          </b-button>
          <b-button size="sm" variant="info" :to="{ name: 'adminSiteAnnouncements' }">Site announcements</b-button>
        </div>
      </section>

      <section v-if="isFactChecker" class="mb-3">
        <h2>Data Refresh Jobs</h2>
        <div class="button-row">
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="enqueueJob('Full Refresh', () => factCheckerClient.fullDataRefresh())">Full Refresh</b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="enqueueJob('Refresh Critic Scores', () => factCheckerClient.refreshCriticInfo())"> Critic Scores </b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="enqueueJob('Refresh GG Info', () => factCheckerClient.refreshGGInfo())">GG Info</b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="enqueueJob('Update Fantasy Points', () => factCheckerClient.updateFantasyPoints())"> Fantasy Points </b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="enqueueJob('Refresh Caches', () => factCheckerClient.refreshCaches())">Caches</b-button>
        </div>
      </section>

      <section v-if="isActionRunner" class="mb-3">
        <h2>Action Processing</h2>
        <b-alert v-if="loadBidTimes.errorInfo" variant="danger" :model-value="true">{{ loadBidTimes.errorInfo }}</b-alert>
        <div class="d-flex align-items-center gap-2 mb-2">
          <toggleSwitch
            id="actionProcessingModeToggle"
            v-model="actionProcessingModeSwitch"
            class="mb-0"
            :disabled="action.isBusy"
            :labels="{ checked: 'On', unchecked: 'Off' }"
            :height="24"
            @change="changeActionProcessingMode" />
          <label for="actionProcessingModeToggle" class="fw-normal">Action processing mode</label>
        </div>

        <b-alert v-if="loadAutomatedActionProcessing.errorInfo" variant="danger" :model-value="true">{{ loadAutomatedActionProcessing.errorInfo }}</b-alert>
        <div v-if="automatedActionProcessingLoaded" class="d-flex align-items-center gap-2 mb-2">
          <toggleSwitch
            id="automatedActionProcessingToggle"
            v-model="automatedActionProcessingSwitch"
            class="mb-0"
            :disabled="action.isBusy"
            :labels="{ checked: 'On', unchecked: 'Off' }"
            :height="24"
            @change="changeAutomatedActionProcessing" />
          <label for="automatedActionProcessingToggle" class="fw-normal">Automated action processing</label>
        </div>
        <div class="button-row">
          <b-button size="sm" variant="info" :to="{ name: 'actionProcessingDryRunResults' }">Dry Run</b-button>
          <b-button size="sm" variant="info" href="/api/ActionRunner/ComparableActionProcessingDryRun">Comparable Dry Run (CSV)</b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="runAction('Send Action Processing Pre-Check Email', () => actionRunnerClient.sendActionProcessingPreCheckEmail())">
            Send Action Processing Pre-Check Email
          </b-button>
          <b-button size="sm" variant="danger" :disabled="action.isBusy" @click="enqueueJob('Process Actions', () => actionRunnerClient.processActions())">Process Actions</b-button>
        </div>
      </section>

      <section v-if="isActionRunner" class="mb-3">
        <h2>Database</h2>
        <div class="button-row">
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="getRecentDatabaseSnapshots">Show Snapshots</b-button>
          <b-button size="sm" variant="warning" :disabled="action.isBusy" @click="enqueueJob('Snapshot Database', () => actionRunnerClient.snapshotDatabase())"> Snapshot Database </b-button>
          <b-button size="sm" variant="warning" :disabled="action.isBusy" @click="enqueueJob('Archive Database', () => actionRunnerClient.archiveDatabase())"> Archive Database </b-button>
        </div>
        <b-table v-if="recentSnapshots" :items="recentSnapshots" :fields="snapshotFields" class="mt-2" striped bordered responsive small>
          <template #cell(creationTime)="row">{{ formatSnapshotTime(row.item.creationTime) }}</template>
        </b-table>
      </section>

      <section v-if="isAdmin" class="mb-3">
        <h2>Worker</h2>
        <div class="button-row">
          <b-button size="sm" variant="danger" :disabled="action.isBusy" @click="turnOffWorker">Turn Off Worker</b-button>
          <b-button size="sm" variant="info" :disabled="action.isBusy" @click="turnOnWorker">Turn On Worker</b-button>
        </div>
      </section>

      <section v-if="isAdmin || isActionRunner" class="mb-3">
        <h2>Other Actions</h2>
        <div class="button-row">
          <b-button
            v-if="isAdmin"
            size="sm"
            variant="info"
            :aria-expanded="showResendConfirmationEmail"
            aria-controls="resendConfirmationEmailForm"
            @click="showResendConfirmationEmail = !showResendConfirmationEmail">
            Resend Confirmation Email
          </b-button>

          <!-- bootstrap-vue-next gives a b-dropdown-item-button role="menu", as if each were a menu of its own. -->
          <b-dropdown v-if="isDevelopment && isAdmin" text="Discord Test Pushes" size="sm" variant="danger" class="btn-group" :disabled="action.isBusy">
            <b-dropdown-item-button role="menuitem" @click="runAction('Send Spoof Score Update', () => adminClient.sendSpoofScoreUpdate())">Spoof Score Update</b-dropdown-item-button>
            <b-dropdown-item-button role="menuitem" @click="runAction('Send Spoof Edit Update', () => adminClient.sendSpoofEditUpdate())">Spoof Edit Update</b-dropdown-item-button>
            <b-dropdown-item-button role="menuitem" @click="runAction('Send Spoof NewGame Update', () => adminClient.sendSpoofNewUpdate())">Spoof NewGame Update</b-dropdown-item-button>
            <b-dropdown-item-button role="menuitem" @click="runAction('Send Spoof Released Update', () => adminClient.sendSpoofReleasedUpdate())">Spoof Released Update</b-dropdown-item-button>
          </b-dropdown>

          <!-- The padding keeps its top, which opens upwards, out from under the sticky nav. -->
          <b-dropdown text="Other Jobs" size="sm" variant="secondary" class="btn-group" :disabled="action.isBusy" :boundary-padding="{ top: 64 }">
            <template v-if="isActionRunner">
              <b-dropdown-header>Bids and auctions</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Process Special Auctions', () => actionRunnerClient.processSpecialAuctions())"
                >Process Special Auctions</b-dropdown-item-button
              >
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Update Top Bids And Drops', () => actionRunnerClient.updateTopBidsAndDrops())"
                >Update Top Bids And Drops</b-dropdown-item-button
              >
            </template>
            <template v-if="isAdmin">
              <b-dropdown-header>Notifications</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Send Public Bidding Emails', () => adminClient.sendPublicBiddingEmails())"
                >Send Public Bidding Emails</b-dropdown-item-button
              >
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Push Public Bidding Messages', () => adminClient.pushPublicBiddingDiscordMessages())">
                Push Public Bidding Messages
              </b-dropdown-item-button>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Send Releasing This Week Update', () => adminClient.sendReleasingThisWeekUpdate())">
                Send Releasing This Week Update
              </b-dropdown-item-button>

              <b-dropdown-header>League maintenance</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Make Slots Consistent', () => adminClient.makePublisherSlotsConsistent())">Make Slots Consistent</b-dropdown-item-button>
              <b-dropdown-item-button role="menuitem" @click="showGrantSuperDrops()">Grant Super Drops</b-dropdown-item-button>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Expire Trades', () => adminClient.expireTrades())">Expire Trades</b-dropdown-item-button>

              <b-dropdown-header>Year end</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('End Of Year Rollover', () => adminClient.endOfYearRollover())">End Of Year Rollover</b-dropdown-item-button>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Send Final Year Standings', () => adminClient.sendFinalYearStandings())"
                >Send Final Year Standings</b-dropdown-item-button
              >

              <b-dropdown-header>Winners and Royale</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Recalculate Last Season Winners', () => adminClient.recalculateWinners())"
                >Recalculate Last Season Winners</b-dropdown-item-button
              >
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Recalculate Royale Winners', () => adminClient.recalculateRoyaleWinners())"
                >Recalculate Royale Winners</b-dropdown-item-button
              >
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Recompute Rules Based Royale Groups', () => adminClient.recomputeRulesBasedRoyaleGroups())">
                Recompute Rules Based Royale Groups
              </b-dropdown-item-button>

              <b-dropdown-header>Scheduled data</b-dropdown-header>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Refresh Patreon', () => adminClient.refreshPatreonInfo())">Refresh Patreon</b-dropdown-item-button>
              <b-dropdown-item-button role="menuitem" @click="confirmOtherJob('Update Daily Publisher Statistics', () => adminClient.updateDailyPublisherStatistics())">
                Update Daily Publisher Statistics
              </b-dropdown-item-button>
            </template>
          </b-dropdown>
        </div>
        <form v-if="isAdmin" v-show="showResendConfirmationEmail" id="resendConfirmationEmailForm" class="mt-2" @submit.prevent="resendConfirmationEmail">
          <div class="mb-3">
            <label for="resendConfirmationUserID" class="form-label">User ID</label>
            <input id="resendConfirmationUserID" v-model="resendConfirmationUserID" type="text" autocomplete="off" class="form-control form-control-sm" />
          </div>
          <b-button type="submit" variant="info" size="sm" :disabled="!canResendConfirmationEmail">Send Confirmation</b-button>
        </form>
      </section>

      <section v-if="isAdmin">
        <h2>Build</h2>
        <b-alert v-if="loadBuildInfo.errorInfo" variant="danger" :model-value="true">Could not load build info: {{ loadBuildInfo.errorInfo }}</b-alert>
        <div v-else-if="buildInfo">
          <div v-if="buildInfo.isLocalBuild" class="alert alert-info">No release file found, so this is a local build. Deployed instances get one from the deploy pipeline.</div>
          <table class="table table-sm table-bordered w-auto">
            <tbody>
              <tr v-if="buildInfo.commitHash">
                <th scope="row">Commit</th>
                <td>
                  <a v-if="buildInfo.commitUrl" :href="buildInfo.commitUrl" target="_blank" rel="noopener">{{ buildInfo.shortCommitHash }}</a>
                  <span v-else>{{ buildInfo.shortCommitHash }}</span>
                  <span v-if="gitRefName">({{ gitRefName }})</span>
                </td>
              </tr>
              <tr v-if="buildInfo.commitDate">
                <th scope="row">Commit date</th>
                <td>{{ formatDateTime(buildInfo.commitDate) }}</td>
              </tr>
              <tr v-if="buildInfo.deployedAt">
                <th scope="row">Deployed</th>
                <td>{{ formatDateTime(buildInfo.deployedAt) }}</td>
              </tr>
              <tr>
                <th scope="row">Running since</th>
                <td>{{ formatDateTime(buildInfo.processStartedAt) }}</td>
              </tr>
              <tr v-if="buildInfo.builtAt">
                <th scope="row">Built</th>
                <td>{{ formatDateTime(buildInfo.builtAt) }}</td>
              </tr>
              <tr v-if="buildInfo.releaseID">
                <th scope="row">Release</th>
                <td>
                  {{ buildInfo.releaseID }}
                  <span v-if="buildInfo.deployedEnvironment">({{ buildInfo.deployedEnvironment }})</span>
                </td>
              </tr>
              <tr v-if="buildInfo.buildRunUrl">
                <th scope="row">Build log</th>
                <td><a :href="buildInfo.buildRunUrl" target="_blank" rel="noopener">GitHub Actions run</a></td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </div>

    <div v-if="hasRightColumn" class="col-lg-8">
      <section v-if="isAdmin" class="mb-3">
        <h2>Services</h2>
        <service-monitor ref="serviceMonitor"></service-monitor>
      </section>

      <section v-if="isJobManager" class="mb-3">
        <h2>Recent Jobs</h2>
        <recent-jobs-table ref="jobsTable"></recent-jobs-table>
      </section>
    </div>
  </div>

  <responsiveModal id="grantSuperDropsModal" ref="grantSuperDropsModalRef" title="Grant Super Drops" no-footer @show="superDropConfirmation = ''">
    <p>This queues a job that grants super drops to every eligible publisher that has not already received them.</p>
    <form @submit.prevent="grantSuperDrops">
      <div class="mb-3">
        <label for="superDropConfirmation" class="form-label fw-normal">
          If you are sure, type
          <strong>I want to grant super drops</strong>
          into the box below and click the button.
        </label>
        <input id="superDropConfirmation" v-model="superDropConfirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canGrantSuperDrops">Queue job</b-button>
    </form>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { TableField } from 'bootstrap-vue-next';
import { DateTime } from 'luxon';

import {
  actionRunnerClient,
  adminClient,
  factCheckerClient,
  type AdminResendConfirmationEmail,
  type BuildInfoViewModel,
  type DatabaseSnapshotInfoViewModel,
  type FantasyCriticJobViewModel,
  type MergeGameRequest
} from '@/api/clients';
import { useAdminStore } from '@/store/adminStore';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useConfirm } from '@/utilities/confirm';
import { formatDateTime } from '@/utilities/formatters';
import RecentJobsTable from '@/components/admin/recentJobsTable.vue';
import ServiceMonitor from '@/components/admin/serviceMonitor.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import ToggleSwitch from '@/components/generic/toggleSwitch.vue';
import { useRequest, type RequestResult } from '@/composables/useRequest';

definePage({
  name: 'adminConsole',
  meta: {
    title: 'Admin Console',
    adminOnly: true
  }
});

interface AdminConsoleData {
  jobAttempted: string;
  lastQueuedJob: FantasyCriticJobViewModel | null;
  recentSnapshots: DatabaseSnapshotInfoViewModel[] | null;
  showResendConfirmationEmail: boolean;
  showMergeMasterGame: boolean;
  removeMasterGameID: string;
  mergeIntoMasterGameID: string;
  resendConfirmationUserID: string;
  superDropConfirmation: string;
  actionProcessingModeSwitch: boolean;
  automatedActionProcessingSwitch: boolean;
  automatedActionProcessingLoaded: boolean;
  buildInfo: BuildInfoViewModel | null;
}

export default defineComponent({
  setup() {
    const snapshotFields: TableField<DatabaseSnapshotInfoViewModel>[] = [
      { key: 'snapshotName', label: 'Snapshot Name', thClass: 'bg-primary', tdClass: 'text-break' },
      { key: 'creationTime', label: 'Creation Time', thClass: 'bg-primary' },
      { key: 'percent', label: 'Percent', thClass: 'bg-primary' },
      { key: 'status', label: 'Status', thClass: 'bg-primary' }
    ];

    //The template calls the clients directly. Returned from setup, so Vue does not try to make the singletons reactive.
    return {
      confirm: useConfirm(),
      loadBidTimes: useRequest(),
      loadAutomatedActionProcessing: useRequest(),
      loadBuildInfo: useRequest(),
      action: useRequest(),
      actionRunnerClient,
      adminClient,
      factCheckerClient,
      isDevelopment: import.meta.env.DEV,
      snapshotFields
    };
  },
  components: {
    RecentJobsTable,
    ResponsiveModal,
    ServiceMonitor,
    ToggleSwitch
  },
  data(): AdminConsoleData {
    return {
      jobAttempted: '',
      lastQueuedJob: null,
      recentSnapshots: null,
      showResendConfirmationEmail: false,
      showMergeMasterGame: false,
      removeMasterGameID: '',
      mergeIntoMasterGameID: '',
      resendConfirmationUserID: '',
      superDropConfirmation: '',
      actionProcessingModeSwitch: false,
      automatedActionProcessingSwitch: false,
      automatedActionProcessingLoaded: false,
      buildInfo: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isAdmin', 'isFactChecker', 'isActionRunner', 'isJobManager']),
    ...mapState(useAdminStore, ['adminTaskCounts']),
    ...mapState(useInterLeagueStore, ['bidTimes']),
    masterGameRequestCount(): number | undefined {
      return this.adminTaskCounts.masterGameRequestCount;
    },
    masterGameChangeRequestCount(): number | undefined {
      return this.adminTaskCounts.masterGameChangeRequestCount;
    },
    supportTicketCount(): number | undefined {
      return this.adminTaskCounts.supportTicketCount;
    },
    //Jobs are for job managers and services are for admins. Anyone else gets the buttons at full width.
    hasRightColumn(): boolean {
      return this.isJobManager || this.isAdmin;
    },
    canMergeMasterGame(): boolean {
      return !!this.removeMasterGameID.trim() && !!this.mergeIntoMasterGameID.trim() && !this.action.isBusy;
    },
    canResendConfirmationEmail(): boolean {
      return !!this.resendConfirmationUserID.trim() && !this.action.isBusy;
    },
    canGrantSuperDrops(): boolean {
      return this.superDropConfirmation.trim() === 'I want to grant super drops' && !this.action.isBusy;
    },
    gitRefName(): string | null {
      if (!this.buildInfo || !this.buildInfo.gitRef) {
        return null;
      }

      return this.buildInfo.gitRef.replace(/^refs\/(heads|tags)\//, '');
    }
  },
  watch: {
    bidTimes: {
      immediate: true,
      handler() {
        this.actionProcessingModeSwitch = this.bidTimes.actionProcessingMode;
      }
    }
  },
  async created() {
    const adminStore = useAdminStore();
    await adminStore.fetchAdminTaskCounts();
    await this.fetchBuildInfo();
    await this.fetchAutomatedActionProcessing();
  },
  methods: {
    formatDateTime,
    async fetchAutomatedActionProcessing(): Promise<void> {
      if (!this.isActionRunner) {
        return;
      }

      const result = await this.loadAutomatedActionProcessing.makeRequest(
        () => actionRunnerClient.getEnableAutomatedActionProcessing(),
        'Something went wrong when fetching automated action processing status.'
      );
      if (result.ok) {
        this.automatedActionProcessingSwitch = result.value;
        this.automatedActionProcessingLoaded = true;
      }
    },
    async fetchBuildInfo(): Promise<void> {
      //The endpoint is admin only, so don't bother calling it for fact checkers or action runners.
      if (!this.isAdmin) {
        return;
      }

      const result = await this.loadBuildInfo.makeRequest(() => adminClient.buildInfo(), 'Something went wrong.');
      if (result.ok) {
        this.buildInfo = result.value;
      }
    },
    //For buttons that queue a background job. The call returns the queued job.
    async enqueueJob(label: string, call: () => Promise<FantasyCriticJobViewModel>): Promise<void> {
      const result = await this.runActionWithResult(label, call);
      if (!result.ok) {
        return;
      }

      this.lastQueuedJob = result.value;
      await (this.$refs.jobsTable as InstanceType<typeof RecentJobsTable> | undefined)?.showLatest(result.value);
    },
    //For the Other Jobs menu, where a stray click should not queue anything.
    async confirmOtherJob(label: string, call: () => Promise<FantasyCriticJobViewModel>): Promise<void> {
      const confirmed = await this.confirm(`Queue the '${label}' job?`, {
        title: 'Queue Job',
        okTitle: 'Queue job',
        okVariant: 'danger',
        cancelTitle: 'Cancel'
      });
      if (!confirmed) {
        return;
      }

      await this.enqueueJob(label, call);
    },
    //For everything that still does its work inside the request. Returns false if the request failed.
    async runAction(label: string, call: () => Promise<unknown>): Promise<boolean> {
      const result = await this.runActionWithResult(label, call);
      return result.ok;
    },
    //Like runAction, for a call whose response the console uses.
    async runActionWithResult<T>(label: string, call: () => Promise<T>): Promise<RequestResult<T>> {
      this.lastQueuedJob = null;
      this.jobAttempted = label;

      return this.action.makeRequest(call, 'Something went wrong.');
    },
    async changeActionProcessingMode(enabled: boolean): Promise<void> {
      const label = enabled ? 'Turn on action processing mode' : 'Turn off action processing mode';
      const call = enabled ? () => actionRunnerClient.turnOnActionProcessingMode() : () => actionRunnerClient.turnOffActionProcessingMode();
      const succeeded = await this.runAction(label, call);
      if (!succeeded) {
        this.actionProcessingModeSwitch = !enabled;
      }

      //The server is the truth: new bid times set the switch.
      const interLeagueStore = useInterLeagueStore();
      await this.loadBidTimes.makeRequest(() => interLeagueStore.refreshBasicData(), 'Something went wrong when fetching action processing mode status.');
    },
    async changeAutomatedActionProcessing(enabled: boolean): Promise<void> {
      const label = enabled ? 'Turn on automated action processing' : 'Turn off automated action processing';
      const call = enabled ? () => actionRunnerClient.turnOnAutomatedActionProcessing() : () => actionRunnerClient.turnOffAutomatedActionProcessing();
      const succeeded = await this.runAction(label, call);
      if (!succeeded) {
        this.automatedActionProcessingSwitch = !enabled;
      }

      //As with the mode switch, the server is the truth.
      await this.fetchAutomatedActionProcessing();
    },
    //Turning the worker off only stops it pulling new jobs. The service monitor shows it Draining, then Off.
    async turnOffWorker(): Promise<void> {
      const confirmed = await this.confirm(
        'The worker will finish the job it is running, then pick up nothing new until it is turned back on. Scheduled jobs keep queuing in the meantime and run when it is.',
        {
          title: 'Turn Off Worker',
          okTitle: 'Turn off',
          okVariant: 'danger',
          cancelTitle: 'Cancel'
        }
      );
      if (!confirmed) {
        return;
      }

      await this.runAction('Turn Off Worker', () => adminClient.turnOffWorker());
      await this.refreshServiceMonitor();
    },
    async turnOnWorker(): Promise<void> {
      await this.runAction('Turn On Worker', () => adminClient.turnOnWorker());
      await this.refreshServiceMonitor();
    },
    async refreshServiceMonitor(): Promise<void> {
      await (this.$refs.serviceMonitor as InstanceType<typeof ServiceMonitor> | undefined)?.refresh();
    },
    showGrantSuperDrops(): void {
      this.grantSuperDropsModal()?.show();
    },
    grantSuperDropsModal(): InstanceType<typeof ResponsiveModal> | undefined {
      return this.$refs.grantSuperDropsModalRef as InstanceType<typeof ResponsiveModal> | undefined;
    },
    async grantSuperDrops(): Promise<void> {
      if (!this.canGrantSuperDrops) {
        return;
      }

      //As with the other jobs, whether it was queued is in the banner at the top of the page.
      this.grantSuperDropsModal()?.hide();
      await this.enqueueJob('Grant Super Drops', () => adminClient.grantSuperDrops());
    },
    async mergeMasterGame(): Promise<void> {
      if (!this.canMergeMasterGame) {
        return;
      }

      const request: MergeGameRequest = {
        removeMasterGameID: this.removeMasterGameID.trim(),
        mergeIntoMasterGameID: this.mergeIntoMasterGameID.trim()
      };

      const succeeded = await this.runAction('Merge Master Games', () => factCheckerClient.mergeMasterGame(request));
      if (succeeded) {
        this.removeMasterGameID = '';
        this.mergeIntoMasterGameID = '';
      }
    },
    async getRecentDatabaseSnapshots(): Promise<void> {
      const result = await this.runActionWithResult('Getting snapshots', () => actionRunnerClient.getRecentDatabaseSnapshots());
      if (result.ok) {
        this.recentSnapshots = result.value;
      }
    },
    //The server sends Eastern time without a zone, so it's shown without one.
    formatSnapshotTime(creationTime: string): string {
      return DateTime.fromISO(creationTime).toLocaleString(DateTime.DATETIME_SHORT);
    },
    async resendConfirmationEmail(): Promise<void> {
      if (!this.canResendConfirmationEmail) {
        return;
      }

      const request: AdminResendConfirmationEmail = {
        userID: this.resendConfirmationUserID.trim()
      };

      const succeeded = await this.runAction('Resend Confirmation Email', () => adminClient.resendConfirmationEmail(request));
      if (succeeded) {
        this.resendConfirmationUserID = '';
      }
    }
  }
});
</script>

<style scoped>
/* An h4's size: there are ten of these, most of them over a row or two of small buttons. */
h2 {
  font-size: min(calc(1.275rem + 0.3vw), 1.5rem);
}
</style>
