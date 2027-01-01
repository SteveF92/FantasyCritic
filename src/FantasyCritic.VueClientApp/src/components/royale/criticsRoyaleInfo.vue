<template>
  <div>
    <section>
      <h2>What is Critics Royale?</h2>
      <div class="text-well">
        <p>
          Critics Royale is an alternate way to play Fantasy Critic - no league required. Every quarter, you can create a publisher that will compete against the entire site. Instead of drafting,
          you're given a 'budget' which you will use to buy games that you believe will score well during that quarter. Your goal is to spend that money wisely and put together the best lineup of
          games that you can.
        </p>
      </div>
    </section>

    <section v-if="is2027Plus">
      <h2>Changes for 2027!</h2>
      <div class="text-well">
        <p>We are continuing to refine the rule set for Critic's Royale. Here's a list of this quarter's changes.</p>
        <ul>
          <li>Games that score over 90 on Open Critic now only give 1 point per point over 90.</li>
          <li>Ad budget is back to giving a 10% boost per dollar. You can only put up to $5 in budget on a given game, for a total possible boost of 50%.</li>
          <li>Expansion Packs are now banned, and Remakes are now allowed.</li>
        </ul>
      </div>
    </section>

    <section v-if="is2026Q3Q4 || is2027Plus">
      <h2>How's it work?</h2>
      <div class="text-well">
        <p>
          You'll be given a $100 "budget" with which to "buy" games to add them to your roster. There is a roster limit of 15 games per quarter. Each game's price is set based upon how popular it is
          on the site. When the game releases, you get points using the same system as the regular Fantasy Critic leagues. You can also boost your points by setting an "advertising budget" for a game
          before it comes out. More on that below.
        </p>
        <p>
          If you lose confidence in a game, you can choose to "sell" it, and get back half of what you paid for it (plus any advertising budget you assigned). If a game is confirmed to not release in
          the quarter, you get back 75% of what you paid. If a game is deemed ineligible in Royale, you get a full refund. You can't sell a game that has come out, or one that has reviews already.
        </p>
        <p>There is also a 10 minute "regret window" after purchasing a game during which you can sell it back for exactly what you paid.</p>
      </div>
    </section>
    <section v-if="is2026Q1Q2">
      <h2>How's it work?</h2>
      <div class="text-well">
        <p>
          You'll be given a $100 "budget" with which to "buy" games to add them to your roster. There is a roster limit of 15 games per quarter. Each game's price is set based upon how popular it is
          on the site. When the game releases, you get points using the same system as the regular Fantasy Critic leagues. You can also boost your points by setting an "advertising budget" for a game
          before it comes out. More on that below.
        </p>
        <p>
          If you lose confidence in a game, you can choose to "sell" it, and get back half of the current sell price of the game. If a game is confirmed to not release in the quarter, you get back 75%
          of the current value. You can't sell a game that has come out, or one that has reviews already.
        </p>
      </div>
    </section>
    <section v-if="isPre2026">
      <h2>How's it work?</h2>
      <div class="text-well">
        <p>
          You'll be given a $100 "budget" with which to "buy" games to add them to your roster. Each game's price is set based upon how popular it is on the site. When the game releases, you get
          points using the same system as the regular Fantasy Critic leagues. You can also boost your points by setting an "advertising budget" for a game before it comes out. More on that below.
        </p>
        <p>If you lose confidence in a game, you can choose to "sell" it, and get back half the money you spent on it. You can't sell a game that has come out, or one that has reviews already.</p>
      </div>
    </section>

    <section v-if="hasSecretRoster">
      <h2>Secret Roster Rule</h2>
      <div class="text-well">
        <p>Your games are hidden from other players until one of the following happens:</p>
        <ul>
          <li>The game gets a score from OpenCritic.</li>
          <li>The game releases.</li>
          <li>The game is delayed out of the quarter.</li>
          <li>The quarter ends.</li>
        </ul>
        <p>In other words, games can't be seen by other players until that game is not available for purchase anymore. The idea of this feature is to force every player to do their own research.</p>
      </div>
    </section>

    <section v-if="is2027Plus">
      <h2>What's an "advertising budget"?</h2>
      <div class="text-well">
        <p>
          You can choose to assign some of your budget (the same one you use to buy games) to boost the score you get for a game. Every
          <strong>$1</strong>
          assigned to a game will increase its points received by
          <strong>10%</strong>.
        </p>
        <p>
          For example, a game that receives a critic score of
          <strong>80</strong>
          usually gets you
          <strong>10</strong>
          points. But, with an advertising budget of
          <strong>$5</strong>, it will be boosted by <strong>50%</strong>, giving you
          <strong>15</strong>
          points. You don't need to spend even dollars to get a bonus, every cent counts.
        </p>
        <p>
          You can assign up to
          <strong>$5</strong>
          in budget to any single game. If a game has already been released or already has review scores, you can't change its advertising budget anymore.
        </p>
      </div>
    </section>
    <section v-if="is2026Q1Q2">
      <h2>What's an "advertising budget"?</h2>
      <div class="text-well">
        <p>
          You can choose to assign some of your budget (the same one you use to buy games) to boost the score you get for a game. Every
          <strong>$1</strong>
          assigned to a game will increase its points received by
          <strong>10%</strong>.
        </p>
        <p>
          For example, a game that receives a critic score of
          <strong>80</strong>
          usually gets you
          <strong>10</strong>
          points. But, with an advertising budget of
          <strong>$5</strong>, it will be boosted by <strong>50%</strong>, giving you
          <strong>15</strong>
          points. You don't need to spend even dollars to get a bonus, every cent counts.
        </p>
        <p>
          You can assign up to
          <strong>$10</strong>
          in budget to any single game. If a game has already been released or already has review scores, you can't change its advertising budget anymore.
        </p>
      </div>
    </section>
    <section v-if="is2026Q3Q4 || isPre2026">
      <h2>What's an "advertising budget"?</h2>
      <div class="text-well">
        <p>
          You can choose to assign some of your budget (the same one you use to buy games) to boost the score you get for a game. Every
          <strong>$1</strong>
          assigned to a game will increase its points received by
          <strong>5%</strong>.
        </p>
        <p>
          For example, a game that receives a critic score of
          <strong>80</strong>
          usually gets you
          <strong>10</strong>
          points. But, with an advertising budget of
          <strong>$5</strong>, it will be boosted by <strong>25%</strong>, giving you
          <strong>12.5</strong>
          points. You don't need to spend even dollars to get a bonus, every cent counts.
        </p>
        <p>
          You can assign up to
          <strong>$10</strong>
          in budget to any single game. If a game has already been released or already has review scores, you can't change its advertising budget anymore.
        </p>
      </div>
    </section>

    <section v-if="is2027Plus">
      <h2>What games are eligible?</h2>
      <div class="text-well">
        <p>The following tags are banned:</p>
        <p>
          <masterGameTagBadge tag-name="ExpansionPack"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PartialRemake"></masterGameTagBadge>
          <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
          <masterGameTagBadge tag-name="YearlyInstallment"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PlannedForEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="CurrentlyInEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Port"></masterGameTagBadge>
        </p>
        <p>
          You cannot purchase, sell, or change advertising budget on a game that will release in 7 days or less. This is to prevent people from taking games that are about to come out that may have
          reviews starting to come in. In the case of "Shadow Drops", if you purchased the game the day before the game was revealed, you can keep it, but if you purchase it the same day as the reveal
          + release, then it will be marked as ineligible once the release date is set correctly in the system.
        </p>
        <p>Additionally, you cannot buy a game that was recently added to the site until a normal bidding cycle has passed.</p>
      </div>
    </section>
    <section v-if="is2026Q3Q4">
      <h2>What games are eligible?</h2>
      <div class="text-well">
        <p>The following tags are banned:</p>
        <p>
          <masterGameTagBadge tag-name="Remake"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PartialRemake"></masterGameTagBadge>
          <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
          <masterGameTagBadge tag-name="YearlyInstallment"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PlannedForEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="CurrentlyInEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Port"></masterGameTagBadge>
        </p>
        <p>
          You cannot purchase, sell, or change advertising budget on a game that will release in 7 days or less. This is to prevent people from taking games that are about to come out that may have
          reviews starting to come in. In the case of "Shadow Drops", if you purchased the game the day before the game was revealed, you can keep it, but if you purchase it the same day as the reveal
          + release, then it will be marked as ineligible once the release date is set correctly in the system.
        </p>
        <p>Additionally, you cannot buy a game that was recently added to the site until a normal bidding cycle has passed.</p>
      </div>
    </section>
    <section v-if="is2026Q1Q2">
      <h2>What games are eligible?</h2>
      <div class="text-well">
        <p>The following tags are banned:</p>
        <p>
          <masterGameTagBadge tag-name="Remake"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PartialRemake"></masterGameTagBadge>
          <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
          <masterGameTagBadge tag-name="YearlyInstallment"></masterGameTagBadge>
          <masterGameTagBadge tag-name="PlannedForEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="CurrentlyInEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Port"></masterGameTagBadge>
        </p>
        <p>
          You cannot purchase, sell, or change advertising budget on a game that will release in 5 days or less. This is to prevent people from taking games that are about to come out that may have
          reviews starting to come in. In the case of "Shadow Drops", if you purchased the game the day before the game was revealed, you can keep it, but if you purchase it the same day as the reveal
          + release, then it will be marked as ineligible once the release date is set correctly in the system.
        </p>
      </div>
    </section>
    <section v-if="isPre2026">
      <h2>What games are eligible?</h2>
      <div class="text-well">
        <p>The following tags are banned:</p>
        <p>
          <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
          <masterGameTagBadge tag-name="YearlyInstallment"></masterGameTagBadge>
          <masterGameTagBadge tag-name="CurrentlyInEarlyAccess"></masterGameTagBadge>
          <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
          <masterGameTagBadge tag-name="Port"></masterGameTagBadge>
        </p>
        <p>
          Additionally, you cannot purchase a game that will release in 5 days or less. This is to prevent people from taking games that are about to come out that may have reviews starting to come
          in. In the case of "Shadow Drops", if you purchased the game the day before the game was revealed, you can keep it, but if you purchase it the same day as the reveal + release, then it will
          be marked as ineligible once the release date is set correctly in the system.
        </p>
      </div>
    </section>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { royale2022Q4FeatureSupported, royale2026Q3FeatureSupported, year2026FeatureSupported, year2027FeatureSupported, yearIs2026 } from '@/utilities/supportedYear';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  components: {
    MasterGameTagBadge
  },
  props: {
    year: { type: Number as PropType<number | null>, default: null },
    quarter: { type: Number as PropType<number | null>, default: null }
  },
  computed: {
    // Secret Roster Rule was introduced in Q4 2022
    hasSecretRoster(): boolean {
      return this.year !== null && royale2022Q4FeatureSupported(this.year, this.quarter);
    },
    isPre2026(): boolean {
      return this.year !== null && !year2026FeatureSupported(this.year);
    },
    is2026Q1Q2(): boolean {
      return this.year !== null && this.quarter !== null && year2026FeatureSupported(this.year) && !royale2026Q3FeatureSupported(this.year, this.quarter);
    },
    is2026Q3Q4(): boolean {
      return this.year !== null && yearIs2026(this.year) && royale2026Q3FeatureSupported(this.year, this.quarter);
    },
    is2027Plus(): boolean {
      return this.year !== null && year2027FeatureSupported(this.year);
    }
  }
});
</script>
