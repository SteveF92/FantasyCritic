<template>
  <VueDraggable
    :model-value="players"
    tag="ul"
    role="list"
    class="list-group assigned-players"
    :group="dragGroup"
    :disabled="locked || disabled || useDropdowns"
    :animation="150"
    :delay="150"
    :delay-on-touch-only="true"
    @update:model-value="$emit('update:players', $event)">
    <li v-for="player in players" :key="player.entryID" :data-user-id="player.userID" class="list-group-item" :class="{ draggable: !locked && !disabled && !useDropdowns }">
      <template v-if="useDropdowns && !locked">
        <label :for="selectID(player)" class="player-name">{{ player.displayName }}</label>
        <b-form-select :id="selectID(player)" :model-value="leagueId" :disabled="disabled" class="league-select" @update:model-value="movePlayer(player, $event)">
          <option :value="null">Unassigned</option>
          <option v-for="league in getPossibleLeagues(player)" :key="league.leagueID" :value="league.leagueID">{{ league.leagueName }}</option>
        </b-form-select>
      </template>
      <template v-else>
        <font-awesome-icon v-if="!locked" icon="bars" />
        <span class="player-name">{{ player.displayName }}</span>
      </template>
    </li>
  </VueDraggable>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { VueDraggable } from 'vue-draggable-plus';

import type { AssignedPlayer, LeagueAssignment } from '@/types/leagueAssignment';

// The players in one league, or in none. They're dragged from list to list or, with useDropdowns, each has a dropdown of the
// leagues.
export default defineComponent({
  components: {
    VueDraggable
  },
  props: {
    // Null is the players in no league.
    leagueId: { type: String as PropType<string | null>, default: null },
    players: { type: Array as PropType<AssignedPlayer[]>, required: true },
    leagues: { type: Array as PropType<LeagueAssignment[]>, required: true },
    locked: { type: Boolean, default: false },
    disabled: { type: Boolean, default: false },
    useDropdowns: { type: Boolean, default: false }
  },
  emits: {
    'update:players': (_players: AssignedPlayer[]) => true,
    move: (_player: AssignedPlayer, _toLeagueID: string | null) => true
  },
  computed: {
    dragGroup() {
      return {
        name: 'conference-players',
        // Someone in two leagues can't be dragged from one into the other.
        put: (_to: unknown, _from: unknown, dragged: HTMLElement): boolean => this.leagueId === null || !this.players.some((x) => x.userID === dragged.dataset.userId)
      };
    }
  },
  methods: {
    selectID(player: AssignedPlayer): string {
      return `assign-${player.entryID}`;
    },
    getPossibleLeagues(player: AssignedPlayer): LeagueAssignment[] {
      return this.leagues.filter((league) => league.leagueID === this.leagueId || (!league.locked && !league.players.some((x) => x.userID === player.userID)));
    },
    async movePlayer(player: AssignedPlayer, toLeagueID: unknown): Promise<void> {
      // The player leaves this list, and the focus with them, so it goes to whoever takes their place.
      const index = this.players.indexOf(player);
      const next = this.players[index + 1] ?? this.players[index - 1];
      this.$emit('move', player, toLeagueID as string | null);
      await this.$nextTick();
      if (next) {
        document.getElementById(this.selectID(next))?.focus({ preventScroll: true });
      }
    }
  }
});
</script>

<style scoped>
/* Room to drop someone into an empty list. */
.assigned-players {
  min-height: 2.5rem;
}

.list-group-item {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.375rem 0.625rem;
}

.draggable {
  cursor: grab;
}

.player-name {
  flex: 1 1 0;
  min-width: 0;
  overflow-wrap: anywhere;
  font-weight: normal;
}

.league-select {
  flex: 0 0 50%;
  width: 50%;
}
</style>
