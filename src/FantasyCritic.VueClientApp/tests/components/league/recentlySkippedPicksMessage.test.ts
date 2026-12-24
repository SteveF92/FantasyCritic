import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import type { SkippedPickViewModel } from '@/api/clients';
import RecentlySkippedPicksMessage from '@/components/league/recentlySkippedPicksMessage.vue';

function skip(publisherName: string, isManualSkip = false): SkippedPickViewModel {
  return { publisherName, roundNumber: 1, counterPick: false, isManualSkip };
}

function message(skippedPicks: SkippedPickViewModel[]): string {
  return mount(RecentlySkippedPicksMessage, { props: { skippedPicks } })
    .text()
    .replace(/\s+/g, ' ');
}

describe('recentlySkippedPicksMessage', () => {
  it('says how many times one player was auto-skipped', () => {
    expect(message([skip('Ann')])).toBe("Ann's pick was auto-skipped because they have no open slots.");
    expect(message([skip('Ann'), skip('Ann')])).toBe("Ann's pick was auto-skipped twice because they have no open slots.");
    expect(message([skip('Ann'), skip('Ann'), skip('Ann')])).toBe("Ann's pick was auto-skipped 3 times because they have no open slots.");
  });

  it('says when the league manager skipped a player', () => {
    expect(message([skip('Ann'), skip('Ann', true)])).toBe("Ann's pick was skipped by the league manager.");
  });

  it('names each skipped player once', () => {
    expect(message([skip('Ann'), skip('Bob'), skip('Ann')])).toBe('The following players had their draft picks skipped: Ann, Bob. See the History page for more information.');
  });
});
