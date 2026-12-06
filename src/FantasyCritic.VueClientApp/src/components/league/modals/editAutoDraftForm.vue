<template>
  <responsiveModal id="edit-auto-draft-form" ref="modal" size="lg" title="Edit Auto Draft" no-footer @show="initialize">
    <form @submit.prevent="setAutoDraft">
      <div class="mb-3">
        <label for="auto-draft-mode" class="form-label">Auto Draft</label>
        <b-form-select id="auto-draft-mode" v-model="autoDraftMode" :options="autoDraftOptions" @update:model-value="onModeChange"></b-form-select>
      </div>
      <b-form-checkbox v-model="onlyDraftFromWatchlist" :disabled="autoDraftMode === 'Off'" class="mb-3">Only Auto Draft from Watchlist</b-form-checkbox>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">Set Auto Draft</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info mt-3 mb-0">
      <p>If "Auto Draft" is turned on, the site will select your games for you when it is your turn.</p>
      <p>Games will be chosen from your watchlist first, and if there are no available games on your watchlist, the available game with the highest hype factor will be chosen.</p>
      <p>For counter picks, the game with the highest counter pick % site-wide will be chosen.</p>
      <p>If you turn on the 'Standard Games Only' mode, then the site will not autodraft counter picks for you. You will need to make those selections yourself, as if auto draft was off.</p>
      <p>
        If you check 'Only Auto Draft from Watchlist', the site will only consider games on your watchlist when auto drafting. If no watchlist games are available, the auto draft will stop and you
        will need to make the pick manually.
      </p>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type SetAutoDraftRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface EditAutoDraftFormData {
  autoDraftMode: string;
  onlyDraftFromWatchlist: boolean;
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
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher'])
  },
  data(): EditAutoDraftFormData {
    return {
      autoDraftMode: '',
      onlyDraftFromWatchlist: false
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.autoDraftMode = this.requiredUserPublisher.autoDraftMode;
      this.onlyDraftFromWatchlist = this.requiredUserPublisher.onlyAutoDraftFromWatchlist;
      this.submit.reset();
    },
    onModeChange(newMode: unknown): void {
      if (newMode === 'Off') {
        this.onlyDraftFromWatchlist = false;
      }
    },
    async setAutoDraft(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const request: SetAutoDraftRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        mode: this.autoDraftMode,
        onlyDraftFromWatchlist: this.onlyDraftFromWatchlist
      };

      const result = await this.submit.makeRequest(() => leagueClient.setAutoDraft(request), 'Something went wrong when setting auto draft.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      const modeText = this.autoDraftOptions.find((option) => option.value === request.mode)?.text;
      await this.notifyAction('Auto draft set to ' + modeText);
    }
  }
});
</script>
