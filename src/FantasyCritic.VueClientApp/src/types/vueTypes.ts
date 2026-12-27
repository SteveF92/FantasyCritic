import type { LeagueSlotRequest, RoyalePublisherGameViewModel, RoyalePublisherStatisticsViewModel } from '@/api/clients';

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

// A slot to show, whether it was loaded from the server or is still being edited.
export interface DisplayedLeagueSlot extends LeagueSlotRequest {
  counterPick: boolean;
}
