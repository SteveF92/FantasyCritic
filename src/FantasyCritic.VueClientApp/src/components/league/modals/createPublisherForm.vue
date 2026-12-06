<template>
  <responsiveModal id="create-publisher" ref="modal" title="Create Publisher" no-footer @show="clearData">
    <form @submit.prevent="createPublisher">
      <div class="mb-3">
        <label for="create-publisher-name" class="form-label">Publisher Name</label>
        <input id="create-publisher-name" v-model="publisherName" type="text" maxlength="100" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canCreatePublisher">Create Publisher</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type CreatePublisherRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface CreatePublisherFormData {
  publisherName: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    canCreatePublisher(): boolean {
      return this.publisherName.trim().length > 0 && !this.submit.isBusy;
    }
  },
  data(): CreatePublisherFormData {
    return {
      publisherName: ''
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async createPublisher(): Promise<void> {
      if (!this.canCreatePublisher) {
        return;
      }

      const request: CreatePublisherRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        publisherName: this.publisherName.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.createPublisher(request), 'Something went wrong when creating your publisher.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(request.publisherName + ' created.');
    },
    clearData(): void {
      this.publisherName = '';
      this.submit.reset();
    }
  }
});
</script>
