import type { LeagueSlotRequest } from '@/api/clients';
import { slotHasRequirements } from '@/utilities/leagueSlots';

// The higher, the more special: slots for any game, then ones limited by dates or banned tags, ones that need a new gaming
// franchise, ones that need any other tag, ones that take one of several tags, and ones the league scores itself.
function getSpecialness(slot: LeagueSlotRequest): number {
  const { requiredTags } = slot.requirements;
  if (slot.usesCustomScores) {
    return 5;
  }
  if (requiredTags.length > 1) {
    return 4;
  }
  if (requiredTags.length === 1) {
    return requiredTags[0] === 'NewGamingFranchise' ? 2 : 3;
  }
  return slotHasRequirements(slot.requirements) || slot.canBeFilledStartingOnDate || slot.cannotBeFilledStartingOnDate ? 1 : 0;
}

// Equally special slots with the same tags go together.
export function compareSpecialness(first: LeagueSlotRequest, second: LeagueSlotRequest): number {
  const describeTags = (slot: LeagueSlotRequest) => slot.requirements.requiredTags.toSorted().join();
  return getSpecialness(first) - getSpecialness(second) || describeTags(first).localeCompare(describeTags(second));
}
