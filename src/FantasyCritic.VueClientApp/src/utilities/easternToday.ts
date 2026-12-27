import { DateTime } from 'luxon';

// Today's date, such as 2027-03-01, where the server's days begin and end. Dates written this way sort as text.
export function getEasternToday(): string {
  return DateTime.now().setZone('America/New_York').toFormat('yyyy-MM-dd');
}
