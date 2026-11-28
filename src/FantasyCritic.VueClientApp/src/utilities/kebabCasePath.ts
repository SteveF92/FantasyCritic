// The site's URLs were camelCase (/leagueHistory/...) until they moved to kebab-case (/league-history/...).
// Returns the kebab-case form of an old URL's first segment, or null when that segment has no capital letters.
export function kebabCaseFirstSegment(path: string): string | null {
  const match = /^\/([^/]+)(.*)$/.exec(path);
  if (!match || !/[A-Z]/.test(match[1])) {
    return null;
  }

  const firstSegment = match[1].replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
  return `/${firstSegment}${match[2]}`;
}
