import type { LeagueYearSettingsResponse, PublisherViewModel, SupportedYearViewModel } from '@/api/clients';
import type { SlotDraft } from '@/types/vueTypes';

// What the game tables read from a league year. A LeagueYearViewModel is one; a page with no league yet builds one.
export interface GameTableLeagueYear {
  supportedYear: Pick<SupportedYearViewModel, 'year' | 'finished'>;
  settings: Pick<LeagueYearSettingsResponse, 'counterPickDeadline' | 'hasSpecialSlots' | 'willReleaseDroppableGames' | 'willNotReleaseDroppableGames' | 'unrestrictedReleaseStatusDroppableGames'>;
  drafts: SlotDraft[];
  publishers: PublisherViewModel[];
}
