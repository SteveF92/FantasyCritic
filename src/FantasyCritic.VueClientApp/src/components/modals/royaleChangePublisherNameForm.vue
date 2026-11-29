<template>
  <b-modal id="royaleChangePublisherNameForm" ref="changeRoyalePublisherNameRef" title="Change Publisher Name" @hidden="clearData" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="newPublisherName" class="control-label">Publisher Name</label>
        <input id="newPublisherName" v-model="newPublisherName" name="newPublisherName" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Change Name" :disabled="!newPublisherName.trim()" @click="changePublisherName" />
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
  created() {
    this.clearData();
  },
  methods: {
    async changePublisherName(): Promise<void> {
      const request: ChangeRoyalePublisherNameRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        publisherName: this.newPublisherName.trim()
      };
      const result = await this.submit.makeRequest(() => royaleClient.changePublisherName(request), 'Something went wrong.');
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
