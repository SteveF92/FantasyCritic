<template>
  <b-modal id="royaleChangePublisherIconForm" ref="changeRoyalePublisherIconRef" title="Change Publisher Icon" @hidden="clearData" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div v-show="!newPublisherIcon || !iconIsValid" class="alert alert-info">
      Your icon must be a single character, ideally an emoji.
      <br />
      <br />
      On mobile your keyboard probably has emoji built in, on desktop you can go to:
      <a href="https://emojipedia.org/" target="_blank">
        Emojipedia
        <font-awesome-icon icon="external-link-alt" size="sm" />
      </a>
    </div>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="newPublisherIcon" class="control-label">Publisher Icon</label>
        <input id="newPublisherIcon" v-model="newPublisherIcon" name="newPublisherIcon" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Change Icon" :disabled="!iconIsValid" @click="changePublisherIcon" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BModal } from 'bootstrap-vue-next';

import { royaleClient, type ChangeRoyalePublisherIconRequest, type RoyalePublisherViewModel } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import { useRequest } from '@/composables/useRequest';

interface RoyaleChangePublisherIconFormData {
  newPublisherIcon: string | undefined;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    userRoyalePublisher: { type: Object as PropType<RoyalePublisherViewModel>, required: true }
  },
  emits: {
    publisherIconChanged: () => true
  },
  data(): RoyaleChangePublisherIconFormData {
    return {
      newPublisherIcon: ''
    };
  },
  computed: {
    iconIsValid(): boolean {
      return publisherIconIsValid(this.newPublisherIcon ?? '');
    }
  },
  created() {
    this.clearData();
  },
  methods: {
    async changePublisherIcon(): Promise<void> {
      const request: ChangeRoyalePublisherIconRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        publisherIcon: this.newPublisherIcon
      };

      const result = await this.submit.makeRequest(() => royaleClient.changePublisherIcon(request), 'Something went wrong.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changeRoyalePublisherIconRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$emit('publisherIconChanged');
    },
    clearData(): void {
      this.newPublisherIcon = this.userRoyalePublisher.publisherIcon;
      this.submit.reset();
    }
  }
});
</script>
