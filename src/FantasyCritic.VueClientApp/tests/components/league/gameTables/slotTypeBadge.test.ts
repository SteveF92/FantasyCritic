import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { BasicDataViewModel, LeagueSlotRequest, LeagueSlotRequirementsViewModel, MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import { slotRequest } from '../../../slotRequest';

const port = { name: 'Port', readableName: 'Port', shortName: 'PRT', badgeColor: '000000', description: 'About ports.', examples: [] } as unknown as MasterGameTagViewModel;
const remake = { name: 'Remake', readableName: 'Remake', shortName: 'RMKE', badgeColor: '000000', description: 'About remakes.', examples: ['Demon’s Souls'] } as unknown as MasterGameTagViewModel;
const expansion = { name: 'Expansion', readableName: 'Expansion', shortName: 'EXP', badgeColor: '000000', description: 'About expansions.', examples: [] } as unknown as MasterGameTagViewModel;

const popoverStub = { props: ['title'], template: '<div><slot name="target" /><h3>{{ title }}</h3><div class="popover-body"><slot /></div></div>' };

function mountBadge(requiredTags: string[], counterPick: boolean, settings: Partial<Omit<LeagueSlotRequest, 'requirements'>> = {}, bannedTags: string[] = [], releaseDates: Partial<LeagueSlotRequirementsViewModel> = {}) {
  const leagueSlot = { ...slotRequest(settings, { requiredTags, bannedTags, ...releaseDates }), counterPick };
  return mount(SlotTypeBadge, { props: { leagueSlot }, global: { stubs: { BPopover: popoverStub, FontAwesomeIcon: true } } });
}

const regular = { kind: 'a regular slot', requiredTags: [], counterPick: false };
const oneTag = { kind: 'a slot with one tag', requiredTags: ['Remake'], counterPick: false };
const flex = { kind: 'a flex slot', requiredTags: ['Port', 'Remake'], counterPick: false };
const counterPick = { kind: 'a counter pick', requiredTags: [], counterPick: true };

const firstDate = { mustBeReleasedAfterOrOnDate: '2027-07-01' };
const lastDate = { mustBeReleasedBeforeOrOnDate: '2027-09-30' };

function badgeText(wrapper: ReturnType<typeof mountBadge>): string {
  return wrapper.find('.badge [aria-hidden="true"]').text();
}

function badgeIcons(wrapper: ReturnType<typeof mountBadge>): (string | undefined)[] {
  return wrapper.findAll('.badge font-awesome-icon-stub').map((icon) => icon.attributes('icon'));
}

describe('slotTypeBadge', () => {
  it('is a button only when it can be pressed', () => {
    const leagueSlot = { ...slotRequest({ slotShortName: 'WILD' }), counterPick: false };
    const badgeFor = (pressed?: boolean) => mount(SlotTypeBadge, { props: { leagueSlot, pressed }, global: { stubs: { BPopover: popoverStub } } }).find('.badge');
    const describeBadge = (badge: ReturnType<typeof badgeFor>) => [badge.element.tagName, badge.attributes('aria-pressed'), badge.attributes('tabindex')];
    expect(describeBadge(badgeFor())).toEqual(['SPAN', undefined, '0']);
    expect(describeBadge(badgeFor(false))).toEqual(['BUTTON', 'false', undefined]);
    expect(describeBadge(badgeFor(true))).toEqual(['BUTTON', 'true', undefined]);
  });

  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { masterGameTags: [port, remake, expansion] } as unknown as BasicDataViewModel;
  });

  it.each([
    { requiredTags: [], bannedTags: [], text: 'REG', icons: [] },
    { requiredTags: ['Remake'], bannedTags: [], text: 'RMKE', icons: [] },
    { requiredTags: ['Port', 'Remake'], bannedTags: [], text: 'FLEX', icons: [] },
    { requiredTags: [], bannedTags: ['Port'], text: 'LTD', icons: ['ban'] },
    { requiredTags: [], bannedTags: ['Port', 'Remake'], text: 'LTD', icons: ['ban'] },
    { requiredTags: ['Remake'], bannedTags: ['Port'], text: 'RMKE', icons: ['ban'] },
    { requiredTags: ['Port', 'Remake'], bannedTags: ['Expansion'], text: 'FLEX', icons: ['ban'] }
  ])('says $text with icons $icons when it requires $requiredTags and bans $bannedTags', ({ requiredTags, bannedTags, text, icons }) => {
    const usual = mountBadge(requiredTags, false, {}, bannedTags);
    expect(badgeText(usual)).toBe(text);
    expect(badgeIcons(usual)).toEqual(icons);

    const counterPick = mountBadge(requiredTags, true, {}, bannedTags);
    expect(badgeText(counterPick)).toBe('CPK');
    expect(badgeIcons(counterPick)).toEqual(icons);

    const shortNamed = mountBadge(requiredTags, false, { slotShortName: 'WILD', usesCustomScores: true }, bannedTags);
    expect(badgeText(shortNamed)).toBe('WILD');
    expect(badgeIcons(shortNamed)).toEqual([]);
  });

  it.each([
    { ...regular, usualTitle: 'Regular Slot', namedTitle: 'Wildcard' },
    { ...oneTag, usualTitle: 'Remake', namedTitle: 'Wildcard - Remake' },
    { ...flex, usualTitle: 'Flex Slot', namedTitle: 'Wildcard' },
    { ...counterPick, usualTitle: 'Counter Pick', namedTitle: 'Counter Pick - Wildcard' }
  ])('titles the popover of $kind, and names its badge the same for screen readers', ({ requiredTags, counterPick, usualTitle, namedTitle }) => {
    const titles = (slotName?: string) => {
      const wrapper = mountBadge(requiredTags, counterPick, { slotName });
      return [wrapper.find('h3').text(), wrapper.find('.badge .visually-hidden').text()];
    };
    expect(titles()).toEqual([usualTitle, usualTitle]);
    expect(titles('Wildcard')).toEqual([namedTitle, namedTitle]);
  });

  it.each([
    { kind: 'a slot banning one tag', counterPick: false, bannedTags: ['Port'], usualTitle: 'No Port', namedTitle: 'Wildcard - No Port' },
    { kind: 'a slot banning more tags', counterPick: false, bannedTags: ['Port', 'Remake'], usualTitle: 'Tag Limited Slot', namedTitle: 'Wildcard' },
    { kind: 'a counter pick banning one tag', counterPick: true, bannedTags: ['Port'], usualTitle: 'Counter Pick - No Port', namedTitle: 'Counter Pick - Wildcard' },
    { kind: 'a counter pick banning more tags', counterPick: true, bannedTags: ['Port', 'Remake'], usualTitle: 'Counter Pick - Tag Limited', namedTitle: 'Counter Pick - Wildcard' }
  ])('titles the popover of $kind', ({ counterPick, bannedTags, usualTitle, namedTitle }) => {
    const usual = mountBadge([], counterPick, {}, bannedTags);
    expect(usual.find('h3').text()).toBe(usualTitle);
    expect(usual.find('.popover-body').text()).not.toContain('no special requirements');
    expect(mountBadge([], counterPick, { slotName: 'Wildcard' }, bannedTags).find('h3').text()).toBe(namedTitle);
  });

  it.each([
    { kind: 'one tag', requiredTags: ['Remake'], usualTitle: 'Counter Pick - Remake', tagText: 'About remakes.' },
    { kind: 'one of several tags', requiredTags: ['Port', 'Remake'], usualTitle: 'Counter Pick - Flex', tagText: 'at least one of these tags' }
  ])('says in the popover that a counter pick requiring $kind is a counter pick', ({ requiredTags, usualTitle, tagText }) => {
    const usual = mountBadge(requiredTags, true);
    expect(usual.find('h3').text()).toBe(usualTitle);
    expect(usual.find('.popover-body').text()).toContain('This slot is for counter picks');
    expect(usual.find('.popover-body').text()).toContain(tagText);
    expect(mountBadge(requiredTags, true, { slotName: 'Wildcard' }).find('h3').text()).toBe('Counter Pick - Wildcard');
  });

  it('has an icon for its bans but not its custom scores, unless the league gave it a short name', () => {
    const icons = (slotShortName?: string) => badgeIcons(mountBadge([], false, { slotShortName, usesCustomScores: true }, ['Port']));
    expect(icons()).toEqual(['ban']);
    expect(icons('WILD')).toEqual([]);
  });

  it.each([
    { requiredTags: [], bannedTags: [], text: 'TIMED', icons: ['calendar-day'] },
    { requiredTags: ['Remake'], bannedTags: [], text: 'RMKE', icons: ['calendar-day'] },
    { requiredTags: ['Port', 'Remake'], bannedTags: [], text: 'FLEX', icons: ['calendar-day'] },
    { requiredTags: [], bannedTags: ['Port'], text: 'LTD', icons: ['ban', 'calendar-day'] }
  ])('says $text with one calendar for its release dates when it requires $requiredTags and bans $bannedTags', ({ requiredTags, bannedTags, text, icons }) => {
    const custom = { usesCustomScores: true };
    for (const releaseDates of [firstDate, lastDate, { ...firstDate, ...lastDate }]) {
      const badge = mountBadge(requiredTags, false, custom, bannedTags, releaseDates);
      expect(badgeText(badge)).toBe(text);
      expect(badgeIcons(badge)).toEqual(icons);
    }
    expect(badgeText(mountBadge(requiredTags, true, custom, bannedTags, firstDate))).toBe('CPK');
    expect(badgeIcons(mountBadge(requiredTags, false, { slotShortName: 'WILD' }, bannedTags, firstDate))).toEqual([]);
  });

  it.each([
    { kind: 'only a first', releaseDates: firstDate, shown: ['July 01, 2027'], hidden: ['September 30, 2027'] },
    { kind: 'only a last', releaseDates: lastDate, shown: ['September 30, 2027'], hidden: ['July 01, 2027'] },
    { kind: 'a first and a last', releaseDates: { ...firstDate, ...lastDate }, shown: ['July 01, 2027', 'September 30, 2027'], hidden: [] }
  ])('gives $kind release date in the popover, in place of the text for a regular slot', ({ releaseDates, shown, hidden }) => {
    const badge = mountBadge([], false, {}, [], releaseDates);
    expect(badge.find('h3').text()).not.toBe('Regular Slot');
    const paragraphs = badge.findAll('.popover-body p').map((x) => x.text());
    expect(paragraphs).toHaveLength(1);
    shown.forEach((date) => expect(paragraphs[0]).toContain(date));
    hidden.forEach((date) => expect(paragraphs[0]).not.toContain(date));
  });

  it('keeps the title of its required tags when it also bans some', () => {
    expect(mountBadge(['Remake'], false, {}, ['Port']).find('h3').text()).toBe('Remake');
  });

  it.each([
    { ...oneTag, tagHeading: ['Remake'], usualBody: ['About remakes.', 'Examples', 'Demon’s Souls'] },
    { ...flex, tagHeading: [], usualBody: ['A game in this slot must have at least one of these tags:', 'Port', 'Remake'] },
    { ...counterPick, tagHeading: [], usualBody: ['This slot is for counter picks, which are bets against a game. See the FAQ for more details.'] }
  ])('puts the description above the usual body for $kind', ({ requiredTags, counterPick, tagHeading, usualBody }) => {
    const body = (slotDescription?: string) => mountBadge(requiredTags, counterPick, { slotDescription }).findAll('.popover-body :is(p, h6, li)').map((x) => x.text());
    expect(body()).toEqual(usualBody);
    expect(body('Anything goes.')).toEqual(['Anything goes.', ...tagHeading, ...usualBody]);
  });

  it.each([
    { kind: 'a counter pick', counterPick: true, settings: {}, bannedTags: [] },
    { kind: 'a slot with custom scores', counterPick: false, settings: { usesCustomScores: true }, bannedTags: [] },
    { kind: 'a slot that also bans a tag', counterPick: false, settings: {}, bannedTags: ['Port'] }
  ])('names the only required tag of $kind above its description', ({ counterPick, settings, bannedTags }) => {
    const body = mountBadge(['Remake'], counterPick, settings, bannedTags).findAll('.popover-body p').map((x) => x.text());
    expect(body.slice(-2)).toEqual(['Remake', 'About remakes.']);
  });

  it.each([regular, oneTag, flex, counterPick])('says in the popover of $kind when it uses custom scores', ({ requiredTags, counterPick }) => {
    const explanation = 'This slot uses a custom scoring system, which is determined by your league.';
    const usual = mountBadge(requiredTags, counterPick);
    expect(usual.find('.popover-body').text()).not.toContain(explanation);

    const customScores = mountBadge(requiredTags, counterPick, { usesCustomScores: true });
    expect(customScores.find('.popover-body').text()).toContain(explanation);
  });

  it("puts the description in place of a regular slot's usual body", () => {
    expect(mountBadge([], false).find('.popover-body').text()).toBe('This slot has no special requirements, so it follows the normal eligibility rules for the league.');
    expect(mountBadge([], false, { slotDescription: 'Anything goes.' }).find('.popover-body').text()).toBe('Anything goes.');
  });
});
