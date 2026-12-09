<template>
  <responsiveModal id="gameQueueForm" ref="modal" v-slot="{ isFullScreen }" size="xl" :title="addingGames ? 'Add Game to Watchlist' : 'My Watchlist'" no-footer :on-back="onBack" @show="initialize">
    <div v-show="!addingGames">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <div v-if="queuedGames.length === 0" class="alert alert-info">Your watchlist is currently empty.</div>
      <b-button :id="addButtonID" variant="primary" class="mb-3" :disabled="settingRankings" @click="startAddingGames">Add a game to your Watchlist</b-button>

      <template v-if="queuedGames.length > 0">
        <div v-if="queuedGames.length > 1" class="d-flex align-items-center gap-2 mb-2">
          <p v-if="settingRankings" class="drag-hint">
            <font-awesome-icon icon="bars" />
            Drag and drop to change order.
          </p>
          <b-form-checkbox v-model="settingRankings" class="ms-auto text-nowrap">Change Rankings</b-form-checkbox>
        </div>

        <div class="table-responsive">
          <table class="table table-bordered card-table">
            <thead>
              <tr class="bg-primary">
                <th scope="col">Game</th>
                <th scope="col">Rank</th>
                <th scope="col">Release Date</th>
                <th scope="col" class="extra-column">Hype Factor</th>
                <th scope="col" class="extra-column">Notes</th>
                <th scope="col">Status</th>
                <th v-if="!settingRankings" scope="col">Action</th>
              </tr>
            </thead>
            <VueDraggable v-model="gamesInOrder" tag="tbody" handle=".handle" :disabled="!settingRankings">
              <tr v-for="(queuedGame, index) in gamesInOrder" :key="queuedGame.masterGame.masterGameID">
                <td class="card-table-title">
                  <div class="d-flex align-items-center gap-2">
                    <font-awesome-icon v-if="settingRankings" icon="bars" size="lg" class="handle" />
                    <masterGamePopover :master-game="queuedGame.masterGame"></masterGamePopover>
                  </div>
                </td>
                <td data-label="Rank">{{ index + 1 }}</td>
                <td data-label="Release Date" :class="detailClass">
                  {{ queuedGame.masterGame.estimatedReleaseDate }}
                  <template v-if="queuedGame.masterGame.isReleased">(Released)</template>
                </td>
                <td data-label="Hype Factor" class="extra-column" :class="detailClass">{{ formatScore(queuedGame.masterGame.dateAdjustedHypeFactor, 1) }}</td>
                <td data-label="Notes" class="extra-column notes-cell" :class="[detailClass, { 'has-notes': queuedGame.notes }]">
                  <span v-if="queuedGame.notes" class="notes-text">{{ queuedGame.notes }}</span>
                  <em v-else>No notes</em>
                </td>
                <td data-label="Status" :class="detailClass">
                  <statusBadge :possible-master-game="queuedGame"></statusBadge>
                </td>
                <td v-if="!settingRankings">
                  <div class="button-row">
                    <b-button :variant="queuedGame.notes ? 'info' : 'secondary'" size="sm" class="position-relative" :disabled="submit.isBusy" @click="startEditingNotes(queuedGame)">
                      Edit Notes
                      <span class="visually-hidden">{{ queuedGame.masterGame.gameName }}</span>
                    </b-button>
                    <b-button variant="danger" size="sm" class="position-relative" :disabled="submit.isBusy" @click="removeQueuedGame(queuedGame)">
                      Remove
                      <span class="visually-hidden">{{ queuedGame.masterGame.gameName }}</span>
                    </b-button>
                  </div>
                </td>
              </tr>
            </VueDraggable>
          </table>
        </div>

        <b-button v-if="settingRankings" variant="primary" class="w-100" :disabled="submit.isBusy" @click="setQueueRankings">Set Rankings</b-button>
      </template>
    </div>

    <section v-show="addingGames" ref="addGames" tabindex="-1" aria-label="Add Game to Watchlist" class="add-games">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToWatchlist">Go Back</b-button>

      <div ref="addErrors">
        <b-alert v-if="add.errorInfo" variant="danger" :model-value="true">{{ add.errorInfo }}</b-alert>
        <b-alert v-if="queueResult" variant="danger" :model-value="true">
          <p class="fs-5 mb-2">Error!</p>
          <ul class="mb-0">
            <li v-for="error in queueResult.errors" :key="error">{{ error }}</li>
          </ul>
        </b-alert>
      </div>

      <leagueGameSearch ref="gameSearch" other-watchlists :watched-game-ids="watchedGameIDs" @search="clearAddErrors" @select="addGameToQueue"></leagueGameSearch>
    </section>

    <b-modal
      id="editWatchlistNotesModal"
      v-model="editingNotes"
      :title="`Notes: ${gameToEditNotes?.masterGame.gameName}`"
      ok-title="Save Notes"
      :ok-disabled="saveNotesRequest.isBusy"
      @ok.prevent="saveNotes">
      <label for="watchlist-notes" class="visually-hidden">Notes</label>
      <b-form-textarea id="watchlist-notes" v-model="notesInEdit" rows="8" :maxlength="maximumNotesLength" aria-describedby="watchlist-notes-length"></b-form-textarea>
      <div id="watchlist-notes-length" class="mt-1 text-end small">{{ notesInEdit.length }} / {{ maximumNotesLength }}</div>
      <b-alert v-if="saveNotesRequest.errorInfo" variant="danger" :model-value="true" class="mt-3 mb-0">{{ saveNotesRequest.errorInfo }}</b-alert>
    </b-modal>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import { VueDraggable } from 'vue-draggable-plus';

import {
  leagueClient,
  type AddGameToQueueRequest,
  type MasterGameYearViewModel,
  type QueuedGameDeleteRequest,
  type QueuedGameViewModel,
  type QueueRankingRequest,
  type QueueResultViewModel,
  type SetQueuedGameNotesRequest
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatScore } from '@/utilities/formatters';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import LeagueGameSearch from '@/components/league/leagueGameSearch.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import StatusBadge from '@/components/shared/statusBadge.vue';
import type { ModalBackHandler } from '@/composables/useModalBack';
import { useRequest } from '@/composables/useRequest';

interface GameQueueFormData {
  addingGames: boolean;
  queueResult: QueueResultViewModel | null;
  settingRankings: boolean;
  desiredRankings: QueuedGameViewModel[];
  editingNotes: boolean;
  gameToEditNotes: QueuedGameViewModel | null;
  notesInEdit: string;
}

export default defineComponent({
  setup() {
    // submit is for the list's changes: the rankings and removing.
    return { addButtonID: 'add-to-watchlist-button', maximumNotesLength: 1000, submit: useRequest(), add: useRequest(), saveNotesRequest: useRequest() };
  },
  components: {
    LeagueGameSearch,
    MasterGamePopover,
    ResponsiveModal,
    StatusBadge,
    VueDraggable
  },
  data(): GameQueueFormData {
    return {
      addingGames: false,
      queueResult: null,
      settingRankings: false,
      desiredRankings: [],
      editingNotes: false,
      gameToEditNotes: null,
      notesInEdit: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher', 'queuedGames']),
    gamesInOrder: {
      get(): QueuedGameViewModel[] {
        return this.settingRankings ? this.desiredRankings : this.queuedGames;
      },
      set(games: QueuedGameViewModel[]) {
        this.desiredRankings = games;
      }
    },
    // Left out of the cards on a phone while they're put in order, so they're short enough to drag.
    detailClass(): string | undefined {
      return this.settingRankings ? 'ranking-detail' : undefined;
    },
    watchedGameIDs(): string[] {
      return this.queuedGames.map((x) => x.masterGame.masterGameID);
    },
    // What Back does on a phone, besides closing the modal.
    onBack(): ModalBackHandler | null {
      if (this.editingNotes) {
        return this.closeNotes;
      }
      return this.addingGames ? this.backToWatchlist : null;
    }
  },
  watch: {
    settingRankings() {
      this.desiredRankings = [...this.queuedGames];
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatScore,
    initialize(): void {
      this.submit.reset();
      this.addingGames = false;
      this.settingRankings = false;
    },
    async startAddingGames(): Promise<void> {
      await this.getModal().slideForward(() => {
        this.addingGames = true;
        this.getGameSearch().start();
      });
      (this.$refs.addGames as HTMLElement).focus();
    },
    async backToWatchlist(): Promise<void> {
      await this.getModal().slideBack(() => {
        this.addingGames = false;
      });
      document.getElementById(this.addButtonID)?.focus();
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    getGameSearch(): InstanceType<typeof LeagueGameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof LeagueGameSearch>;
    },
    async addGameToQueue(game: MasterGameYearViewModel): Promise<void> {
      if (this.add.isBusy) {
        return;
      }

      const request: AddGameToQueueRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        masterGameID: game.masterGameID
      };

      this.queueResult = null;
      const result = await this.add.makeRequest(() => leagueClient.addGameToQueue(request), 'Failed to queue game.');
      if (result.ok && result.value.success) {
        //Stay on the search, the user may want to add more games.
        await this.notifyAction(`${game.gameName} added to watchlist.`);
        // Its Select button is gone, and the focus with it.
        this.getGameSearch().focusGame(game.masterGameID);
        return;
      }

      if (result.ok) {
        this.queueResult = result.value;
      }
      // The button may be well below them.
      await this.$nextTick();
      (this.$refs.addErrors as HTMLElement).scrollIntoView({ block: 'nearest' });
    },
    clearAddErrors(): void {
      this.queueResult = null;
      // Not while a game is being added: a reset would ignore that it was.
      if (!this.add.isBusy) {
        this.add.reset();
      }
    },
    async setQueueRankings(): Promise<void> {
      const request: QueueRankingRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        queueRanks: this.desiredRankings.map((x) => x.masterGame.masterGameID)
      };

      const result = await this.submit.makeRequest(() => leagueClient.setQueueRankings(request), 'Failed to change rankings.');
      if (result.ok) {
        await this.notifyAction('Watchlist reordered.');
        this.settingRankings = false;
      }
    },
    startEditingNotes(queuedGame: QueuedGameViewModel): void {
      this.saveNotesRequest.reset();
      this.gameToEditNotes = queuedGame;
      this.notesInEdit = queuedGame.notes ?? '';
      this.editingNotes = true;
    },
    closeNotes(): void {
      this.editingNotes = false;
    },
    // Closes only once they're saved, so that a failure doesn't lose them.
    async saveNotes(): Promise<void> {
      const game = this.gameToEditNotes;
      if (!game) {
        return;
      }

      const request: SetQueuedGameNotesRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        masterGameID: game.masterGame.masterGameID,
        notes: this.notesInEdit
      };

      const result = await this.saveNotesRequest.makeRequest(() => leagueClient.setQueuedGameNotes(request), 'Failed to edit notes.');
      if (result.ok) {
        this.closeNotes();
        await this.notifyAction('Watchlist notes saved.');
      }
    },
    async removeQueuedGame(game: QueuedGameViewModel): Promise<void> {
      const request: QueuedGameDeleteRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        masterGameID: game.masterGame.masterGameID
      };

      const result = await this.submit.makeRequest(() => leagueClient.deleteQueuedGame(request), 'Failed to remove game from watchlist.');
      if (result.ok) {
        await this.notifyAction(`${game.masterGame.gameName} removed from watchlist.`);
      }
    }
  }
});
</script>

<style scoped>
.handle {
  flex-shrink: 0;
  margin-right: 0;
  cursor: grab;
  touch-action: none;
}

.notes-text {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  overflow-wrap: anywhere;
}

@media (min-width: 992px) {
  .notes-cell {
    min-width: 10rem;
    max-width: 16rem;
  }
}

/* There's no room for these between a phone's cards and a large window. The Edit Notes button's color still says which
   games have notes. */
@media (min-width: 768px) and (max-width: 991.98px) {
  .extra-column {
    display: none;
  }
}

@media (max-width: 767.98px) {
  .card-table > tbody > tr > .ranking-detail {
    display: none;
  }

  /* Under its label rather than beside it, to read as text. */
  .card-table > tbody > tr > .has-notes:not(.ranking-detail) {
    flex-direction: column;
    align-items: flex-start;
    gap: 0.25rem;
    text-align: left;
  }

  .notes-text {
    -webkit-line-clamp: 4;
  }
}

.add-games:focus {
  outline: none;
}
</style>
