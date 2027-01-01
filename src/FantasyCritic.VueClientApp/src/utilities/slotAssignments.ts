import type { DraftSettingsRequest, LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { getDefaultCounterPickDraftOrderMode, getGamesPerDraft } from '@/utilities/leagueCreationPresets';
import { isCustomized } from '@/utilities/leagueSlots';
import { countSlotsPerDraft, divideAcrossDrafts, getDraftNumber, pickupDraftNumber, setDraftNumber, sortByDraft } from '@/utilities/slotDrafts';

// The slots of a new league with several drafts, each given to a draft or left for pickups, and the drafts with how many
// games and counter picks they have. Once any slot is customized, it matters which ones a draft has, so the slots decide the
// numbers, of counter picks too. Until then, the numbers are typed and divide the slots.
export interface SlotsAndDrafts {
  slots: LeagueSlotListsRequest;
  drafts: DraftSettingsRequest[];
}

export function slotsDecideNumbers({ standardGameSlots, counterPickSlots }: LeagueSlotListsRequest): boolean {
  return [...standardGameSlots, ...counterPickSlots].some(isCustomized);
}

// Brings the two in line after either has changed.
export function alignSlotsAndDrafts({ slots, drafts }: SlotsAndDrafts, enableBids: boolean): SlotsAndDrafts {
  const fromSlots = slotsDecideNumbers(slots);
  const align = (list: LeagueSlotRequest[], slotsPerDraft: number[]) =>
    (fromSlots ? list : divideAcrossDrafts(list, slotsPerDraft)).map((slot) => {
      const isLost = getDraftNumber(slot) > drafts.length || (!enableBids && getDraftNumber(slot) === pickupDraftNumber);
      return isLost ? setDraftNumber(slot, 1) : slot;
    });
  const standardGameSlots = align(slots.standardGameSlots, getGamesPerDraft(drafts));
  const counterPickSlots = align(slots.counterPickSlots, getCounterPicksPerDraft(drafts));

  const games = fromSlots ? countSlotsPerDraft(standardGameSlots, drafts.length) : getGamesPerDraft(drafts);
  const counterPicks = fromSlots ? countSlotsPerDraft(counterPickSlots, drafts.length) : getCounterPicksPerDraft(drafts);
  return { slots: { standardGameSlots, counterPickSlots }, drafts: drafts.map((draft, index) => setCounts(draft, games[index], counterPicks[index])) };
}

// For settings that only have the numbers, such as last year's. Slots that are already divided the same way stay as they
// are, except that the first draft can only have as many as it drafts.
export function divideSlotsByNumbers({ slots, drafts }: SlotsAndDrafts): SlotsAndDrafts {
  const divide = (list: LeagueSlotRequest[], slotsPerDraft: number[]) => {
    const current = countSlotsPerDraft(list, drafts.length);
    if (!slotsPerDraft.slice(1).every((count, index) => count === current[index + 1])) {
      return divideAcrossDrafts(list, slotsPerDraft);
    }
    let firstDraftSlots = 0;
    return list.map((slot) => (getDraftNumber(slot) === 1 && ++firstDraftSlots > slotsPerDraft[0] ? setDraftNumber(slot, pickupDraftNumber) : slot));
  };
  return {
    slots: { standardGameSlots: divide(slots.standardGameSlots, getGamesPerDraft(drafts)), counterPickSlots: divide(slots.counterPickSlots, getCounterPicksPerDraft(drafts)) },
    drafts
  };
}

// Slots that are all alike aren't tied to drafts, so that players can use any of them. The others go in the order of their
// drafts, with the ones for pickups last. Within a draft, they keep the manager's order.
export function getSlotsToCreate(slots: LeagueSlotListsRequest): LeagueSlotListsRequest {
  const keepsDrafts = slotsDecideNumbers(slots);
  const untie = (slot: LeagueSlotRequest) => setDraftNumber(slot, 1);
  const prepare = (list: LeagueSlotRequest[]) => (keepsDrafts ? sortByDraft(list).map((slot) => (getDraftNumber(slot) === pickupDraftNumber ? untie(slot) : slot)) : list.map(untie));
  return { standardGameSlots: prepare(slots.standardGameSlots), counterPickSlots: prepare(slots.counterPickSlots) };
}

function getCounterPicksPerDraft(drafts: DraftSettingsRequest[]): number[] {
  return drafts.map((draft) => draft.counterPicksToDraft);
}

// The counter pick order follows the number of counter picks, unless the manager chose the other one.
function setCounts(draft: DraftSettingsRequest, gamesToDraft: number, counterPicksToDraft: number): DraftSettingsRequest {
  if (Object.is(draft.counterPicksToDraft, counterPicksToDraft)) {
    return Object.is(draft.gamesToDraft, gamesToDraft) ? draft : { ...draft, gamesToDraft };
  }
  const hasDefaultOrder = !draft.counterPicksToDraft || draft.counterPickDraftOrderMode === getDefaultCounterPickDraftOrderMode(draft.counterPicksToDraft);
  const counterPickDraftOrderMode = hasDefaultOrder ? getDefaultCounterPickDraftOrderMode(counterPicksToDraft) : draft.counterPickDraftOrderMode;
  return { ...draft, gamesToDraft, counterPicksToDraft, counterPickDraftOrderMode };
}
