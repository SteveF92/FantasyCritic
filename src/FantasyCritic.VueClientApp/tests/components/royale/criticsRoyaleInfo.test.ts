import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';

import CriticsRoyaleInfo from '@/components/royale/criticsRoyaleInfo.vue';

// The boost for each dollar, as in the server's RoyalePublisherGame, and the most for one game, as in its RoyaleService.
describe('the advertising budget section', () => {
  it.each([
    [2022, 3, '5%', '$10'],
    [2025, 4, '5%', '$10'],
    [2026, 1, '10%', '$10'],
    [2026, 2, '10%', '$10'],
    [2026, 3, '5%', '$10'],
    [2026, 4, '5%', '$10'],
    [2027, 1, '10%', '$5'],
    [2028, 1, '10%', '$5']
  ])('has the rules of %i Q%i', (year, quarter, boost, limit) => {
    const sections = mount(CriticsRoyaleInfo, { props: { year, quarter }, global: { stubs: { MasterGameTagBadge: { template: '<span></span>' } } } })
      .findAll('section')
      .filter((section) => section.find('h2').text().includes('advertising budget'));
    expect(sections).toHaveLength(1);
    const text = sections[0].text().replace(/\s+/g, ' ');
    expect(text).toContain(`increase its points received by ${boost}`);
    expect(text).toContain(`You can assign up to ${limit} in budget`);
  });
});
