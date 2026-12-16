import type { LeagueSlotRequirementsViewModel } from '@/api/clients';

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0;
}
