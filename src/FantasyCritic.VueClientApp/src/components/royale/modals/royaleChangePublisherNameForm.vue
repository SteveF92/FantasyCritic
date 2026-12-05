<template>
  <b-modal id="royaleChangePublisherNameForm" ref="changeRoyalePublisherNameRef" title="Change Publisher Name" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <form id="changeRoyalePublisherNameFields" class="mb-3" @submit.prevent="changePublisherName">
      <label for="newPublisherName" class="form-label">Publisher Name</label>
      <input id="newPublisherName" v-model="newPublisherName" type="text" class="form-control" />
    </form>
    <template #footer>
      <b-button type="submit" form="changeRoyalePublisherNameFields" variant="primary" :disabled="!canChangeName">Change Name</b-button>
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BModal } from 'bootstrap-vue-next';

import { royaleClient, type ChangeRoyalePublisherNameRequest, type RoyalePublisherViewModel } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

interface RoyaleChangePublisherNameFormData {
  newPublisherName: string;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    userRoyalePublisher: { type: Object as PropType<RoyalePublisherViewModel>, required: true }
  },
  emits: {
    publisherNameChanged: () => true
  },
  data(): RoyaleChangePublisherNameFormData {
    return {
      newPublisherName: ''
    };
  },
  computed: {
    canChangeName(): boolean {
      return this.newPublisherName.trim().length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    async changePublisherName(): Promise<void> {
      if (!this.canChangeName) {
        return;
      }

      const request: ChangeRoyalePublisherNameRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        publisherName: this.newPublisherName.trim()
      };
      const result = await this.submit.makeRequest(() => royaleClient.changePublisherName(request), 'Something went wrong when changing your publisher name.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changeRoyalePublisherNameRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$emit('publisherNameChanged');
    },
    clearData(): void {
      this.newPublisherName = this.userRoyalePublisher.publisherName;
      this.submit.reset();
    }
  }
});
</script>
