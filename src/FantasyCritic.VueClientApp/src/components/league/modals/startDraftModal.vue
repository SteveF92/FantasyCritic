<template>
  <responsiveModal id="start-draft-modal" ref="modal" title="Start Drafting!" no-footer @show="submit.reset()">
    <form @submit.prevent="startDraft">
      <p>Warning! Once you start drafting, you can no longer add or remove players, and the draft order is locked in.</p>
      <p>However, if you need to, you can reset the draft by pressing the "Reset Draft" link in the sidebar. That will let you change your players/settings again.</p>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">Start Drafting!</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueManagerClient, type StartDraftRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  emits: {
    draftStarted: () => true
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    async startDraft(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const request: StartDraftRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.startDraft(request), 'Failed to start draft.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      this.$emit('draftStarted');
    }
  }
});
</script>
