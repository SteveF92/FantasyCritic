import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { conferenceClient, type ConferenceYearViewModel } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';

beforeEach(() => {
  setActivePinia(createPinia());
});

afterEach(() => {
  vi.restoreAllMocks();
});

describe('initializeConferencePage', () => {
  const conferenceYear = (year: number) => ({ year, conference: { conferenceName: 'Conference' } }) as unknown as ConferenceYearViewModel;

  // Two years chosen one after the other, each answered when the test says.
  function chooseTwoYears() {
    const answers: { resolve: (value: ConferenceYearViewModel) => void; reject: (error: Error) => void }[] = [];
    vi.spyOn(conferenceClient, 'getConferenceYear').mockImplementation(() => new Promise((resolve, reject) => answers.push({ resolve, reject })));
    const store = useConferenceStore();
    const loads = [2025, 2026].map((year) => store.initializeConferencePage({ conferenceID: 'conference', year }));
    return { store, answers, loads };
  }

  it("ignores the first year's answer, whether it comes before or after the second's", async () => {
    const before = chooseTwoYears();
    before.answers[0].resolve(conferenceYear(2025));
    await before.loads[0];
    expect(before.store.conferenceYear).toBeNull();

    const after = chooseTwoYears();
    after.answers[1].resolve(conferenceYear(2026));
    await after.loads[1];
    after.answers[0].resolve(conferenceYear(2025));
    await after.loads[0];
    expect(after.store.requiredConferenceYear.year).toBe(2026);
  });

  it("ignores the first year's failure", async () => {
    const { store, answers, loads } = chooseTwoYears();
    answers[0].reject(new Error('offline'));
    await loads[0];
    expect(store.hasError).toBe(false);
  });

  it("shows the second year's failure", async () => {
    const { store, answers, loads } = chooseTwoYears();
    answers[1].reject(new Error('offline'));
    await loads[1];
    expect(store.hasError).toBe(true);
  });
});
