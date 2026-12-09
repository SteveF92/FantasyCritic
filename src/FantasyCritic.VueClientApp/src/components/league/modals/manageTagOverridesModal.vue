<template>
  <responsiveModal
    id="manage-tag-overrides-modal"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Manage Tag Overrides"
    no-footer
    :on-back="chosenGame ? backToOverrides : null"
    @show="initialize">
    <div v-show="!chosenGame" ref="overrides" tabindex="-1" class="step">
      <p>This option will allow you to override the tags of a game to whatever you want, if you disagree with how the site has classified something.</p>

      <b-alert v-if="resetRequest.errorInfo" variant="danger" :model-value="true">{{ resetRequest.errorInfo }}</b-alert>
      <table v-if="requiredLeagueYear.tagOverrides.length > 0" class="table table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col">Game</th>
            <th scope="col">Tags</th>
            <th scope="col">Reset?</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="tagOverride in requiredLeagueYear.tagOverrides" :key="tagOverride.masterGame.masterGameID">
            <td>
              <masterGamePopover :master-game="tagOverride.masterGame"></masterGamePopover>
            </td>
            <td>
              <div class="d-flex flex-wrap gap-1">
                <masterGameTagBadge v-for="tag in tagOverride.tags" :key="tag" :tag-name="tag"></masterGameTagBadge>
              </div>
            </td>
            <td>
              <b-button variant="danger" size="sm" class="position-relative" :disabled="resetRequest.isBusy" @click="resetTags(tagOverride)">
                Reset
                <span class="visually-hidden">{{ tagOverride.masterGame.gameName }}</span>
              </b-button>
            </td>
          </tr>
        </tbody>
      </table>

      <masterGameNameSearch ref="gameSearch" @select="chooseGame"></masterGameNameSearch>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="step">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToOverrides">Go Back</b-button>
      <masterGameSummary :master-game="chosenGame"></masterGameSummary>

      <form class="mt-3" @submit.prevent="setTags">
        <div class="mb-3">
          <label for="override-tags" class="form-label">Tags</label>
          <masterGameTagSelector id="override-tags" v-model="chosenTags"></masterGameTagSelector>
        </div>
        <b-button type="submit" variant="primary" class="w-100" :disabled="!canSetTags">Set Tags</b-button>
      </form>
      <div ref="errors">
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      </div>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type MasterGameTagViewModel, type MasterGameYearViewModel, type TagOverrideRequest, type TagOverrideViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGameNameSearch from '@/components/league/masterGameNameSearch.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { useRequest } from '@/composables/useRequest';

interface ManageTagOverridesModalData {
  chosenGame: MasterGameYearViewModel | null;
  chosenTags: MasterGameTagViewModel[];
}

export default defineComponent({
  setup() {
    return { submit: useRequest(), resetRequest: useRequest() };
  },
  components: {
    MasterGameNameSearch,
    MasterGamePopover,
    MasterGameSummary,
    MasterGameTagBadge,
    MasterGameTagSelector,
    ResponsiveModal
  },
  data(): ManageTagOverridesModalData {
    return {
      chosenGame: null,
      chosenTags: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    // With no tags, the server takes the override away instead.
    canSetTags(): boolean {
      return this.chosenTags.length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.chosenGame = null;
      this.submit.reset();
      this.resetRequest.reset();
      this.getGameSearch().start();
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.submit.reset();
        this.resetRequest.reset();
        this.chosenTags = [];
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToOverrides(): Promise<void> {
      const game = this.chosenGame;
      if (!game) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.chosenGame = null;
      });
      this.getGameSearch().focusGame(game.masterGameID);
    },
    getGameSearch(): InstanceType<typeof MasterGameNameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof MasterGameNameSearch>;
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async resetTags(tagOverride: TagOverrideViewModel): Promise<void> {
      const request: TagOverrideRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: tagOverride.masterGame.masterGameID,
        tags: []
      };

      const result = await this.resetRequest.makeRequest(() => leagueManagerClient.setGameTagOverride(request), 'Something went wrong when resetting the tags.');
      if (result.ok) {
        await this.notifyAction(`${tagOverride.masterGame.gameName} had its tags reset.`);
      }
    },
    async setTags(): Promise<void> {
      const game = this.chosenGame;
      if (!game || !this.canSetTags) {
        return;
      }

      const request: TagOverrideRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: game.masterGameID,
        tags: this.chosenTags.map((x) => x.name)
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameTagOverride(request), 'Something went wrong when setting the tags.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      // Back to the overrides, where the new one will be.
      await this.getModal().slideBack(this.initialize);
      const overrides = this.$refs.overrides as HTMLElement | undefined;
      overrides?.focus();
      overrides?.scrollIntoView();
      await this.notifyAction(`${game.gameName} had its tags overridden.`);
    }
  }
});
</script>

<style scoped>
.step:focus {
  outline: none;
}
</style>
