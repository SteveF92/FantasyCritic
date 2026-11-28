import { describe, expect, it } from 'vitest';
import { kebabCaseFirstSegment } from '@/utilities/kebabCasePath';

describe('kebabCaseFirstSegment', () => {
  it('kebab-cases the first segment and keeps the rest', () => {
    expect(kebabCaseFirstSegment('/leagueHistory/ABC-def/2026')).toBe('/league-history/ABC-def/2026');
    expect(kebabCaseFirstSegment('/topBidsAndDrops/2026-11-28')).toBe('/top-bids-and-drops/2026-11-28');
    expect(kebabCaseFirstSegment('/adminConsole')).toBe('/admin-console');
  });

  it('returns null when the first segment has no capital letters', () => {
    expect(kebabCaseFirstSegment('/league/abc/2026')).toBeNull();
    expect(kebabCaseFirstSegment('/league-history/abc/2026')).toBeNull();
    expect(kebabCaseFirstSegment('/howtoplay')).toBeNull();
    expect(kebabCaseFirstSegment('/')).toBeNull();
  });
});
