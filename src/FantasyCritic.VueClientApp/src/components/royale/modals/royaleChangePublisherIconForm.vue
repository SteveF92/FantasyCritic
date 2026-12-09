<template>
  <b-modal id="royaleChangePublisherIconForm" ref="changeRoyalePublisherIconRef" title="Change Publisher Icon" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div v-show="!newPublisherIcon || !iconIsValid" class="alert alert-info">
      <p>Your icon must be a single character, ideally an emoji.</p>
      <p>
        Most devices have native emoji input these days, but if yours doesn't, you can go to:
        <a href="https://emojipedia.org/" target="_blank">
          Emojipedia
          <font-awesome-icon icon="external-link-alt" size="sm" />
        </a>
      </p>
    </div>
    <form id="changeRoyalePublisherIconFields" class="mb-3" @submit.prevent="changePublisherIcon">
      <label for="newPublisherIcon" class="form-label">Publisher Icon</label>
      <input id="newPublisherIcon" v-model="newPublisherIcon" type="text" class="form-control" />
    </form>
    <template #footer>
      <b-button type="submit" form="changeRoyalePublisherIconFields" variant="primary" :disabled="!canChangeIcon">Change Icon</b-button>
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
    },
    canChangeIcon(): boolean {
      return this.iconIsValid && !this.submit.isBusy;
    }
  },
  methods: {
    async changePublisherIcon(): Promise<void> {
      if (!this.canChangeIcon) {
        return;
      }

      const request: ChangeRoyalePublisherIconRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        publisherIcon: this.newPublisherIcon
      };

      const result = await this.submit.makeRequest(() => royaleClient.changePublisherIcon(request), 'Something went wrong when changing your publisher icon.');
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
