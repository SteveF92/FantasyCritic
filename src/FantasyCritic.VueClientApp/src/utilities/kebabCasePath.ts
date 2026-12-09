// The site's URLs were camelCase (/leagueHistory/...) until they moved to kebab-case (/league-history/...), and worked in
// any case (/leaguehistory/...). Returns an old URL with its first segment as it is now, from the first segments of the
// site's routes, or null when none of them is its new name.
export function getKebabCasePath(path: string, routeSegments: string[]): string | null {
  const match = /^\/([^/]+)(.*)$/.exec(path);
  if (!match) {
    return null;
  }

  const oldSegment = match[1].toLowerCase();
  const newSegment = routeSegments.find((x) => x.includes('-') && x.replaceAll('-', '') === oldSegment);
  return newSegment ? `/${newSegment}${match[2]}` : null;
}
