<template>
  <b-modal id="manager-draft-counter-pick-form" ref="managerDraftCounterPickFormRef" title="Select Counter Pick" no-footer @show="initialize">
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div v-if="nextPublisherUp">
      <div class="mb-3">
        <label for="nextPublisherUp" class="form-label">Select the next counter pick for publisher:</label>
        <label class="form-label">
          <strong>{{ nextPublisherUp.publisherName }} (Display Name: {{ nextPublisherUp.playerName }})</strong>
        </label>
      </div>
      <form class="form-horizontal" @submit.prevent="selectCounterPick">
        <div class="mb-3">
          <label for="selectedCounterPick" class="form-label">Game</label>
          <b-form-select id="selectedCounterPick" v-model="selectedCounterPick" @update:model-value="newGameSelected">
            <option v-for="publisherGame in possibleCounterPicks" :key="publisherGame.publisherGameID" :value="publisherGame">
              {{ publisherGame.gameName }}
            </option>
          </b-form-select>
        </div>

        <div v-if="draftResult && !draftResult.success" class="alert draft-error" :class="{ 'alert-danger': !draftResult.showAsWarning, 'alert-warning': draftResult.showAsWarning }">
          <h3 class="alert-heading">Error!</h3>
          <ul>
            <li v-for="error in draftResult.errors" :key="error">{{ error }}</li>
          </ul>
        </div>

        <div v-if="selectedCounterPick">
          <input type="submit" class="btn btn-primary full-width-button" value="Select Game as Counter Pick" :disabled="submit.isBusy" />
        </div>

        <div v-if="draftResult && draftResult.overridable" class="plain-check">
          <span>
            <label class="form-label" for="managerDraftCounterPickOverride">Do you want to override these warnings?</label>
            <input id="managerDraftCounterPickOverride" v-model="draftOverride" class="plain-check-input override-checkbox" type="checkbox" />
          </span>
        </div>
      </form>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueClient, leagueManagerClient, type ManagerClaimResultViewModel, type ManagerDraftGameRequest, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { makeToast } from '@/utilities/toast';
import { useRequest } from '@/composables/useRequest';

interface ManagerDraftCounterPickFormData {
  selectedCounterPick: PublisherGameViewModel | null;
  possibleCounterPicks: PublisherGameViewModel[];
  draftResult: ManagerClaimResultViewModel | null;
  draftOverride: boolean;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['nextPublisherUp'])
  },
  data(): ManagerDraftCounterPickFormData {
    return {
      selectedCounterPick: null,
      possibleCounterPicks: [],
      draftResult: null,
      draftOverride: false
    };
  },
  methods: {
    async initialize(): Promise<void> {
      this.selectedCounterPick = null;
      this.possibleCounterPicks = [];
      this.draftResult = null;
      this.draftOverride = false;
      this.submit.reset();

      const nextPublisherUp = this.nextPublisherUp;
      if (!nextPublisherUp) {
        return;
      }

      const result = await this.load.makeRequest(() => leagueClient.possibleCounterPicks(nextPublisherUp.publisherID), 'Failed to load counter picks.');
      if (!result.ok) {
        return;
      }

      this.possibleCounterPicks = result.value;
    },
    async selectCounterPick(): Promise<void> {
      const counterPick = this.selectedCounterPick;
      const publisher = this.nextPublisherUp;
      if (!counterPick || !publisher) {
        return;
      }

      const request: ManagerDraftGameRequest = {
        publisherID: publisher.publisherID,
        gameName: counterPick.gameName,
        counterPick: true,
        masterGameID: counterPick.masterGame?.masterGameID,
        managerOverride: this.draftOverride,
        allowIneligibleSlot: false
      };

      if (!this.draftOverride) {
        //If the draft override box is checked, setting draftResult to null would hide it, so let's leave it up for the duration of the request in that case.
        this.draftResult = null;
      }
      const result = await this.submit.makeRequest(() => leagueManagerClient.managerDraftGame(request), 'Something went wrong when selecting the counter pick.');
      if (!result.ok) {
        return;
      }

      if (result.value.success) {
        (this.$refs.managerDraftCounterPickFormRef as InstanceType<typeof BModal> | undefined)?.hide();
        makeToast(counterPick.gameName + ' selected as a counter pick by ' + publisher.publisherName);
        return;
      }

      this.draftResult = result.value;
    },
    newGameSelected(): void {
      this.draftResult = null;
      this.draftOverride = false;
    }
  }
});
</script>

<style scoped>
.draft-error {
  margin-top: 10px;
}
.override-checkbox {
  margin-left: 10px;
  margin-top: 8px;
}
</style>
