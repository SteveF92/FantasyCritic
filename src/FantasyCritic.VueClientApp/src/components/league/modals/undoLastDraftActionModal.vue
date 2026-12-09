<template>
  <responsiveModal id="undo-last-draft-action-modal" ref="modal" title="Undo Last Drafted Game" no-footer @show="clearData">
    <form @submit.prevent="undoLastDraftAction">
      <p>
        Do you wish to undo the last draft action? This will remove the game that was added most recently from its publisher. If the last publisher's turn was skipped, this will revert the draft to
        their turn. Only do this if there was a mistake.
      </p>
      <b-button type="submit" variant="danger" class="w-100" :disabled="submit.isBusy || undone">Undo Last Drafted Game</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type UndoLastDraftActionRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface UndoLastDraftActionModalData {
  // So a second click as the modal closes doesn't undo another pick.
  undone: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): UndoLastDraftActionModalData {
    return {
      undone: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'activeDraft'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async undoLastDraftAction(): Promise<void> {
      if (!this.activeDraft || this.submit.isBusy || this.undone) {
        return;
      }

      const request: UndoLastDraftActionRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        draftID: this.activeDraft.draftID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.undoLastDraftAction(request), 'Something went wrong when undoing the last draft action.');
      if (!result.ok) {
        return;
      }

      this.undone = true;
      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Last action was undone.');
    },
    clearData(): void {
      this.undone = false;
      this.submit.reset();
    }
  }
});
</script>
