<template>
  <div v-show="gameMode !== 'One Shot'">
    <section class="topic-break">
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

      <div v-if="showBidsOnlyBeforeNextScheduledDraft && isMultiDraft && enableBids" class="mb-3">
        <b-form-checkbox v-model="bidsOnlyBeforeNextScheduledDraft">
          <span class="checkbox-label">Only allow bids for games that release before the next scheduled draft</span>
          <p>
            When enabled, bids can only be placed on games whose maximum known release date falls before your next draft's scheduled date. This ensures the bidding system is used only for games that
            no one will have a chance to draft.
          </p>
        </b-form-checkbox>
      </div>
    </section>

    <section class="topic-break">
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
      <h2>Trade Settings</h2>
      <label for="tradingSystem" class="form-label">Trading System</label>
      <b-form-select id="tradingSystem" v-model="tradingSystem" :options="possibleLeagueOptions.tradingSystems"></b-form-select>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import type { GameMode } from '@/utilities/leagueCreationPresets';
import { modelValueFields } from '@/utilities/modelValueFields';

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

const settingsField = modelValueFields<LeagueYearSettingsRequest>();

interface LeagueInSeasonSettingsData {
  lastCounterPickHandling: string;
}

export default defineComponent({
  setup() {
    const biddingModeOptions: { value: string; text: string }[] = [
      { value: SECRET_BIDDING, text: 'Secret Bidding' },
      { value: PUBLIC_BIDDING, text: 'Public Bidding' }
    ];

    return { biddingModeOptions };
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    isMultiDraft: { type: Boolean, default: false },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    showBidsOnlyBeforeNextScheduledDraft: { type: Boolean, default: true }
  },
  emits: {
    'update:modelValue': (_value: LeagueYearSettingsRequest) => true
  },
  data(): LeagueInSeasonSettingsData {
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
    bidsOnlyBeforeNextScheduledDraft: settingsField('bidsOnlyBeforeNextScheduledDraft'),
    counterPicksBlockDrops: settingsField('counterPicksBlockDrops'),
    dropOnlyDraftGames: settingsField('dropOnlyDraftGames'),
    enableBids: settingsField('enableBids'),
    grantSuperDrops: settingsField('grantSuperDrops'),
    minimumBidAmount: settingsField('minimumBidAmount'),
    tradingSystem: settingsField('tradingSystem'),
    pickupSystem: settingsField('pickupSystem'),
    unlimitedUnrestrictedReleaseStatusDroppableGames: settingsField('unlimitedUnrestrictedReleaseStatusDroppableGames'),
    unlimitedWillNotReleaseDroppableGames: settingsField('unlimitedWillNotReleaseDroppableGames'),
    unlimitedWillReleaseDroppableGames: settingsField('unlimitedWillReleaseDroppableGames'),
    unrestrictedReleaseStatusDroppableGames: settingsField('unrestrictedReleaseStatusDroppableGames'),
    willNotReleaseDroppableGames: settingsField('willNotReleaseDroppableGames'),
    willReleaseDroppableGames: settingsField('willReleaseDroppableGames'),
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

.counter-pick-handling-description {
  margin-top: 10px;
}
</style>
