<template>
  <responsiveModal id="change-publisher-slogan-form" ref="modal" title="Change Publisher Slogan" no-footer @show="clearData">
    <div class="alert alert-info">Your publisher slogan is a 'tagline' that you can choose to add to your publisher. Think of it like a "corporate motto".</div>
    <form @submit.prevent="changePublisherSlogan">
      <div class="mb-3">
        <label for="change-publisher-slogan" class="form-label">Publisher Slogan</label>
        <input id="change-publisher-slogan" v-model="newPublisherSlogan" type="text" maxlength="255" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">Change Slogan</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type ChangePublisherSloganRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherSloganFormData {
  newPublisherSlogan: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher'])
  },
  data(): ChangePublisherSloganFormData {
    return {
      newPublisherSlogan: ''
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async changePublisherSlogan(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const request: ChangePublisherSloganRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherSlogan: this.newPublisherSlogan.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherSlogan(request), 'Something went wrong when changing your publisher slogan.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher slogan changed.');
    },
    clearData(): void {
      this.newPublisherSlogan = this.requiredUserPublisher.publisherSlogan ?? '';
      this.submit.reset();
    }
  }
});
</script>
