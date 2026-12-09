<template>
  <div>
    <div class="mb-3">
      <label for="standardGames" class="form-label">Total Number of Games</label>
      <p>This is the total number of games that each player will have on their roster.</p>

      <ValidationField v-slot="{ errors }" :model-value="standardGames" name="Total Number of Games" rules="required|min_value:1|max_value:50|integer">
        <input id="standardGames" v-model="standardGames" name="Total Number of Games" type="number" class="form-control" aria-describedby="standardGames-error" />
        <span id="standardGames-error" class="text-danger">{{ errors[0] }}</span>
      </ValidationField>
    </div>

    <div class="mb-3">
      <label for="counterPicks" class="form-label">Total Number of Counter Picks</label>
      <p>
        Counter picks are essentially bets against a game. For more details,
        <a href="/faq#scoring" target="_blank">click here.</a>
      </p>

      <ValidationField v-slot="{ errors }" :model-value="counterPicks" name="Number of Counter picks" :rules="`required|min_value:0|max_value:${counterPicksLimit(standardGames)}|integer`">
        <input id="counterPicks" v-model="counterPicks" name="Number of Counter picks" type="number" class="form-control" aria-describedby="counterPicks-error" />
        <span id="counterPicks-error" class="text-danger">{{ errors[0] }}</span>
      </ValidationField>
    </div>

    <section v-if="$slots['draft-settings']" class="topic-break">
      <h2>Draft Settings</h2>
      <slot name="draft-settings"></slot>
    </section>

    <div v-if="isMultiDraft && !freshSettings" class="alert alert-info">
      This league has multiple drafts.
      <router-link v-if="manageDraftsRoute" :to="manageDraftsRoute">Visit the Manage Drafts page</router-link>
      <span v-else>Visit the Manage Drafts page</span>
      to configure draft settings (games to draft, counter picks, etc.).
    </div>

    <section v-show="gameMode !== 'One Shot'" class="topic-break">
      <h2>Bidding Settings</h2>

      <div v-if="!isStandardLeague">
        <b-form-checkbox v-model="enableBids">
          <span class="checkbox-label">Enable Bids</span>
          <p>Allow players to bid on pickup games after the draft.</p>
        </b-form-checkbox>
      </div>

      <div class="alert alert-info">
        <p>
          Choosing the "public bidding" option can help balance leagues where some players are more engaged/invested than others. You can read more about it on the
          <a href="/faq#bidding-system" target="_blank">FAQ page</a>.
        </p>
        <p>If you want to keep playing the standard way, with fully secret bidding, you can choose the "secret bidding" option.</p>
      </div>

      <div class="mb-3">
        <label for="biddingMode" class="form-label">Bidding System</label>
        <b-form-select id="biddingMode" v-model="biddingMode" :options="biddingModeOptions" :disabled="!enableBids"></b-form-select>
      </div>

      <div v-if="publicBiddingSelected" class="mb-3">
        <label for="counterPickHandling" class="form-label">Counter Pick Bids</label>
        <p>The options below allow you to choose how counter picks are handled within the public bidding system.</p>
        <b-form-select id="counterPickHandling" v-model="counterPickHandling" :options="counterPickHandlingOptions" :disabled="!enableBids"></b-form-select>

        <div class="counter-pick-handling-description">
          <p v-if="counterPickHandling === 'SemiPublicBidding'">
            Counter Pick bids are made visible on Thursday just like standard bids. After that point, further counter pick bids can only be placed on those games.
          </p>
          <p v-else-if="counterPickHandling === 'SemiPublicBiddingSecretCounterPicks'">Counter Pick bids are exempt from the public bidding system and remain secret throughout the week.</p>
          <p v-else-if="counterPickHandling === 'SemiPublicBiddingSemiPublicCounterPicks'">
            A middle ground between the previous two options. On Thursday, if at least one counter pick bid was placed, then that will be announced, and players can continue placing counter pick bids
            until the bids process. If no counter pick bids are placed before the Thursday reveal, then no counter pick bids can be placed for the rest of the week until bids process on Saturday
            night.
          </p>
        </div>
      </div>

      <div class="mb-3">
        <label for="minimumBidAmount" class="form-label">Minimum Bid Amount</label>
        <ValidationField v-slot="{ errors }" :model-value="minimumBidAmount" name="Minimum Bid Amount" rules="required|min_value:0|max_value:100|integer">
          <input id="minimumBidAmount" v-model="minimumBidAmount" name="Minimum Bid Amount" type="number" class="form-control" :disabled="!enableBids" aria-describedby="minimumBidAmount-error" />
          <span id="minimumBidAmount-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
        <p>The minimum dollar amount that a player can bid on a game. The default is $0. A minimum of $1 is probably the best option other than zero, and I don't recommend going above $10</p>
      </div>

      <div v-if="isMultiDraft && enableBids" class="mb-3">
        <b-form-checkbox v-model="bidsOnlyBeforeNextScheduledDraft">
          <span class="checkbox-label">Only allow bids for games that release before the next scheduled draft</span>
          <p>
            When enabled, bids can only be placed on games whose maximum known release date falls before your next draft's scheduled date. This ensures the bidding system is used only for games that
            no one will have a chance to draft.
          </p>
        </b-form-checkbox>
      </div>
    </section>

    <section v-show="gameMode !== 'One Shot'" class="topic-break">
      <h2>Trade Settings</h2>
      <label for="tradingSystem" class="form-label">Trading System</label>
      <b-form-select id="tradingSystem" v-model="tradingSystem" :options="possibleLeagueOptions.tradingSystems"></b-form-select>
    </section>

    <section v-show="gameMode !== 'One Shot'" class="topic-break">
      <h2>Game Dropping Settings</h2>
      <div class="alert alert-info">
        <p>
          If you like, you can allow players to drop a game before it releases. These settings allow you to choose how many such games can be dropped, if any. You can customize how many games are
          droppable after the game is confirmed to be delayed, as well as how many are droppable that are still scheduled to release.
        </p>
        <p>You can also use the "Any Unreleased" setting, which applies to all unreleased games, delayed or not.</p>
        <p>
          For more details, check out the
          <a href="/faq#dropping-games" target="_blank">FAQ.</a>
        </p>
      </div>
      <div class="row g-3 mb-3">
        <div class="col-12 col-md-4">
          <div class="drop-limit bg-secondary" role="group" aria-labelledby="willReleaseDroppableGames-label">
            <label id="willReleaseDroppableGames-label" for="willReleaseDroppableGames" class="form-label">Will Release</label>
            <p id="willReleaseDroppableGames-description" class="drop-limit-description">The number of games that <em>are</em> planned to release in the league year that can be dropped.</p>
            <div class="drop-limit-controls">
              <ValidationField
                v-if="!unlimitedWillReleaseDroppableGames"
                v-slot="{ errors }"
                :model-value="willReleaseDroppableGames"
                name="Will Release Droppable Games"
                rules="required|max_value:100|integer">
                <input
                  id="willReleaseDroppableGames"
                  v-model="willReleaseDroppableGames"
                  name="Will Release Droppable Games"
                  type="number"
                  class="form-control drop-number"
                  aria-describedby="willReleaseDroppableGames-description willReleaseDroppableGames-error" />
                <span id="willReleaseDroppableGames-error" class="text-danger drop-limit-error">{{ errors[0] }}</span>
              </ValidationField>
              <b-form-checkbox v-model="unlimitedWillReleaseDroppableGames" switch role="switch" aria-describedby="willReleaseDroppableGames-description">Unlimited</b-form-checkbox>
            </div>
          </div>
        </div>
        <div class="col-12 col-md-4">
          <div class="drop-limit bg-secondary" role="group" aria-labelledby="willNotReleaseDroppableGames-label">
            <label id="willNotReleaseDroppableGames-label" for="willNotReleaseDroppableGames" class="form-label">Will Not Release</label>
            <p id="willNotReleaseDroppableGames-description" class="drop-limit-description">The number of games that <em>are confirmed to not release</em> in the league year that can be dropped.</p>
            <div class="drop-limit-controls">
              <ValidationField
                v-if="!unlimitedWillNotReleaseDroppableGames"
                v-slot="{ errors }"
                :model-value="willNotReleaseDroppableGames"
                name="Will Not Release Droppable Games"
                rules="required|max_value:100|integer">
                <input
                  id="willNotReleaseDroppableGames"
                  v-model="willNotReleaseDroppableGames"
                  name="Will Not Release Droppable Games"
                  type="number"
                  class="form-control drop-number"
                  aria-describedby="willNotReleaseDroppableGames-description willNotReleaseDroppableGames-error" />
                <span id="willNotReleaseDroppableGames-error" class="text-danger drop-limit-error">{{ errors[0] }}</span>
              </ValidationField>
              <b-form-checkbox v-model="unlimitedWillNotReleaseDroppableGames" switch role="switch" aria-describedby="willNotReleaseDroppableGames-description">Unlimited</b-form-checkbox>
            </div>
          </div>
        </div>
        <div class="col-12 col-md-4">
          <div class="drop-limit bg-secondary" role="group" aria-labelledby="unrestrictedReleaseStatusDroppableGames-label">
            <label id="unrestrictedReleaseStatusDroppableGames-label" for="unrestrictedReleaseStatusDroppableGames" class="form-label">Any Unreleased</label>
            <p id="unrestrictedReleaseStatusDroppableGames-description" class="drop-limit-description">
              The number of games that can be dropped, <em>regardless of whether they are planned to release or not</em>.
            </p>
            <div class="drop-limit-controls">
              <ValidationField
                v-if="!unlimitedUnrestrictedReleaseStatusDroppableGames"
                v-slot="{ errors }"
                :model-value="unrestrictedReleaseStatusDroppableGames"
                name="Unrestricted Droppable Games"
                rules="required|max_value:100|integer">
                <input
                  id="unrestrictedReleaseStatusDroppableGames"
                  v-model="unrestrictedReleaseStatusDroppableGames"
                  name="Unrestricted Droppable Games"
                  type="number"
                  class="form-control drop-number"
                  aria-describedby="unrestrictedReleaseStatusDroppableGames-description unrestrictedReleaseStatusDroppableGames-error" />
                <span id="unrestrictedReleaseStatusDroppableGames-error" class="text-danger drop-limit-error">{{ errors[0] }}</span>
              </ValidationField>
              <b-form-checkbox v-model="unlimitedUnrestrictedReleaseStatusDroppableGames" switch role="switch" aria-describedby="unrestrictedReleaseStatusDroppableGames-description"
                >Unlimited</b-form-checkbox
              >
            </div>
          </div>
        </div>
      </div>
      <div>
        <b-form-checkbox v-model="dropOnlyDraftGames">
          <span class="checkbox-label">Only allow drafted to be dropped</span>
          <p>If this is checked, pickup games will not be droppable, no matter what the above settings are. Counter picks are never droppable.</p>
        </b-form-checkbox>
      </div>
      <div>
        <b-form-checkbox v-model="grantSuperDrops">
          <span class="checkbox-label">Enable Super Drops</span>
          <p>
            Super drops allow players to drop a single game, with no conditions. For example, you can drop a game that already came out and scored poorly, or you can drop a counter pick that scored
            very well. While league managers can always manually grant a player a super drop, if you choose this option, players that are doing poorly in the league will be given one automatically.
            For more details,
            <a href="/faq#dropping-games" target="_blank">click here.</a>
          </p>
        </b-form-checkbox>
      </div>
      <div>
        <b-form-checkbox v-model="counterPicksBlockDrops">
          <span class="checkbox-label">Counter Picks Block Drops</span>
          <p>If this is checked, counter picking a game will prevent the original player from dropping the game.</p>
        </b-form-checkbox>
      </div>
    </section>

    <section class="topic-break">
      <h2>Eligibility Settings</h2>
      <div class="alert alert-info">
        <p>
          These options let you choose what games are available in your league. These settings can be overridden on a game by game basis, and I recommend you lean towards being more restrictive, and
          allow specific exemptions if your entire league decides on one. The default options are the recommended settings.
        </p>
        <p>All games have a number of tags associated with them. If you place a tag in the "Banned" column, any game with that tag will not be selectable.</p>
      </div>
      <leagueTagSelector v-model="tags"></leagueTagSelector>
    </section>

    <section class="topic-break">
      <h2>Special Game Slots</h2>
      <div class="alert alert-info">
        <p>You can use this setting to have certain slots in every player's lineup require certain tags, overriding the rules chosen above.</p>
        <p>
          You can read more in the
          <a href="/faq#drafting" target="_blank">FAQ.</a>, but for example, you can choose to ban 'Yearly Installments' above, but here, specify that one slot
          <em>must</em>
          be a yearly installment. Then, every player must have exactly one 'Yearly Installment'.
        </p>
      </div>
      <specialGameSlotSelector v-model="specialGameSlots"></specialGameSlotSelector>
    </section>

    <section class="topic-break">
      <h2>
        <button v-b-toggle.advanced-settings-collapse type="button" class="collapse-toggle">
          Advanced Settings
          <span class="collapse-opened"><font-awesome-icon icon="caret-down" /></span>
          <span class="collapse-closed"><font-awesome-icon icon="caret-left" /></span>
        </button>
      </h2>
      <b-collapse id="advanced-settings-collapse">
        <div class="alert alert-info">We recommend you keep these settings to the default options.</div>
        <div class="mb-3">
          <label for="scoringSystem" class="form-label">90+ Points Rule</label>
          <b-form-select id="scoringSystem" v-model="scoringSystem" :options="possibleLeagueOptions.scoringSystems"></b-form-select>
          <p>
            This option controls how many fantasy points each critic score point over 90 counts as. To be truthful, any option other than 1 is a bit of a "legacy feature", and I'd recommend you stick
            with 1.
          </p>
        </div>
        <div class="mb-3">
          <label for="tiebreakSystem" class="form-label">Tiebreak System</label>
          <b-form-select id="tiebreakSystem" v-model="tiebreakSystem" :options="possibleLeagueOptions.tiebreakSystems"></b-form-select>
          <p>This setting handles how ties on bids are handled. We recommend you stick with 'Lowest Projected Points', as it keeps leagues more competitive.</p>
        </div>
        <div class="mb-3">
          <label for="releaseSystem" class="form-label">Game Release Rule</label>
          <b-form-select id="releaseSystem" v-model="releaseSystem" :options="possibleLeagueOptions.releaseSystems"></b-form-select>
          <p>
            This setting handles whether or not a game must be officially released in order to get points. By default, they do. However, recently, more and more games have had "strange" release
            situations such as
            <em>Overwatch 2</em>
            and
            <em>Multiversus</em>. This option will allow a player to get points as soon as a game has an OpenCritic score, regardless of its release status. This also means that Early Access games
            <em>will</em>
            count for points while they are in early access.
          </p>
        </div>
        <div class="mb-3">
          <label for="ineligibleGameSystem" class="form-label">Handling of Ineligible Games on Roster</label>
          <b-form-select id="ineligibleGameSystem" v-model="ineligibleGameSystem" :options="possibleLeagueOptions.ineligibleGameSystems"></b-form-select>
          <p>
            Controls how the league treats standard games on a roster that are ineligible under the league tag rules. This can happen in a couple of ways, but the most common is if a game's tags
            change after a player already has it. "Case by Case Basis" is effectively a legacy mode that's here as a default because this option is new. The other options all clarify exactly how an
            ineligible game is to be treated if a player wants to drop it. If you choose one of the options that allows it to be dropped, it will be droppable
            <em>even after release,</em>
            as it could never score points for the player anyway. Also note that if you choose "Droppable As Will Release", and the game is both ineligible
            <strong>and</strong>
            it will not release, then the game will be droppable as "Will Not Release". The system is always going to give the player the most lenient drop option available.
          </p>
        </div>
        <div class="mb-3">
          <label for="counterPickDeadline" class="form-label">Counter Pick Deadline</label>
          <dateInput id="counterPickDeadline" v-model="counterPickDeadline" />
          <p>
            After this date, a game without a confirmed release date can no longer be counter picked. This is only relevant if your league has "pickup counter picks". The intention for this is to
            prevent players from waiting until the very end of the year to counter pick a game that is almost certain to not release this year.
          </p>
          <p>A 'confirmed release date' means a single date, like "December 12th, 2022". A release date of "2022" does not count.</p>
          <p>If you set this to December 31st, it will effectively have no relevance.</p>
        </div>
        <div class="mb-3">
          <label for="mightReleaseDroppableDate" class="form-label">Might Release Droppable Date</label>
          <div class="clearable-date">
            <dateInput id="mightReleaseDroppableDate" v-model="mightReleaseDroppableDate" />
            <b-button variant="warning" size="sm" @click="mightReleaseDroppableDate = undefined">Clear</b-button>
          </div>

          <p>If you enable this option, then after this date, a game that is considered "might release" will be treated like a "will not release" game for dropping and counter picking purposes.</p>
          <p>"Might Release" means a game with a release date like "TBA". If a game has a non-specific {{ year }} date, then it will still be counted as "Will Release" for {{ year }}.</p>
          <p>In more technical terms, this is based on the "Maximum Release Date" that you can see on the Master Game page.</p>
        </div>
        <div>
          <b-form-checkbox v-model="allowMoveIntoIneligible">
            <span class="checkbox-label">Allow games to be moved into ineligible slots</span>
            <p>Usually, you cannot intentionally move a game into a slot it is not eligible for. If you want to play with custom rules like having a "bench", then you'll need to enable this.</p>
          </b-form-checkbox>
        </div>
      </b-collapse>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import type { RouteLocationRaw } from 'vue-router';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computeSpecialSlots, type ExperienceLevel, type GameMode } from '@/utilities/leagueCreationPresets';
import { counterPicksLimit } from '@/utilities/leagueSettingsValidation';
import DateInput from '@/components/generic/dateInput.vue';
import LeagueTagSelector from '@/components/leagueSettings/leagueTagSelector.vue';
import SpecialGameSlotSelector from '@/components/leagueSettings/specialGameSlotSelector.vue';

const SECRET_BIDDING = 'SecretBidding';

// Not a pickup system of its own - just the first-level answer that opens the counter pick question below it.
const PUBLIC_BIDDING = 'PublicBidding';

// The pickup systems that count as public bidding, labelled by how they treat counter picks rather than by their full
// readable names, which all start with "Public Bidding" and read badly as answers to a question about counter picks.
const COUNTER_PICK_HANDLING_OPTIONS: { value: string; text: string }[] = [
  { value: 'SemiPublicBidding', text: 'Public Counter Picks' },
  { value: 'SemiPublicBiddingSecretCounterPicks', text: 'Secret Counter Picks' },
  { value: 'SemiPublicBiddingSemiPublicCounterPicks', text: 'Semi-Public Counter Picks' }
];

const DEFAULT_COUNTER_PICK_HANDLING = 'SemiPublicBiddingSecretCounterPicks';

function computeModelValue<K extends keyof LeagueYearSettingsRequest>(key: K) {
  return {
    get(this: { modelValue: LeagueYearSettingsRequest }): LeagueYearSettingsRequest[K] {
      return this.modelValue[key];
    },
    set(this: { updateModelValue(changes: Partial<LeagueYearSettingsRequest>): void }, value: LeagueYearSettingsRequest[K]): void {
      const changes: Partial<LeagueYearSettingsRequest> = {};
      changes[key] = value;
      this.updateModelValue(changes);
    }
  };
}

interface LeagueYearSettingsData {
  lastCounterPickHandling: string;
}

export default defineComponent({
  components: {
    DateInput,
    LeagueTagSelector,
    SpecialGameSlotSelector
  },
  setup() {
    const biddingModeOptions: { value: string; text: string }[] = [
      { value: SECRET_BIDDING, text: 'Secret Bidding' },
      { value: PUBLIC_BIDDING, text: 'Public Bidding' }
    ];

    return { biddingModeOptions };
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    year: { type: Number, required: true },
    editMode: { type: Boolean },
    freshSettings: { type: Boolean, required: true },
    isMultiDraft: { type: Boolean, default: false },
    leagueId: { type: String as PropType<string | null>, default: null },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    experienceLevel: { type: String as PropType<ExperienceLevel>, default: 'Standard' }
  },
  emits: {
    'update:modelValue': (_value: LeagueYearSettingsRequest) => true
  },
  data(): LeagueYearSettingsData {
    let lastCounterPickHandling = DEFAULT_COUNTER_PICK_HANDLING;
    if (this.modelValue.pickupSystem !== SECRET_BIDDING) {
      lastCounterPickHandling = this.modelValue.pickupSystem;
    }

    return {
      // Remembered so that toggling to secret bidding and back doesn't silently discard the counter pick choice.
      lastCounterPickHandling: lastCounterPickHandling
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    allowMoveIntoIneligible: computeModelValue('allowMoveIntoIneligible'),
    bidsOnlyBeforeNextScheduledDraft: computeModelValue('bidsOnlyBeforeNextScheduledDraft'),
    counterPickDeadline: computeModelValue('counterPickDeadline'),
    counterPicks: computeModelValue('counterPicks'),
    counterPicksBlockDrops: computeModelValue('counterPicksBlockDrops'),
    dropOnlyDraftGames: computeModelValue('dropOnlyDraftGames'),
    enableBids: computeModelValue('enableBids'),
    grantSuperDrops: computeModelValue('grantSuperDrops'),
    ineligibleGameSystem: computeModelValue('ineligibleGameSystem'),
    mightReleaseDroppableDate: computeModelValue('mightReleaseDroppableDate'),
    minimumBidAmount: computeModelValue('minimumBidAmount'),
    releaseSystem: computeModelValue('releaseSystem'),
    scoringSystem: computeModelValue('scoringSystem'),
    specialGameSlots: computeModelValue('specialGameSlots'),
    tags: computeModelValue('tags'),
    tiebreakSystem: computeModelValue('tiebreakSystem'),
    tradingSystem: computeModelValue('tradingSystem'),
    pickupSystem: computeModelValue('pickupSystem'),
    unlimitedUnrestrictedReleaseStatusDroppableGames: computeModelValue('unlimitedUnrestrictedReleaseStatusDroppableGames'),
    unlimitedWillNotReleaseDroppableGames: computeModelValue('unlimitedWillNotReleaseDroppableGames'),
    unlimitedWillReleaseDroppableGames: computeModelValue('unlimitedWillReleaseDroppableGames'),
    unrestrictedReleaseStatusDroppableGames: computeModelValue('unrestrictedReleaseStatusDroppableGames'),
    willNotReleaseDroppableGames: computeModelValue('willNotReleaseDroppableGames'),
    willReleaseDroppableGames: computeModelValue('willReleaseDroppableGames'),
    standardGames: {
      get(): number {
        return this.modelValue.standardGames;
      },
      set(standardGames: number) {
        // Changing the number of standard games needs to update the special slots, so we do that here.
        // It's important that we change both of these fields in one call to the updateModelValue function, or else the second call to updateModelValue would undo the first
        const changes: Partial<LeagueYearSettingsRequest> = { standardGames };
        if (this.freshSettings && standardGames && standardGames <= 50) {
          changes.specialGameSlots = computeSpecialSlots(standardGames, this.experienceLevel);
        }
        this.updateModelValue(changes);
      }
    },
    counterPickHandlingOptions(): { value: string; text: string }[] {
      const availableSystems = new Set((this.possibleLeagueOptions?.pickupSystems ?? []).map((x) => x.value));
      return COUNTER_PICK_HANDLING_OPTIONS.filter((option) => availableSystems.has(option.value));
    },
    publicBiddingSelected(): boolean {
      return this.biddingMode === PUBLIC_BIDDING;
    },
    // The two selects are a presentation of one underlying setting - pickupSystem is still the only thing sent to the server.
    biddingMode: {
      get(): string {
        return this.pickupSystem === SECRET_BIDDING ? SECRET_BIDDING : PUBLIC_BIDDING;
      },
      set(mode: string) {
        this.pickupSystem = mode === SECRET_BIDDING ? SECRET_BIDDING : this.lastCounterPickHandling;
      }
    },
    counterPickHandling: {
      get(): string {
        return this.pickupSystem;
      },
      set(pickupSystem: string) {
        this.lastCounterPickHandling = pickupSystem;
        this.pickupSystem = pickupSystem;
      }
    },
    isStandardLeague(): boolean {
      return this.gameMode === 'Standard' && !this.isMultiDraft;
    },
    manageDraftsRoute(): RouteLocationRaw | null {
      if (!this.leagueId) {
        return null;
      }
      return { name: 'manageDrafts', params: { leagueid: this.leagueId, year: this.year } };
    }
  },
  watch: {
    gameMode(newMode: GameMode) {
      if (newMode === 'One Shot') {
        this.enableBids = false;
      } else if (this.isStandardLeague) {
        this.enableBids = true;
      }
    },
    isMultiDraft(isMultiDraft: boolean) {
      if (isMultiDraft) {
        return;
      }
      if (this.gameMode === 'Standard') {
        this.enableBids = true;
      }
    }
  },
  created() {
    if (this.isStandardLeague && !this.enableBids) {
      this.enableBids = true;
    }
  },
  methods: {
    counterPicksLimit,
    updateModelValue(changes: Partial<LeagueYearSettingsRequest>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    }
  }
});
</script>
<style scoped>
.checkbox-label {
  padding-left: 25px;
}

label {
  font-size: 18px;
}

.collapse-toggle {
  padding: 0;
  border: 0;
  background: none;
  font: inherit;
  color: inherit;
  text-align: inherit;
}

.drop-limit {
  display: flex;
  flex-direction: column;
  height: 100%;
  padding: 0.75rem 1rem;
  border-radius: 10px;
}

.drop-limit-description {
  flex-grow: 1;
}

.drop-limit-controls {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.25rem 1rem;
  min-height: calc(1.5em + 0.75rem + 2 * var(--bs-border-width));
}

.drop-number {
  width: 100px;
}

.drop-limit-error {
  flex-basis: 100%;
}

.drop-limit-error:empty {
  display: none;
}

.clearable-date {
  display: flex;
  gap: 5px;
}

.counter-pick-handling-description {
  margin-top: 10px;
}
</style>
