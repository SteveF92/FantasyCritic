import { defineStore } from 'pinia';

import { conferenceClient, type ConferenceViewModel, type ConferenceYearViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { makeToast } from '@/utilities/toast';

export interface ConferencePageParams {
  conferenceID: string;
  year: number;
  inviteCode?: string;
}

interface ConferenceStoreState {
  hasError: boolean;
  conferenceYear: ConferenceYearViewModel | null;
  conferenceInviteCode?: string;
}

// Changing years quickly can have one year's request finish after the next one's. Not reactive: nothing renders from it.
let latestConferenceYearRequest = 0;

export const useConferenceStore = defineStore('conference', {
  state: (): ConferenceStoreState => ({ hasError: false, conferenceYear: null, conferenceInviteCode: undefined }),
  getters: {
    requiredConferenceYear(state): ConferenceYearViewModel {
      if (!state.conferenceYear) {
        throw new Error('conferenceYear is not loaded. This component should only render under the conference page v-if.');
      }
      return state.conferenceYear;
    },
    requiredConference(state): ConferenceViewModel {
      if (!state.conferenceYear) {
        throw new Error('conferenceYear is not loaded. This component should only render under the conference page v-if.');
      }
      return state.conferenceYear.conference;
    },
    conference: (state): ConferenceViewModel | undefined => state.conferenceYear?.conference,
    isConferenceManager: (state): boolean => state.conferenceYear?.conference.isManager ?? false,
    playStarted: (state): boolean => state.conferenceYear?.leagueYears.some((x) => x.draftFinished) ?? false,
    // A year open for play that the conference hasn't started.
    canStartNewYear(state): boolean {
      const years = state.conferenceYear?.conference.years ?? [];
      return useInterLeagueStore().supportedYears.some((x) => x.openForCreation && !years.includes(x.year));
    }
  },
  actions: {
    async initializeConferencePage(conferencePageParams: ConferencePageParams): Promise<void> {
      this.hasError = false;
      this.conferenceYear = null;
      this.conferenceInviteCode = conferencePageParams.inviteCode;
      await this._fetchConferenceYear(conferencePageParams);
    },
    async refreshConferenceYear(): Promise<void> {
      if (!this.conferenceYear) {
        return;
      }
      await this._fetchConferenceYear({
        conferenceID: this.conferenceYear.conference.conferenceID,
        year: this.conferenceYear.year
      });
    },
    async notifyAction(message: string): Promise<void> {
      await this.refreshConferenceYear();
      if (message) {
        makeToast(message);
      }
    },
    async _fetchConferenceYear(conferencePageParams: ConferencePageParams): Promise<void> {
      const requestID = ++latestConferenceYearRequest;
      const isLatest = () => requestID === latestConferenceYearRequest;

      try {
        const conferenceYear = await conferenceClient.getConferenceYear(conferencePageParams.conferenceID, conferencePageParams.year);
        if (isLatest()) {
          this.hasError = false;
          this.conferenceYear = conferenceYear;
          document.title = conferenceYear.conference.conferenceName + ' - Fantasy Critic';
        }
      } catch {
        if (isLatest()) {
          this.hasError = true;
        }
      }
    }
  }
});
