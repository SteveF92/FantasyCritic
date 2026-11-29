<template>
  <b-modal id="change-publisher-slogan-form" ref="changePublisherSloganRef" title="Change Publisher Slogan" @hidden="clearData" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info">Your publisher slogan is a 'tagline' that you can choose to add to your publisher. Think of it like a "corporate motto".</div>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="newPublisherSlogan" class="control-label">Publisher Slogan</label>
        <input id="newPublisherSlogan" v-model="newPublisherSlogan" name="newPublisherSlogan" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Change Slogan" :disabled="submit.isBusy" @click="changePublisherSlogan" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueClient, type ChangePublisherSloganRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherSloganFormData {
  newPublisherSlogan: string | undefined;
}

export default defineComponent({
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
      const request: ChangePublisherSloganRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherSlogan: this.newPublisherSlogan?.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherSlogan(request), 'Something went wrong when changing your publisher slogan.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changePublisherSloganRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('Publisher slogan changed.');
    },
    clearData(): void {
      this.newPublisherSlogan = this.requiredUserPublisher.publisherSlogan;
      this.submit.reset();
    }
  }
});
</script>
