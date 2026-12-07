<template>
  <responsiveModal id="manager-set-auto-draft-form" ref="modal" size="lg" title="Edit Auto Draft" no-footer @show="initialize">
    <p>You can use this form to turn on or turn off autodraft for one of your players.</p>

    <form @submit.prevent="setAutoDraft">
      <div v-for="settings in publisherSettings" :key="settings.publisherID" class="publisher-auto-draft">
        <label :for="`auto-draft-mode-${settings.publisherID}`" class="form-label">{{ settings.publisherName }}</label>
        <b-form-select :id="`auto-draft-mode-${settings.publisherID}`" v-model="settings.autoDraftMode" :options="autoDraftOptions" @update:model-value="onModeChange(settings)"></b-form-select>
        <b-form-checkbox v-model="settings.onlyDraftFromWatchlist" :disabled="settings.autoDraftMode === 'Off'">
          Only from Watchlist
          <span class="visually-hidden">{{ settings.publisherName }}</span>
        </b-form-checkbox>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">Set Auto Draft</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>

    <div class="alert alert-info mt-3 mb-0">
      <p>
        If you turn on the 'Standard Games Only' mode, then the site will not autodraft counter picks for that player. They will need to make their selections themselves, or you can draft for them as
        league manager.
      </p>
      <p>
        If you check 'Only from Watchlist', auto draft will only consider games on that player's watchlist. If no watchlist games are available, the auto draft will stop and the player will need to
        make the pick manually.
      </p>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type ManagerSetAutoDraftRequest, type PublisherAutoDraftSettingsRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface PublisherAutoDraftSettings {
  publisherID: string;
  publisherName: string;
  autoDraftMode: string;
  onlyDraftFromWatchlist: boolean;
}

interface ManagerSetAutoDraftFormData {
  publisherSettings: PublisherAutoDraftSettings[];
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    const autoDraftOptions: { value: string; text: string }[] = [
      { text: 'Off', value: 'Off' },
      { text: "Standard Games Only (Don't Auto Draft Counter Picks)", value: 'StandardGamesOnly' },
      { text: 'On (Including Counter Picks)', value: 'All' }
    ];

    return { autoDraftOptions, submit: useRequest() };
  },
  data(): ManagerSetAutoDraftFormData {
    return {
      publisherSettings: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.publisherSettings = this.requiredLeagueYear.publishers.map((p) => ({
        publisherID: p.publisherID,
        publisherName: p.publisherName,
        autoDraftMode: p.autoDraftMode,
        onlyDraftFromWatchlist: p.onlyAutoDraftFromWatchlist
      }));
      this.submit.reset();
    },
    onModeChange(settings: PublisherAutoDraftSettings): void {
      if (settings.autoDraftMode === 'Off') {
        settings.onlyDraftFromWatchlist = false;
      }
    },
    async setAutoDraft(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const publisherAutoDraft: Record<string, PublisherAutoDraftSettingsRequest> = {};
      for (const settings of this.publisherSettings) {
        publisherAutoDraft[settings.publisherID] = {
          mode: settings.autoDraftMode,
          onlyDraftFromWatchlist: settings.onlyDraftFromWatchlist
        };
      }

      const request: ManagerSetAutoDraftRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        publisherAutoDraft
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setAutoDraft(request), 'Something went wrong when setting auto draft.');
      if (!result.ok) {
        // With many publishers, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Auto draft changed.');
    }
  }
});
</script>

<style scoped>
.publisher-auto-draft {
  margin-bottom: 1rem;
}

.publisher-auto-draft .form-check {
  margin: 0.5rem 0 0;
}

/* Room for each publisher on one line. */
@media (min-width: 768px) {
  .publisher-auto-draft {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 2fr) auto;
    align-items: center;
    column-gap: 1rem;
  }

  .publisher-auto-draft .form-label,
  .publisher-auto-draft .form-check {
    margin: 0;
  }
}
</style>
