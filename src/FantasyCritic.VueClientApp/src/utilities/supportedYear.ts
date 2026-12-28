// Every check on the client that depends on the year, so each one can be found from here, as the server's
// SupportedYear does for its own.

export function year2022FeatureSupported(year: number): boolean {
  return year >= 2022;
}

export function year2026FeatureSupported(year: number): boolean {
  return year >= 2026;
}

export function year2027FeatureSupported(year: number): boolean {
  return year >= 2027;
}

export function yearIs2026(year: number): boolean {
  return year === 2026;
}

// The create steps changed a lot for 2027, so starting that year from last year's rules says so.
export function year2027CreationChangesNote(year: number): boolean {
  return year === 2027;
}

// Critics Royale changes its rules between quarters too. Without a quarter, only the years after the change count.
function royaleQuarterFeatureSupported(year: number, quarter: number | null, featureYear: number, featureQuarter: number): boolean {
  return year > featureYear || (year === featureYear && quarter !== null && quarter >= featureQuarter);
}

export function royale2022Q4FeatureSupported(year: number, quarter: number | null): boolean {
  return royaleQuarterFeatureSupported(year, quarter, 2022, 4);
}

export function royale2026Q3FeatureSupported(year: number, quarter: number | null): boolean {
  return royaleQuarterFeatureSupported(year, quarter, 2026, 3);
}
