import type { LeagueDraftViewModel, LeagueSlotRequest, RoyalePublisherGameViewModel, RoyalePublisherStatisticsViewModel } from '@/api/clients';

export interface PopoverContent {
  title: string;
  body: string;
}

export interface RoyaleGamePurchase {
  gameName: string;
  purchaseCost: number;
}

export interface RoyalePublisherGraphSeries {
  publisherID: string;
  publisherName: string;
  statistics: RoyalePublisherStatisticsViewModel[];
  publisherGames: RoyalePublisherGameViewModel[];
}

// What a slot tied to a draft needs to know about it.
export type SlotDraft = Pick<LeagueDraftViewModel, 'draftID' | 'name' | 'scheduledDate' | 'playStarted' | 'draftNumber' | 'draftStartedTimestamp'>;

// A slot to show, whether it was loaded from the server or is still being edited.
export interface DisplayedLeagueSlot extends LeagueSlotRequest {
  counterPick: boolean;
}

// The kinds of option in a slot's form, one of which is open at a time.
export type SlotOptionGroupName = 'Appearance' | 'Tags' | 'Draft' | 'FillDates' | 'ReleaseDates' | 'CustomScores';

// What is copied from one slot to others.
export type CopiedOptions = SlotOptionGroupName | 'All';
