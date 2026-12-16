import { computed, ref, toRaw, watch } from 'vue';

import type { LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { counterPicksLimit } from '@/utilities/leagueSettingsValidation';
import { addSpecialRosterRow, removeSpecialRosterRow, resizeCounterPickSlots, resizeRosterRows, rosterRowsFromSlots, setRosterRowTags, type RosterSlotRow } from '@/utilities/leagueSlots';

export interface SpecialSlotRow {
  key: number;
  requiredTags: string[];
}

type CountInput = number | '';

function isCountWithin(value: CountInput, min: number, max: number): value is number {
  return Number.isInteger(value) && (value as number) >= min && (value as number) <= max;
}

// Edits the slot lists through the number of games, the number of counter picks and the special slots, until the slot
// editor replaces it. The count inputs keep what was typed, so the field can show why a value wasn't applied.
export function useRosterSlots(getSlots: () => LeagueSlotListsRequest, setSlots: (slots: LeagueSlotListsRequest) => void) {
  let lastKey = 0;
  const nextKey = (): number => ++lastKey;

  const rows = ref<RosterSlotRow[]>([]);
  const standardGamesInput = ref<CountInput>(0);
  const counterPicksInput = ref<CountInput>(0);
  let lastSentStandardSlots: LeagueSlotRequest[] | null = null;

  watch(
    () => getSlots().standardGameSlots,
    (standardSlots) => {
      if (toRaw(standardSlots) === lastSentStandardSlots) {
        return;
      }
      rows.value = rosterRowsFromSlots(standardSlots, nextKey);
      standardGamesInput.value = standardSlots.length;
    },
    { immediate: true }
  );

  watch(
    () => getSlots().counterPickSlots.length,
    (count) => {
      counterPicksInput.value = count;
    },
    { immediate: true }
  );

  function sendRows(newRows: RosterSlotRow[]): void {
    rows.value = newRows;
    const standardGameSlots = newRows.map((row) => toRaw(row.slot));
    lastSentStandardSlots = standardGameSlots;
    setSlots({ ...getSlots(), standardGameSlots });
  }

  const standardGames = computed({
    get: (): CountInput => standardGamesInput.value,
    set: (value: CountInput): void => {
      standardGamesInput.value = value;
      if (isCountWithin(value, 1, 50)) {
        sendRows(resizeRosterRows(rows.value, value, nextKey));
      }
    }
  });

  const counterPicks = computed({
    get: (): CountInput => counterPicksInput.value,
    set: (value: CountInput): void => {
      counterPicksInput.value = value;
      if (isCountWithin(value, 0, counterPicksLimit(rows.value.length))) {
        setSlots({ ...getSlots(), counterPickSlots: resizeCounterPickSlots(getSlots().counterPickSlots, value) });
      }
    }
  });

  const specialSlots = computed((): SpecialSlotRow[] => rows.value.filter((row) => row.special).map((row) => ({ key: row.key, requiredTags: row.slot.requirements.requiredTags })));
  const canAddSpecialSlot = computed((): boolean => rows.value.some((row) => !row.special));

  return {
    standardGames,
    counterPicks,
    specialSlots,
    canAddSpecialSlot,
    addSpecialSlot: (): void => sendRows(addSpecialRosterRow(rows.value)),
    removeSpecialSlot: (key: number): void => sendRows(removeSpecialRosterRow(rows.value, key)),
    setSpecialSlotTags: (key: number, requiredTags: string[]): void => sendRows(setRosterRowTags(rows.value, key, requiredTags))
  };
}
