import { describe, expect, it } from 'vitest';

import { splitTextAtTag } from '@/utilities/masterGameTags';

describe('splitTextAtTag', () => {
  it('takes the whole word that starts with the tag name', () => {
    expect(splitTextAtTag('Fantasy Critic Remastered', 'Remaster')).toEqual({ before: 'Fantasy Critic ', tagged: 'Remastered', after: '' });
  });

  it('finds the first word, whatever its case, and leaves punctuation out', () => {
    expect(splitTextAtTag('remastered! The new site', 'Remaster')).toEqual({ before: '', tagged: 'remastered', after: '! The new site' });
  });

  it('finds a tag name of more than one word', () => {
    expect(splitTextAtTag('The Expansion Pack update', 'Expansion Pack')).toEqual({ before: 'The ', tagged: 'Expansion Pack', after: ' update' });
  });

  it('does not match inside a word', () => {
    expect(splitTextAtTag('Better Support', 'Port')).toBeNull();
  });
});
