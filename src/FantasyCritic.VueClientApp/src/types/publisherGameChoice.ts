import type { PublisherGameViewModel, PublisherViewModel } from '@/api/clients';

// A game on someone's roster, as publisherGameSelects chooses it: the publisher, then one of its games.
export interface PublisherGameChoice {
  publisher: PublisherViewModel | null;
  game: PublisherGameViewModel | null;
}
