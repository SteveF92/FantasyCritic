import type { RouteLocationRaw } from 'vue-router';

import type { LeagueDraftViewModel, LeagueViewModel, LeagueYearViewModel, PublisherViewModel } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import type { SidebarAction } from '@/types/sidebarAction';
import royaleIcon from '@/assets/critics-royale-top-nav.svg';

// The league's Royale group, which the page finds: a link to it, a way for the manager to enable one (and whether
// that's under way), or neither.
export type LeagueRoyale = { link: RouteLocationRaw } | { enable: () => void; busy: boolean } | null;

function getMyPublisherAction(publisher: PublisherViewModel): SidebarAction {
  return {
    key: 'my-publisher',
    icon: publisher.publisherIcon && publisherIconIsValid(publisher.publisherIcon) ? { emoji: publisher.publisherIcon } : { fontAwesome: 'user' },
    text: 'My Publisher',
    hoverText: `Publisher Details for ${publisher.publisherName}`,
    action: { to: { name: 'publisher', params: { publisherid: publisher.publisherID } } }
  };
}

function getAllTimeStatsAction(league: LeagueViewModel): SidebarAction {
  return {
    key: 'all-time-stats',
    icon: { fontAwesome: 'square-poll-vertical' },
    text: 'All-Time Stats',
    hoverText: 'All-Time League Stats',
    action: { to: { name: 'leagueAllTimeStats', params: { leagueid: league.leagueID } } }
  };
}

function getRoyaleGroupAction(royaleGroupLink: RouteLocationRaw): SidebarAction {
  return {
    key: 'royale-group',
    icon: { image: royaleIcon },
    text: 'View Royale Group',
    hoverText: 'View Royale Group',
    action: { to: royaleGroupLink }
  };
}

// Disabled while the request to enable it is under way.
function getEnableRoyaleAction(enable: () => void, busy: boolean): SidebarAction {
  return {
    key: 'enable-royale',
    icon: { image: royaleIcon },
    text: 'Enable Royale',
    hoverText: 'Enable Royale',
    action: { onClick: enable },
    disabled: busy
  };
}

function getLeagueHistoryAction(leagueYear: LeagueYearViewModel): SidebarAction {
  return {
    key: 'league-history',
    icon: { fontAwesome: 'clock-rotate-left' },
    text: 'League History',
    hoverText: 'League History',
    action: { to: { name: 'leagueHistory', params: { leagueid: leagueYear.leagueID, year: leagueYear.year } } }
  };
}

function getWatchlistAction(): SidebarAction {
  return {
    key: 'watchlist',
    icon: { fontAwesome: 'eye' },
    text: 'Watchlist',
    hoverText: 'Open Watchlist',
    action: { modalId: 'gameQueueForm' }
  };
}

function getPlaceBidAction(): SidebarAction {
  return {
    key: 'place-bid',
    icon: { fontAwesome: 'dollar-sign' },
    text: 'Place Bid',
    hoverText: 'Make a Bid',
    action: { modalId: 'bid-game-form' }
  };
}

function getPlaceCounterPickBidAction(): SidebarAction {
  return {
    key: 'place-counter-pick-bid',
    icon: { fontAwesome: 'crosshairs' },
    text: 'Place Counter Pick Bid',
    hoverText: 'Make a Counter Pick Bid',
    action: { modalId: 'bid-counter-pick-form' }
  };
}

function getCurrentBidsAction(): SidebarAction {
  return {
    key: 'current-bids',
    icon: { fontAwesome: 'receipt' },
    text: 'Pending Bids',
    hoverText: 'Pending Bids',
    action: { modalId: 'current-bids-form' }
  };
}

function getProposeTradeAction(): SidebarAction {
  return {
    key: 'propose-trade',
    icon: { fontAwesome: 'arrow-right-arrow-left' },
    text: 'Propose a Trade',
    hoverText: 'Propose a Trade',
    action: { modalId: 'propose-trade-form' }
  };
}

function getActiveTradesAction(): SidebarAction {
  return {
    key: 'active-trades',
    icon: { fontAwesome: 'handshake' },
    text: 'Active Trades',
    hoverText: 'Active Trades',
    action: { modalId: 'active-trades-modal' }
  };
}

function getDropGameAction(): SidebarAction {
  return {
    key: 'drop-game',
    icon: { fontAwesome: 'trash' },
    text: 'Drop a Game',
    hoverText: 'Drop a Game',
    action: { modalId: 'drop-game-form' }
  };
}

function getPendingDropsAction(): SidebarAction {
  return {
    key: 'pending-drops',
    icon: { fontAwesome: 'hourglass-half' },
    text: 'Pending Drops',
    hoverText: 'Pending Drops',
    action: { modalId: 'current-drops-form' }
  };
}

// A manager can edit them too, on a page of its own, so theirs says it's only for viewing.
function getLeagueOptionsAction(leagueYear: LeagueYearViewModel): SidebarAction {
  const text = leagueYear.league.isManager ? 'View League Options' : 'League Options';
  return {
    key: 'league-options',
    icon: { fontAwesome: 'scroll' },
    text,
    hoverText: text,
    action: { modalId: `leagueOptionsModal_${leagueYear.leagueID}-${leagueYear.year}` }
  };
}

function getChangePublisherNameAction(): SidebarAction {
  return {
    key: 'change-publisher-name',
    icon: { fontAwesome: 'pen' },
    text: 'Change Publisher Name',
    hoverText: 'Change Publisher Name',
    action: { modalId: 'change-publisher-name-form' }
  };
}

function getChangePublisherIconAction(): SidebarAction {
  return {
    key: 'change-publisher-icon',
    icon: { fontAwesome: 'icons' },
    text: 'Change Publisher Icon',
    hoverText: 'Change Publisher Icon',
    action: { modalId: 'change-publisher-icon-form' }
  };
}

function getChangePublisherSloganAction(): SidebarAction {
  return {
    key: 'change-publisher-slogan',
    icon: { fontAwesome: 'bullhorn' },
    text: 'Change Publisher Slogan',
    hoverText: 'Change Publisher Slogan',
    action: { modalId: 'change-publisher-slogan-form' }
  };
}

function getEligibilityOverridesAction(): SidebarAction {
  return {
    key: 'eligibility-overrides',
    icon: { fontAwesome: 'scale-balanced' },
    text: 'Eligibility Overrides',
    hoverText: 'See Eligibility Overrides',
    action: { modalId: 'eligibility-overrides-modal' }
  };
}

function getTagOverridesAction(): SidebarAction {
  return {
    key: 'tag-overrides',
    icon: { fontAwesome: 'tags' },
    text: 'Tag Overrides',
    hoverText: 'See Tag Overrides',
    action: { modalId: 'tag-overrides-modal' }
  };
}

function getDraftScheduleAction(): SidebarAction {
  return {
    key: 'draft-schedule',
    icon: { fontAwesome: 'calendar' },
    text: 'Draft Schedule',
    hoverText: 'See Draft Schedule',
    action: { modalId: 'draft-schedule-modal' }
  };
}

function getSetAutoDraftAction(): SidebarAction {
  return {
    key: 'set-auto-draft',
    icon: { fontAwesome: 'robot' },
    text: 'Set Auto Draft',
    hoverText: 'Set Auto Draft',
    action: { modalId: 'edit-auto-draft-form' }
  };
}

function getInvitePlayerAction(): SidebarAction {
  return {
    key: 'invite-player',
    icon: { fontAwesome: 'user-plus' },
    text: 'Invite a Player',
    hoverText: 'Invite a Player',
    action: { modalId: 'invite-player-form' }
  };
}

function getEditDraftOrderAction(): SidebarAction {
  return {
    key: 'edit-draft-order',
    icon: { fontAwesome: 'list-ol' },
    text: 'Edit Draft Order',
    hoverText: 'Edit Draft Order',
    action: { modalId: 'edit-draft-order-form' }
  };
}

function getManageDraftsAction(leagueYear: LeagueYearViewModel): SidebarAction {
  return {
    key: 'manage-drafts',
    icon: { fontAwesome: 'compass-drafting' },
    text: 'Manage Drafts',
    hoverText: 'Manage Drafts',
    action: { to: { name: 'manageDrafts', params: { leagueid: leagueYear.leagueID, year: leagueYear.year } } }
  };
}

function getChangeLeagueOptionsAction(leagueYear: LeagueYearViewModel, yearFinished: boolean): SidebarAction {
  if (yearFinished) {
    return {
      key: 'change-league-options',
      icon: { fontAwesome: 'gears' },
      text: 'Change League Options',
      hoverText: 'Change League Options',
      action: { to: { name: 'editLeague', params: { leagueid: leagueYear.leagueID, year: leagueYear.year }, query: { section: 'general' } } }
    };
  }
  return {
    key: 'change-league-options',
    icon: { fontAwesome: 'sliders' },
    text: 'Change League Options',
    hoverText: 'Change League Options',
    action: { to: { name: 'editLeague', params: { leagueid: leagueYear.leagueID, year: leagueYear.year } } }
  };
}

function getManageActivePlayersAction(): SidebarAction {
  return {
    key: 'manage-active-players',
    icon: { fontAwesome: 'user-check' },
    text: 'Manage Active Players',
    hoverText: 'Manage Active Players',
    action: { modalId: 'manage-active-players-form' }
  };
}

// The user's own pick, usable only while the draft is running and it's their turn.
function getPlayerDraftPickAction(activeDraft: LeagueDraftViewModel, userIsNext: boolean): SidebarAction {
  const canPick = activeDraft.draftIsActive && userIsNext;
  const counterPick = activeDraft.draftingCounterPicks;
  return {
    key: 'draft-pick',
    icon: { fontAwesome: 'circle-plus' },
    text: counterPick ? 'Draft Counter Pick' : 'Draft Game',
    hoverText: counterPick ? 'Draft Counter Pick' : 'Draft Game',
    action: { modalId: counterPick ? 'player-draft-counter-pick-form' : 'player-draft-game-form' },
    disabled: !canPick,
    highlighted: canPick
  };
}

function getManagerDraftPickAction(activeDraft: LeagueDraftViewModel): SidebarAction {
  return {
    key: 'draft-pick',
    icon: { fontAwesome: 'person-circle-plus' },
    text: 'Draft Game for Next Player',
    hoverText: 'Draft Game for Next Player',
    action: { modalId: activeDraft.draftingCounterPicks ? 'manager-draft-counter-pick-form' : 'manager-draft-game-form' },
    disabled: !activeDraft.draftIsActive
  };
}

function getSetPauseAction(activeDraft: LeagueDraftViewModel): SidebarAction {
  return {
    key: 'set-pause',
    icon: activeDraft.draftIsPaused ? { fontAwesome: 'play' } : { fontAwesome: 'pause' },
    text: activeDraft.draftIsPaused ? 'Resume Draft' : 'Pause Draft',
    hoverText: activeDraft.draftIsPaused ? 'Resume Draft' : 'Pause Draft',
    action: { modalId: 'set-pause-modal' }
  };
}

function getUndoLastDraftActionAction(activeDraft: LeagueDraftViewModel): SidebarAction {
  return {
    key: 'undo-last-draft-action',
    icon: { fontAwesome: 'arrow-rotate-left' },
    text: 'Undo Last Drafted Game',
    hoverText: activeDraft.draftIsPaused ? 'Undo Last Drafted Game' : 'Undo Last Drafted Game (Pause Draft First)',
    action: { modalId: 'undo-last-draft-action-modal' },
    disabled: !activeDraft.draftIsPaused
  };
}

function getSkipCurrentPickAction(activeDraft: LeagueDraftViewModel): SidebarAction {
  return {
    key: 'skip-current-pick',
    icon: { fontAwesome: 'forward-step' },
    text: 'Skip Current Pick',
    hoverText: activeDraft.draftIsPaused ? 'Skip Current Pick' : 'Skip Current Pick (Pause Draft First)',
    action: { modalId: 'skip-current-draft-pick-modal' },
    disabled: !activeDraft.draftIsPaused
  };
}

function getResetDraftAction(): SidebarAction {
  return {
    key: 'reset-draft',
    icon: { fontAwesome: 'backward-fast' },
    text: 'Reset Draft',
    hoverText: 'Reset Draft',
    action: { modalId: 'reset-draft-modal' }
  };
}

function getManagerSetAutoDraftAction(): SidebarAction {
  return {
    key: 'manager-set-auto-draft',
    // A player with a robot beside them, after Font Awesome's user-gear and user-pen.
    icon: {
      fontAwesomeLayers: [
        { icon: 'robot', mask: 'user', transform: 'shrink-5 right-7 down-5' },
        { icon: 'robot', transform: 'shrink-8 right-7 down-5' }
      ]
    },
    text: 'Edit Player Auto Draft',
    hoverText: 'Edit Player Auto Draft',
    action: { modalId: 'manager-set-auto-draft-form' }
  };
}

function getUseSuperDropAction(): SidebarAction {
  return {
    key: 'use-super-drop',
    icon: { fontAwesome: 'heart-crack' },
    text: 'Use a Super Drop',
    hoverText: 'Use a Super Drop',
    action: { modalId: 'super-drop-game-form' }
  };
}

function getSpecialAuctionsAction(): SidebarAction {
  return {
    key: 'special-auctions',
    icon: { fontAwesome: 'gavel' },
    text: 'Special Auctions',
    hoverText: 'Special Auctions',
    action: { modalId: 'special-auctions-modal' }
  };
}

function getStartNewYearAction(leagueYear: LeagueYearViewModel): SidebarAction {
  return {
    key: 'start-new-year',
    icon: { fontAwesome: 'calendar-plus' },
    text: 'Start New Year',
    hoverText: 'Start New Year',
    action: { to: { name: 'renewLeague', params: { leagueid: leagueYear.leagueID } } }
  };
}

function getPostMessageAction(): SidebarAction {
  return {
    key: 'post-message',
    icon: { fontAwesome: 'message' },
    text: 'Post League Message',
    hoverText: 'Post League Message',
    action: { modalId: 'manager-message-modal' }
  };
}

function getPromoteManagerAction(): SidebarAction {
  return {
    key: 'promote-manager',
    icon: { fontAwesome: 'person-rays' },
    text: 'Promote new League Manager',
    hoverText: 'Promote new League Manager',
    action: { modalId: 'transfer-manager-modal' }
  };
}

function getSetUnderReviewAction(leagueYear: LeagueYearViewModel): SidebarAction {
  const text = leagueYear.underReview ? 'Disable Editing Finished Year' : 'Enable Editing Finished Year';
  return {
    key: 'set-under-review',
    icon: { fontAwesome: leagueYear.underReview ? 'lock' : 'lock-open' },
    text,
    hoverText: text,
    action: { modalId: 'under-review-modal' }
  };
}

function getCreatePublisherForUserAction(): SidebarAction {
  return {
    key: 'create-publisher-for-user',
    icon: { fontAwesome: 'id-badge' },
    text: 'Create Publisher For User',
    hoverText: 'Create Publisher For User',
    action: { modalId: 'create-publisher-for-user-form' }
  };
}

function getEditPublishersAction(): SidebarAction {
  return {
    key: 'edit-publishers',
    icon: { fontAwesome: 'user-pen' },
    text: 'Edit Publishers',
    hoverText: 'Edit Publishers',
    action: { modalId: 'manager-edit-publishers-form' }
  };
}

function getAddPublisherGameAction(): SidebarAction {
  return {
    key: 'add-publisher-game',
    icon: { fontAwesome: 'square-plus' },
    text: 'Add Publisher Game',
    hoverText: 'Add Publisher Game',
    action: { modalId: 'manager-claim-game-form' }
  };
}

function getRemovePublisherGameAction(): SidebarAction {
  return {
    key: 'remove-publisher-game',
    icon: { fontAwesome: 'square-minus' },
    text: 'Remove Publisher Game',
    hoverText: 'Remove Publisher Game',
    action: { modalId: 'remove-game-form' }
  };
}

function getReassignPublisherAction(): SidebarAction {
  return {
    key: 'reassign-publisher',
    icon: { fontAwesome: 'people-arrows' },
    text: 'Reassign a Publisher',
    hoverText: 'Reassign a Publisher',
    action: { modalId: 'reassign-publisher-modal' }
  };
}

function getDisconnectPlayerAction(): SidebarAction {
  return {
    key: 'disconnect-player',
    icon: { fontAwesome: 'person-circle-minus' },
    text: 'Disconnect a Player',
    hoverText: 'Disconnect a Player',
    action: { modalId: 'disconnect-player-modal' }
  };
}

function getRemovePublisherAction(): SidebarAction {
  return {
    key: 'remove-publisher',
    icon: { fontAwesome: 'user-xmark' },
    text: 'Remove a Publisher',
    hoverText: 'Remove a Publisher',
    action: { modalId: 'remove-publisher-modal' }
  };
}

function getRemovePlayerAction(): SidebarAction {
  return {
    key: 'remove-player',
    icon: { fontAwesome: 'person-circle-exclamation' },
    text: 'Remove a Player From the League',
    hoverText: 'Remove a Player From the League',
    action: { modalId: 'remove-player-modal' }
  };
}

function getAssociateUnlinkedGameAction(): SidebarAction {
  return {
    key: 'associate-unlinked-game',
    icon: { fontAwesome: 'link' },
    text: 'Associate Unlinked Game',
    hoverText: 'Associate Unlinked Game',
    action: { modalId: 'manager-associate-game-form' }
  };
}

function getScoreGameManuallyAction(): SidebarAction {
  return {
    key: 'score-game-manually',
    icon: { fontAwesome: 'square-pen' },
    text: 'Score a Game Manually',
    hoverText: 'Score a Game Manually',
    action: { modalId: 'manually-score-game-form' }
  };
}

function getOverrideWillNotReleaseAction(): SidebarAction {
  return {
    key: 'override-will-not-release',
    icon: { fontAwesome: 'calendar-day' },
    text: 'Override "Will not Release"',
    hoverText: 'Override "Will not Release"',
    action: { modalId: 'manually-set-will-not-release-form' }
  };
}

function getManageEligibilityOverridesAction(): SidebarAction {
  return {
    key: 'manage-eligibility-overrides',
    icon: { fontAwesome: 'scale-balanced' },
    text: 'Override Game Eligibility',
    hoverText: 'Override Game Eligibility',
    action: { modalId: 'manage-eligibility-overrides-modal' }
  };
}

function getManageTagOverridesAction(): SidebarAction {
  return {
    key: 'manage-tag-overrides',
    icon: { fontAwesome: 'tags' },
    text: 'Override Game Tags',
    hoverText: 'Override Game Tags',
    action: { modalId: 'manage-tag-overrides-modal' }
  };
}

// Every action the League page's sidebar can show, for its markup to place. Each builds its action from only what it
// shows; when it shows is up to the markup.
export const leagueSidebarActions = {
  myPublisher: getMyPublisherAction,
  allTimeStats: getAllTimeStatsAction,
  royaleGroup: getRoyaleGroupAction,
  enableRoyale: getEnableRoyaleAction,
  leagueHistory: getLeagueHistoryAction,
  leagueOptions: getLeagueOptionsAction,
  draftSchedule: getDraftScheduleAction,
  eligibilityOverrides: getEligibilityOverridesAction,
  tagOverrides: getTagOverridesAction,
  watchlist: getWatchlistAction,
  placeBid: getPlaceBidAction,
  placeCounterPickBid: getPlaceCounterPickBidAction,
  currentBids: getCurrentBidsAction,
  proposeTrade: getProposeTradeAction,
  activeTrades: getActiveTradesAction,
  dropGame: getDropGameAction,
  pendingDrops: getPendingDropsAction,
  useSuperDrop: getUseSuperDropAction,
  setAutoDraft: getSetAutoDraftAction,
  managerSetAutoDraft: getManagerSetAutoDraftAction,
  playerDraftPick: getPlayerDraftPickAction,
  managerDraftPick: getManagerDraftPickAction,
  setPause: getSetPauseAction,
  undoLastDraftAction: getUndoLastDraftActionAction,
  skipCurrentPick: getSkipCurrentPickAction,
  resetDraft: getResetDraftAction,
  invitePlayer: getInvitePlayerAction,
  editDraftOrder: getEditDraftOrderAction,
  manageDrafts: getManageDraftsAction,
  changeLeagueOptions: getChangeLeagueOptionsAction,
  manageActivePlayers: getManageActivePlayersAction,
  specialAuctions: getSpecialAuctionsAction,
  startNewYear: getStartNewYearAction,
  postMessage: getPostMessageAction,
  promoteManager: getPromoteManagerAction,
  setUnderReview: getSetUnderReviewAction,
  createPublisherForUser: getCreatePublisherForUserAction,
  editPublishers: getEditPublishersAction,
  addPublisherGame: getAddPublisherGameAction,
  removePublisherGame: getRemovePublisherGameAction,
  reassignPublisher: getReassignPublisherAction,
  disconnectPlayer: getDisconnectPlayerAction,
  removePublisher: getRemovePublisherAction,
  removePlayer: getRemovePlayerAction,
  associateUnlinkedGame: getAssociateUnlinkedGameAction,
  scoreGameManually: getScoreGameManuallyAction,
  overrideWillNotRelease: getOverrideWillNotReleaseAction,
  manageEligibilityOverrides: getManageEligibilityOverridesAction,
  manageTagOverrides: getManageTagOverridesAction,
  changePublisherName: getChangePublisherNameAction,
  changePublisherIcon: getChangePublisherIconAction,
  changePublisherSlogan: getChangePublisherSloganAction
};
