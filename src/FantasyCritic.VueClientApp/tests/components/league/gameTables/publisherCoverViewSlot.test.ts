import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { PublisherSlotViewModel } from '@/api/clients';
import PublisherCoverViewSlot from '@/components/league/gameTables/publisherCoverViewSlot.vue';
import { slotRequest } from '../../../slotRequest';

describe('publisherCoverViewSlot', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
  });

  it.each([
    { kind: 'a real score is N/A', custom: true, game: { criticScore: 88 }, shown: 'Score: N/A' },
    { kind: 'points from the league show', custom: true, game: { criticScore: 88, fantasyPoints: 12.345 }, shown: 'Points: 12.35' },
    { kind: 'a 0 from the league shows', custom: true, game: { fantasyPoints: 0 }, shown: 'Points: 0' },
    { kind: 'a score from the manager shows', custom: true, game: { criticScore: 90, manualCriticScore: true, fantasyPoints: 20 }, shown: 'Score: 90' },
    { kind: 'a usual slot shows the real score', custom: false, game: { criticScore: 88, fantasyPoints: 18 }, shown: 'Score: 88' }
  ])('$kind (custom scores: $custom)', ({ custom, game, shown }) => {
    const publisherGame = { gameName: 'Game', willRelease: true, estimatedReleaseDate: 'TBA', ...game };
    const gameSlot = { leagueSlot: { ...slotRequest({ usesCustomScores: custom }), counterPick: false }, publisherGame } as unknown as PublisherSlotViewModel;
    const wrapper = mount(PublisherCoverViewSlot, { props: { gameSlot }, global: { stubs: { SlotTypeBadge: true } } });
    expect(wrapper.findAll('.bottom-text-area > div').at(-1)!.text()).toBe(shown);
  });
});
