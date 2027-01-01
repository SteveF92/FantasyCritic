<template>
  <div>
    <section>
      <h2>Bidding Settings</h2>

      <div v-if="showBidToggles">
        <b-form-checkbox v-model="enableBids">
          <span class="checkbox-label">Enable Bids</span>
          <p>Allow players to bid on pickup games after the draft.</p>
        </b-form-checkbox>
      </div>

      <template v-if="enableBids">
        <explainerBox v-if="!editMode">
          <p>
            This is probably the most consequential choice for your league. Select either bidding system for a description of each. Further details are available on the
            <a href="/faq#bidding-system" target="_blank">FAQ page</a>.
          </p>
          <p>
            With either setting, you can think about this very similarly to Free Agency Acquisition Budget (FAAB) rules in fantasy football. Essentially, any player that is interested in a game will
            place a "bid" for the game, using some of their available budget. Every player starts the year with $100 of budget. Then, on Saturday evenings at 8PM Eastern, the system will process those
            bids. The top bidder for any given game will receive the game and spend the money that they bid. The other players keep their money but do not get the game.
          </p>
          <p>The settings below control if/how those bids are revealed to the other players in the league.</p>
        </explainerBox>

        <optionCards v-model="biddingMode" :options="biddingModeOptions" label="Bidding System">
          <explainerBox>
            <template v-if="!publicBiddingSelected">
              <p>With the "Secret Bidding" system, all bids are completely hidden from other players until they are processed on Saturday night. This matches standard Fantasy Football FAAB rules.</p>
            </template>
            <template v-else>
              <p>
                The 'public' bidding system is very similar to the standard 'secret' system, with one critical difference. The week is divided into two sections - the 'secret' section, and the
                'public' section. From Saturday night, after the previous week of bids process, until Thursday night at 8PM Eastern, all bids are made privately, just like they are in the standard
                system.
              </p>

              <p>
                Then, on Thursday at 8PM, the names of all of the games that have active bids are made public to the rest of your league. The names of the players and the amounts being bid are not
                revealed, only the names of the games. From this point until bids process at 8PM on Saturday, players can edit the dollar amounts on the bids they have already made, or bid on a game
                that someone else has bid on that they haven't. However, players are
                <strong>not</strong>
                allowed to bid for a game that no one is currently bidding on. Additionally, any bids placed
                <em>before</em>
                the bids are revealed
                <strong>cannot</strong>
                be cancelled once they are revealed. However, a bid that was placed
                <em>during</em>
                the public bidding window
                <strong>can</strong>
                be cancelled.
              </p>

              <p>The intention of this system is to help prevent one "highly tuned in" player from dominating a league by always being the first to know about new games.</p>
            </template>
          </explainerBox>
        </optionCards>

        <optionCards v-if="publicBiddingSelected" v-model="counterPickHandling" :options="counterPickHandlingOptions" label="Counter Pick Bids">
          <explainerBox>
            <p v-if="counterPickHandling === 'SemiPublicBidding'">
              Counter Pick bids are made visible on Thursday just like standard bids. After that point, further counter pick bids can only be placed on those games.
            </p>
            <p v-else-if="counterPickHandling === 'SemiPublicBiddingSecretCounterPicks'">Counter Pick bids are exempt from the public bidding system and remain secret throughout the week.</p>
            <p v-else-if="counterPickHandling === 'SemiPublicBiddingSemiPublicCounterPicks'">
              A middle ground between the previous two options. On Thursday, if at least one counter pick bid was placed, then that will be announced, and players can continue placing counter pick
              bids until the bids process. If no counter pick bids are placed before the Thursday reveal, then no counter pick bids can be placed for the rest of the week until bids process on
              Saturday night.
            </p>
          </explainerBox>
        </optionCards>

        <div class="mb-3">
          <label for="minimumBidAmount" class="form-label">Minimum Bid Amount</label>
          <ValidationField v-slot="{ errors }" :model-value="minimumBidAmount" name="Minimum Bid Amount" rules="required|min_value:0|max_value:100|integer">
            <input id="minimumBidAmount" v-model="minimumBidAmount" name="Minimum Bid Amount" type="number" class="form-control number-input" aria-describedby="minimumBidAmount-error" />
            <span id="minimumBidAmount-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
          <p>The minimum dollar amount that a player can bid on a game. The default is $0. A minimum of $1 is probably the best option other than zero, and I don't recommend going above $10.</p>
        </div>
      </template>
      <explainerBox v-else-if="!showBidToggles">
        <p>You have chosen to disable bidding for this league. To see these options, enable bidding on the Draft options page.</p>
      </explainerBox>

      <div v-if="showBidToggles && isMultiDraft && enableBids" class="mb-3">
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
      <explainerBox>
        <p>
          If you like, you can allow players to drop a game before it releases. These settings allow you to choose how many such games can be dropped, if any. You can customize how many games are
          droppable after the game is confirmed to be delayed, as well as how many are droppable that are still scheduled to release.
        </p>
        <p>You can also use the "Any Unreleased" setting, which applies to all unreleased games, delayed or not.</p>
        <p>
          Drops are processed in the same cycle as bids, and are processed right before the bids are. That means you can drop a game and immediately replace it with a new bid within the same week,
          provided that your league allows bidding.
        </p>
        <p>
          For more details, check out the
          <a href="/faq#dropping-games" target="_blank">FAQ.</a>
        </p>
      </explainerBox>
      <explainerBox v-if="dropsNeedLaterDrafts">
        <p>
          In a Multi Draft league with drops but without bids, the intention is for players who have dropped a game to be able to fill in the holes in their roster in later drafts. The site will
          remind you of situations like this before you start your drafts later in the season, so it can be handled appropriately.
        </p>
      </explainerBox>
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
                rules="required|min_value:0|max_value:100|integer">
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
                rules="required|min_value:0|max_value:100|integer">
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
                rules="required|min_value:0|max_value:100|integer">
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
          <span class="checkbox-label">Only allow drafted games to be dropped</span>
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
      <optionCards v-model="tradingSystem" :options="tradingSystemOptions" label="Trade Settings" hide-label></optionCards>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { modelValueFields } from '@/utilities/modelValueFields';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';

const SECRET_BIDDING = 'SecretBidding';

// Not a pickup system of its own - just the first-level answer that opens the counter pick question below it.
const PUBLIC_BIDDING = 'PublicBidding';

// The pickup systems that count as public bidding, labelled by how they treat counter picks rather than by their full
// readable names, which all start with "Public Bidding" and read badly as answers to a question about counter picks.
const COUNTER_PICK_HANDLING_OPTIONS: OptionCard<string>[] = [
  { value: 'SemiPublicBidding', title: 'Public Counter Picks', icon: 'bullhorn' },
  { value: 'SemiPublicBiddingSecretCounterPicks', title: 'Secret Counter Picks', icon: 'user-secret' },
  { value: 'SemiPublicBiddingSemiPublicCounterPicks', title: 'Semi-Public Counter Picks', icon: 'ghost' }
];

const DEFAULT_COUNTER_PICK_HANDLING = 'SemiPublicBiddingSecretCounterPicks';

const settingsField = modelValueFields<LeagueYearSettingsRequest>();

type UnlimitedField = 'unlimitedWillReleaseDroppableGames' | 'unlimitedWillNotReleaseDroppableGames' | 'unlimitedUnrestrictedReleaseStatusDroppableGames';
type LimitField = 'willReleaseDroppableGames' | 'willNotReleaseDroppableGames' | 'unrestrictedReleaseStatusDroppableGames';

// Turning Unlimited on hides the limit, which is still sent, so one that was left empty or invalid goes to 0.
function unlimitedField(unlimited: UnlimitedField, limit: LimitField) {
  return {
    get(this: { modelValue: LeagueYearSettingsRequest }): boolean {
      return this.modelValue[unlimited];
    },
    set(this: { modelValue: LeagueYearSettingsRequest; updateModelValue(changes: Partial<LeagueYearSettingsRequest>): void }, value: boolean): void {
      const current = this.modelValue[limit];
      const limitIsValid = Number.isInteger(current) && current >= 0 && current <= 100;
      const changes: Partial<LeagueYearSettingsRequest> = {};
      changes[unlimited] = value;
      if (value && !limitIsValid) {
        changes[limit] = 0;
      }
      this.updateModelValue(changes);
    }
  };
}

interface LeagueInSeasonSettingsData {
  lastCounterPickHandling: string;
}

export default defineComponent({
  components: {
    ExplainerBox,
    OptionCards
  },
  setup() {
    const biddingModeOptions: OptionCard<string>[] = [
      { value: SECRET_BIDDING, title: 'Secret Bidding', icon: 'user-secret' },
      { value: PUBLIC_BIDDING, title: 'Public Bidding', icon: 'bullhorn' }
    ];
    const tradingSystemOptions: OptionCard<string>[] = [
      { value: 'NoTrades', title: 'No Trades', icon: 'ban', description: 'Trades are disabled for the league.' },
      {
        value: 'Standard',
        title: 'Standard',
        icon: 'handshake',
        description:
          'Trade proposals are visible to the league as soon as they are proposed. Other league members can see active proposals, and public trade notifications can be sent to Discord if the league has Discord integration enabled.'
      },
      {
        value: 'PrivateUntilAccepted',
        title: 'Private Until Accepted',
        icon: 'envelope',
        description:
          'New proposals are visible only to the two players involved. If the counterparty accepts the trade, it becomes visible to the rest of the league for the normal review and voting process. Proposals that are rescinded, rejected, or expire before being accepted stay private and do not appear in trade history.'
      }
    ];

    return { biddingModeOptions, tradingSystemOptions };
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    isMultiDraft: { type: Boolean, default: false },
    editMode: { type: Boolean, default: false },
    // The create pages ask whether a multi-draft league has bids on the Draft step instead.
    showBidToggles: { type: Boolean, default: true },
    // What the league has saved. Turning bids off hides these settings, so they go back to it.
    savedBidSettings: { type: Object as PropType<Pick<LeagueYearSettingsRequest, 'minimumBidAmount' | 'pickupSystem'>>, default: undefined }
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
    enableBids: {
      get(): boolean {
        return this.modelValue.enableBids;
      },
      set(enableBids: boolean) {
        if (enableBids || !this.savedBidSettings) {
          this.updateModelValue({ enableBids });
          return;
        }
        const { minimumBidAmount, pickupSystem } = this.savedBidSettings;
        this.updateModelValue({ enableBids, minimumBidAmount, pickupSystem });
      }
    },
    grantSuperDrops: settingsField('grantSuperDrops'),
    minimumBidAmount: settingsField('minimumBidAmount'),
    tradingSystem: settingsField('tradingSystem'),
    pickupSystem: settingsField('pickupSystem'),
    unlimitedUnrestrictedReleaseStatusDroppableGames: unlimitedField('unlimitedUnrestrictedReleaseStatusDroppableGames', 'unrestrictedReleaseStatusDroppableGames'),
    unlimitedWillNotReleaseDroppableGames: unlimitedField('unlimitedWillNotReleaseDroppableGames', 'willNotReleaseDroppableGames'),
    unlimitedWillReleaseDroppableGames: unlimitedField('unlimitedWillReleaseDroppableGames', 'willReleaseDroppableGames'),
    unrestrictedReleaseStatusDroppableGames: settingsField('unrestrictedReleaseStatusDroppableGames'),
    willNotReleaseDroppableGames: settingsField('willNotReleaseDroppableGames'),
    willReleaseDroppableGames: settingsField('willReleaseDroppableGames'),
    counterPickHandlingOptions(): OptionCard<string>[] {
      const availableSystems = new Set((this.possibleLeagueOptions?.pickupSystems ?? []).map((x) => x.value));
      return COUNTER_PICK_HANDLING_OPTIONS.filter((option) => availableSystems.has(option.value));
    },
    publicBiddingSelected(): boolean {
      return this.biddingMode === PUBLIC_BIDDING;
    },
    // The two sets of cards are a presentation of one underlying setting - pickupSystem is still the only thing sent to the server.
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
    // Without bids, a dropped game in a multi-draft league is only replaced if the manager raises a later draft's games.
    dropsNeedLaterDrafts(): boolean {
      const anyDrops =
        this.unlimitedWillReleaseDroppableGames ||
        this.unlimitedWillNotReleaseDroppableGames ||
        this.unlimitedUnrestrictedReleaseStatusDroppableGames ||
        this.willReleaseDroppableGames > 0 ||
        this.willNotReleaseDroppableGames > 0 ||
        this.unrestrictedReleaseStatusDroppableGames > 0;
      return this.isMultiDraft && !this.enableBids && anyDrops;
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
</style>
