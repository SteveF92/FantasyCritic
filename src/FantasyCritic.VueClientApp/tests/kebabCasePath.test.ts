import { describe, expect, it } from 'vitest';
import { getKebabCasePath } from '@/utilities/kebabCasePath';

const segments = ['', 'league', 'league-history', 'top-bids-and-drops', 'admin-console', ':path(.*)*'];

describe('getKebabCasePath', () => {
  it('renames the first segment and keeps the rest', () => {
    expect(getKebabCasePath('/leagueHistory/ABC-def/2026', segments)).toBe('/league-history/ABC-def/2026');
    expect(getKebabCasePath('/topBidsAndDrops/2026-11-28', segments)).toBe('/top-bids-and-drops/2026-11-28');
    expect(getKebabCasePath('/adminConsole', segments)).toBe('/admin-console');
  });

  it('takes an old URL in any case', () => {
    expect(getKebabCasePath('/leaguehistory/ABC-def/2026', segments)).toBe('/league-history/ABC-def/2026');
    expect(getKebabCasePath('/ADMINCONSOLE', segments)).toBe('/admin-console');
  });

  it('returns null when no route has the name', () => {
    expect(getKebabCasePath('/league/abc/2026', segments)).toBeNull();
    expect(getKebabCasePath('/league-history/abc/2026', segments)).toBeNull();
    expect(getKebabCasePath('/noSuchPage', segments)).toBeNull();
    expect(getKebabCasePath('/', segments)).toBeNull();
  });
});
