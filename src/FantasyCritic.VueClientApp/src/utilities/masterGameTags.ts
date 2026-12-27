import type { CSSProperties } from 'vue';

import type { MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';

export function getMatchingTag(tagName: string): MasterGameTagViewModel {
  const interLeagueStore = useInterLeagueStore();
  const matchingTag = interLeagueStore.allTags.find((x) => x.name === tagName);
  if (!matchingTag) {
    throw new Error(`Could not find matching tag for: ${tagName}`);
  }

  return matchingTag;
}

export function getMatchingTags(tagNames: string[]): MasterGameTagViewModel[] {
  const interLeagueStore = useInterLeagueStore();
  const matchingTags = tagNames.map((x) => interLeagueStore.allTags.find((y) => y.name === x)).filter((x) => !!x);
  return matchingTags;
}

export interface TextAroundTag {
  before: string;
  tagged: string;
  after: string;
}

//Finds the first word that starts with the tag's name, so 'Remaster' finds 'Remastered', but 'Port' doesn't find 'Support'.
export function splitTextAtTag(text: string, readableName: string): TextAroundTag | null {
  //The added space lets the text's first word match, and makes the index of the space the index of the word.
  const start = ` ${text}`.toLowerCase().indexOf(` ${readableName.toLowerCase()}`);
  if (start === -1) {
    return null;
  }

  const restOfWord = text.slice(start + readableName.length).match(/^[\p{L}\p{N}]*/u)?.[0] ?? '';
  const end = start + readableName.length + restOfWord.length;
  return { before: text.slice(0, start), tagged: text.slice(start, end), after: text.slice(end) };
}

export function getMultiBadgeColor(tagNames: string[]): CSSProperties {
  return getStripedBackground(tagNames.map((tagName) => `#${getMatchingTag(tagName).badgeColor}`));
}

export function getStripedBackground(colors: string[]): CSSProperties {
  const stripeWidth = 100.0 / colors.length;
  const stripes = colors.map((color, i) => `${color} ${i * stripeWidth}%, ${color} ${(i + 1) * stripeWidth}%`);
  return {
    backgroundImage: `linear-gradient(135deg, ${stripes.join(',')})`,
    color: 'white'
  };
}
