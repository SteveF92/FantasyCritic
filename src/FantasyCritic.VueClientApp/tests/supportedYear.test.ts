import { describe, expect, it } from 'vitest';
import { royale2022Q4FeatureSupported, royale2026Q3FeatureSupported, year2022FeatureSupported, year2026FeatureSupported, year2027CreationChangesNote } from '@/utilities/supportedYear';

describe('year features', () => {
  it('start in their year and stay on', () => {
    expect([2021, 2022, 2023].map(year2022FeatureSupported)).toEqual([false, true, true]);
    expect([2025, 2026, 2027].map(year2026FeatureSupported)).toEqual([false, true, true]);
  });

  it("show the 2027 creation note in 2027 only", () => {
    expect([2026, 2027, 2028].map(year2027CreationChangesNote)).toEqual([false, true, false]);
  });
});

describe('Critics Royale quarter features', () => {
  it('start in their quarter and stay on', () => {
    expect(royale2022Q4FeatureSupported(2022, 3)).toBe(false);
    expect(royale2022Q4FeatureSupported(2022, 4)).toBe(true);
    expect(royale2022Q4FeatureSupported(2023, 1)).toBe(true);
    expect(royale2026Q3FeatureSupported(2026, 2)).toBe(false);
    expect(royale2026Q3FeatureSupported(2026, 3)).toBe(true);
    expect(royale2026Q3FeatureSupported(2027, 1)).toBe(true);
  });

  it('count only the years after the change without a quarter', () => {
    expect(royale2026Q3FeatureSupported(2026, null)).toBe(false);
    expect(royale2026Q3FeatureSupported(2027, null)).toBe(true);
  });
});
