import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import type { LeagueDraftViewModel, PublisherGameViewModel } from '@/api/clients';
import PublisherGameAcquiredMessage from '@/components/league/gameTables/publisherGameAcquiredMessage.vue';

const winter = { draftID: 'winter', name: 'Winter Draft' } as LeagueDraftViewModel;
const summer = { draftID: 'summer', name: 'Summer Draft' } as LeagueDraftViewModel;

function message(game: Partial<PublisherGameViewModel>, drafts: LeagueDraftViewModel[] = [winter]): string {
  const publisherGame = { timestamp: '2026-03-05T12:00:00Z', ...game } as PublisherGameViewModel;
  return mount(PublisherGameAcquiredMessage, { props: { publisherGame, drafts } })
    .text()
    .replace(/\s+/g, ' ');
}

describe('publisherGameAcquiredMessage', () => {
  it('names the draft only when the league has more than one', () => {
    expect(message({ overallPickNumber: 3, draftID: 'winter' })).toBe('Drafted 3rd on March 05, 2026');
    expect(message({ overallPickNumber: 3, draftID: 'summer' }, [winter, summer])).toBe('Drafted 3rd in Summer Draft on March 05, 2026');
    expect(message({ overallPickNumber: 3 }, [winter, summer])).toBe('Drafted 3rd on March 05, 2026');
  });

  it('gives the bid, even one of $0', () => {
    expect(message({ bidAmount: 12 })).toBe('Picked up for $12 on March 05, 2026');
    expect(message({ bidAmount: 0 })).toBe('Picked up for $0 on March 05, 2026');
  });

  it('covers trades and games added by the manager', () => {
    expect(message({ acquiredInTradeID: 'trade' })).toBe('Acquired in a trade on March 05, 2026');
    expect(message({})).toBe('Acquired on March 05, 2026');
  });
});
