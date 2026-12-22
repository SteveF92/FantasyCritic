import type { Confirm } from '@/utilities/confirm';

// Bids, drops, trades, another draft and games that aren't drafted change a One Shot league's rules, perhaps after it has
// drafted.
export function confirmLeavingOneShot(confirm: Confirm, okTitle: string): Promise<boolean> {
  return confirm(
    `This league is configured as a "One Shot" League, but with your changes, it will no longer be. ` +
      `This affects the play experience for the people in your league, so you should make sure everyone is on board before you do this.`,
    {
      title: 'Are you sure?',
      okTitle,
      cancelTitle: 'Cancel'
    }
  );
}
