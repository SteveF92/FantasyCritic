import { defineStore } from 'pinia';

import { isNoAnswer, leagueClient, LeagueYearViewModel, PublisherGameViewModel, PublisherSlotViewModel, PublisherViewModel, ReorderPublisherGamesRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { getApiErrorMessage } from '@/utilities/apiError';
import { deepClone } from '@/utilities/deepClone';
import { isOpen, slotHasRequirements } from '@/utilities/leagueSlots';

interface PublisherStoreState {
  requestedPublisherID: string | null;
  publisher: PublisherViewModel | null;
  leagueYear: LeagueYearViewModel | null;
  cleanGameSlots: PublisherSlotViewModel[] | null;
  editableGameSlots: PublisherSlotViewModel[] | null;
  desiredPositions: Record<string, string | null>;
  moveMode: boolean;
  heldSlot: PublisherSlotViewModel | null;
  moveGameError: string;
  sortOrderMode: boolean;
  coverArtMode: boolean;
  includeRemovedInSorted: boolean;
  errorInfo: string;
}

export const usePublisherStore = defineStore('publisher', {
  state: (): PublisherStoreState => ({
    requestedPublisherID: null,
    publisher: null,
    leagueYear: null,
    cleanGameSlots: null,
    editableGameSlots: null,
    desiredPositions: {},
    moveMode: false,
    heldSlot: null,
    moveGameError: '',
    sortOrderMode: false,
    coverArtMode: false,
    includeRemovedInSorted: false,
    errorInfo: ''
  }),
  getters: {
    gameSlots: (state) => state.editableGameSlots,
    userIsPublisher(state) {
      const authStore = useAuthStore();
      return !!authStore.userInfo && state.publisher?.userID === authStore.userInfo.userID;
    },
    // Regular counter pick slots are all the same, so there is nothing to gain by moving between them.
    counterPicksCanMove: (state): boolean =>
      state.editableGameSlots?.some(({ leagueSlot }) => leagueSlot.counterPick && (leagueSlot.usesCustomScores || slotHasRequirements(leagueSlot.requirements))) ?? false,
    // The server refuses to put a game in a slot that isn't open, unless that is where the game was before any moves.
    // That goes for both games when two of them swap.
    heldGameCanMoveTo(state) {
      const canHold = (slot: PublisherSlotViewModel, game: PublisherGameViewModel | undefined): boolean => {
        const savedSlot = state.cleanGameSlots?.find((x) => x.publisherGame && x.publisherGame.publisherGameID === game?.publisherGameID);
        return !game || savedSlot?.leagueSlot.leagueSlotID === slot.leagueSlot.leagueSlotID || isOpen(slot.leagueSlot, state.leagueYear?.drafts ?? []);
      };
      return (slot: PublisherSlotViewModel): boolean => {
        const heldSlot = state.heldSlot;
        if (!heldSlot || heldSlot.leagueSlot.counterPick !== slot.leagueSlot.counterPick) {
          return false;
        }
        // Putting the game back where it was picked up is always fine.
        return heldSlot.leagueSlot.leagueSlotID === slot.leagueSlot.leagueSlotID || (canHold(slot, heldSlot.publisherGame) && canHold(heldSlot, slot.publisherGame));
      };
    },
    hasFormerGames: (state) => (state.publisher?.formerGames.length ?? 0) > 0
  },
  actions: {
    async initializePublisherPage(publisherID: string) {
      this.clearPublisherStoreData();
      this.requestedPublisherID = publisherID;
      try {
        const leagueYear = await leagueClient.getLeagueYearForPublisher(publisherID);
        if (this.requestedPublisherID !== publisherID) {
          return;
        }

        const publisher = leagueYear.publishers.find((x) => x.publisherID === publisherID);
        if (!publisher) {
          this.errorInfo = `Publisher ${publisherID} not found`;
          return;
        }

        this._initializeInternal(publisher, leagueYear);
        this._setDesiredPositions();
      } catch (error) {
        if (this.requestedPublisherID !== publisherID) {
          return;
        }

        this.errorInfo = getApiErrorMessage(error, 'Failed to load publisher.');
      }
    },
    moveGame(moveIntoSlot: PublisherSlotViewModel) {
      this._moveGameInternal(moveIntoSlot);
      this._setDesiredPositions();
    },
    async confirmPositions() {
      if (!this.publisher) {
        throw Error('Publisher is not defined.');
      }

      const request: ReorderPublisherGamesRequest = {
        publisherID: this.publisher.publisherID,
        slotStates: Object.entries(this.desiredPositions).map(([leagueSlotID, publisherGameID]) => ({ leagueSlotID, publisherGameID: publisherGameID ?? undefined }))
      };

      // False once the user has gone to another publisher.
      const isCurrent = () => this.publisher?.publisherID === request.publisherID;

      this.moveGameError = '';
      try {
        await leagueClient.reorderPublisherGames(request);
      } catch (error) {
        if (isCurrent() && isNoAnswer(error)) {
          // Keeps the positions, to try again.
          this.moveGameError = getApiErrorMessage(error);
          return;
        }

        if (isCurrent()) {
          this.cancelMoveMode();
          this.moveGameError = getApiErrorMessage(error);
        }
      }

      if (!isCurrent()) {
        return;
      }

      this._completeMoveMode();

      try {
        const leagueYear = await leagueClient.getLeagueYearForPublisher(request.publisherID);
        const publisher = leagueYear.publishers.find((x) => x.publisherID === request.publisherID);
        if (!publisher) {
          throw new Error(`Publisher ${request.publisherID} not found`);
        }

        if (isCurrent()) {
          this._initializeInternal(publisher, leagueYear);
          this._setDesiredPositions();
        }
      } catch (error) {
        if (isCurrent()) {
          this.moveGameError = getApiErrorMessage(error, 'Something went wrong when reloading this publisher.');
        }
      }
    },
    clearPublisherStoreData() {
      this.requestedPublisherID = null;
      this.publisher = null;
      this.leagueYear = null;
      this.moveMode = false;
      this.desiredPositions = {};
      this.heldSlot = null;
      this.editableGameSlots = [];
      this.moveGameError = '';
      this.errorInfo = '';
    },
    enterMoveMode() {
      this.moveMode = true;
      // Cancelling empties them, and the server needs every slot's even if nothing is moved.
      this._setDesiredPositions();
    },
    cancelMoveMode() {
      this.moveMode = false;
      this.desiredPositions = {};
      this.heldSlot = null;
      this.editableGameSlots = deepClone(this.cleanGameSlots);
    },
    holdGame(holdSlot: PublisherSlotViewModel) {
      this.heldSlot = holdSlot;
    },
    setSortOrderMode(sortOrderMode: boolean) {
      this.sortOrderMode = sortOrderMode;
    },
    setCoverArtMode(coverArtMode: boolean) {
      this.coverArtMode = coverArtMode;
    },
    setIncludeRemovedInSorted(includeRemovedInSorted: boolean) {
      this.includeRemovedInSorted = includeRemovedInSorted;
    },
    _initializeInternal(publisher: PublisherViewModel, leagueYear: LeagueYearViewModel) {
      this.publisher = publisher;
      this.leagueYear = leagueYear;
      this.cleanGameSlots = deepClone(publisher.gameSlots);
      this.editableGameSlots = deepClone(publisher.gameSlots);
    },
    _completeMoveMode() {
      this.moveMode = false;
      this.desiredPositions = {};
      this.heldSlot = null;
    },
    _moveGameInternal(moveIntoSlot: PublisherSlotViewModel) {
      if (!this.heldSlot) {
        throw new Error('No held game');
      }

      const tempSlot = deepClone(moveIntoSlot);
      moveIntoSlot.publisherGame = deepClone(this.heldSlot.publisherGame);
      this.heldSlot.publisherGame = deepClone(tempSlot.publisherGame);
      this.heldSlot = null;
    },
    _setDesiredPositions() {
      if (!this.editableGameSlots) {
        throw new Error('No games to set positions for.');
      }

      this.desiredPositions = {};
      for (const slot of this.editableGameSlots) {
        if (!slot.leagueSlot) {
          throw new Error('Invalid slot selected');
        }

        if (slot.publisherGame) {
          this.desiredPositions[slot.leagueSlot.leagueSlotID] = slot.publisherGame.publisherGameID;
        } else {
          this.desiredPositions[slot.leagueSlot.leagueSlotID] = null;
        }
      }
    }
  }
});
