import { describe, expect, it } from 'vitest';

import type { DraftSettingsRequest, LeagueSlotRequest } from '@/api/clients';
import { alignSlotsAndDrafts, divideSlotsByNumbers, getSlotsToCreate } from '@/utilities/slotAssignments';
import { divideAcrossDrafts, getDraftNumber } from '@/utilities/slotDrafts';
import { slotRequest } from './slotRequest';

const draft = (gamesToDraft: number, counterPicksToDraft = 0): DraftSettingsRequest => ({
  name: 'Draft',
  scheduledDate: undefined,
  gamesToDraft,
  counterPicksToDraft,
  counterPicksMustBeFromThisDraft: true,
  standardGameDraftOrderMode: 'Snake',
  counterPickDraftOrderMode: 'Snake'
});

// Slots that go with these drafts, 0 for pickups. A named one makes it matter which slots a draft has.
const tieSlots = (draftNumbers: number[], hasNames: boolean) =>
  draftNumbers.map((draftNumber) => slotRequest({ opensStartingWithDraftNumber: draftNumber === 1 ? undefined : draftNumber, slotName: hasNames ? 'Name' : undefined }));
const special = (draftNumbers: number[]) => tieSlots(draftNumbers, true);
const plain = (draftNumbers: number[]) => tieSlots(draftNumbers, false);

const draftsOf = (slots: LeagueSlotRequest[]) => slots.map(getDraftNumber);
const games = (drafts: DraftSettingsRequest[]) => drafts.map((x) => x.gamesToDraft);

describe('divideAcrossDrafts', () => {
  const divide = (count: number, slotsPerDraft: number[]) => draftsOf(divideAcrossDrafts(plain(Array(count).fill(1)), slotsPerDraft));

  it("ties the slots to the drafts in order, leaving the first draft's untied", () => {
    expect(divideAcrossDrafts(plain([1, 1]), [1, 1]).map((slot) => slot.opensStartingWithDraftNumber)).toEqual([undefined, 2]);
    expect(divide(6, [3, 2, 1])).toEqual([1, 1, 1, 2, 2, 3]);
  });

  it('leaves the rest for pickups, and copes with numbers that do not fit or are still being typed', () => {
    expect(divide(5, [2, 1])).toEqual([1, 1, 2, 0, 0]);
    expect(divide(4, [3, 3])).toEqual([1, 1, 1, 2]);
    expect(divide(3, [Number.NaN, 2])).toEqual([2, 2, 0]);
    expect(divide(3, [-1, 1.5])).toEqual([2, 0, 0]);
  });

  it('ties no slot with opening or closing dates', () => {
    expect(draftsOf(divideAcrossDrafts([slotRequest(), slotRequest({ canBeFilledStartingOnDate: '2027-04-01' }), slotRequest()], [1, 2]))).toEqual([1, 1, 2]);
  });
});

describe('alignSlotsAndDrafts', () => {
  const align = (standardGameSlots: LeagueSlotRequest[], drafts: DraftSettingsRequest[], enableBids = false, counterPickSlots: LeagueSlotRequest[] = []) => {
    const aligned = alignSlotsAndDrafts({ slots: { standardGameSlots, counterPickSlots }, drafts }, enableBids);
    return { ...aligned, slotDrafts: draftsOf(aligned.slots.standardGameSlots) };
  };

  it("counts each draft's slots once any of them is customized", () => {
    const { slotDrafts, drafts } = align(special([1, 2, 1, 1]), [draft(2), draft(2)]);
    expect(slotDrafts).toEqual([1, 2, 1, 1]);
    expect(games(drafts)).toEqual([3, 1]);
  });

  it('divides slots that are all alike by the numbers', () => {
    const { slotDrafts, drafts } = align(plain([1, 2, 1, 1]), [draft(2), draft(2)]);
    expect(slotDrafts).toEqual([1, 1, 2, 2]);
    expect(games(drafts)).toEqual([2, 2]);
  });

  it('keeps pickups only with bids, and gives them to the first draft without', () => {
    expect(games(align(special([1, 2, 0]), [draft(1), draft(1)], true).drafts)).toEqual([1, 1]);
    const withoutBids = align(special([1, 2, 0]), [draft(1), draft(1)]);
    expect(withoutBids.slotDrafts).toEqual([1, 2, 1]);
    expect(games(withoutBids.drafts)).toEqual([2, 1]);
  });

  it('counts the counter picks separately, whose order follows their number', () => {
    const { drafts } = align(plain([1, 2]), [draft(1, 1), draft(1, 1)], false, special([1, 1]));
    expect(drafts.map((x) => x.counterPicksToDraft)).toEqual([2, 0]);
    expect(drafts[0].counterPickDraftOrderMode).toBe('Linear');
    expect(games(drafts)).toEqual([1, 1]);
  });

  it('returns the same drafts when their numbers stay the same', () => {
    const drafts = [draft(1), draft(Number.NaN)];
    align(plain([1, 1]), drafts).drafts.forEach((aligned, index) => expect(aligned).toBe(drafts[index]));
  });
});

describe('divideSlotsByNumbers', () => {
  const divide = (standardGameSlots: LeagueSlotRequest[], drafts: DraftSettingsRequest[]) =>
    draftsOf(divideSlotsByNumbers({ slots: { standardGameSlots, counterPickSlots: [] }, drafts }).slots.standardGameSlots);

  it('divides slots that never were, such as those from last year', () => {
    expect(divide(special([1, 1, 1, 1]), [draft(2), draft(2)])).toEqual([1, 1, 2, 2]);
  });

  it('keeps slots that already match, leaving what the first draft has no games for to pickups', () => {
    expect(divide(special([2, 1, 1, 1]), [draft(2), draft(1)])).toEqual([2, 1, 1, 0]);
    expect(divide(special([2, 0, 1]), [draft(1), draft(1)])).toEqual([2, 0, 1]);
  });
});

it('ties slots to drafts for the server only when it matters which, and never to pickups', () => {
  const slots = getSlotsToCreate({ standardGameSlots: special([1, 2, 0]), counterPickSlots: plain([1, 2, 0]) });
  expect(slots.standardGameSlots.map((slot) => slot.opensStartingWithDraftNumber)).toEqual([undefined, 2, undefined]);
  expect(slots.counterPickSlots.map((slot) => slot.opensStartingWithDraftNumber)).toEqual([undefined, undefined, undefined]);
});
