import type { LeagueSlotRequest, LeagueSlotRequirementsViewModel } from '@/api/clients';
import { newSlotRequest } from '@/utilities/leagueSlots';

// A new slot with only the given settings changed.
export function slotRequest(settings: Partial<Omit<LeagueSlotRequest, 'requirements'>> = {}, requirements: Partial<LeagueSlotRequirementsViewModel> = {}): LeagueSlotRequest {
  const slot = newSlotRequest();
  return { ...slot, ...settings, requirements: { ...slot.requirements, ...requirements } };
}
