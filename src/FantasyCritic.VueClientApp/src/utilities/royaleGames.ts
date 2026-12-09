import type { RoyalePublisherGameDetailsViewModel, RoyalePublisherGameViewModel } from '@/api/clients';

export type OwnRoyalePublisherGame = RoyalePublisherGameViewModel & {
  details: RoyalePublisherGameDetailsViewModel;
};

export function asOwnRoyalePublisherGame(game: RoyalePublisherGameViewModel): OwnRoyalePublisherGame {
  const { details } = game;
  if (!details) {
    throw new Error('Expected one of your own Royale games, with its details.');
  }
  return { ...game, details };
}
