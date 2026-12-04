import { describe, expect, it } from 'vitest';
import { formatMemberCount } from '@/utilities/formatters';

describe('formatMemberCount', () => {
  it('says member for one', () => {
    expect(formatMemberCount(1)).toBe('1 member');
  });

  it('says members for any other count', () => {
    expect(formatMemberCount(0)).toBe('0 members');
    expect(formatMemberCount(12)).toBe('12 members');
  });
});
