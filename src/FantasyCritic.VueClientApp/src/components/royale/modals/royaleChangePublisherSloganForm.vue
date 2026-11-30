<template>
  <b-modal id="royaleChangePublisherSloganForm" ref="changeRoyalePublisherSloganRef" title="Change Publisher Slogan" @show="clearData">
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
import { defineComponent, type PropType } from 'vue';
import type { BModal } from 'bootstrap-vue-next';

import { royaleClient, type ChangeRoyalePublisherSloganRequest, type RoyalePublisherViewModel } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

interface RoyaleChangePublisherSloganFormData {
  newPublisherSlogan: string | undefined;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    userRoyalePublisher: { type: Object as PropType<RoyalePublisherViewModel>, required: true }
  },
  emits: {
    publisherSloganChanged: () => true
  },
  data(): RoyaleChangePublisherSloganFormData {
    return {
      newPublisherSlogan: ''
    };
  },
  created() {
    this.clearData();
  },
  methods: {
    async changePublisherSlogan(): Promise<void> {
      const request: ChangeRoyalePublisherSloganRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        publisherSlogan: this.newPublisherSlogan
      };
      const result = await this.submit.makeRequest(() => royaleClient.changePublisherSlogan(request), 'Something went wrong.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changeRoyalePublisherSloganRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$emit('publisherSloganChanged');
    },
    clearData(): void {
      this.newPublisherSlogan = this.userRoyalePublisher.publisherSlogan;
      this.submit.reset();
    }
  }
});
</script>
