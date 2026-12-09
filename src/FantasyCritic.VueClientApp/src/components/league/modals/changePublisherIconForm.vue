<template>
  <responsiveModal id="change-publisher-icon-form" ref="modal" title="Change Publisher Icon" no-footer @show="clearData">
    <div class="alert alert-info">
      <p id="change-publisher-icon-rule">Your icon must be a single character, ideally an emoji.</p>
      <p>
        Most devices have native emoji input these days, but if yours doesn't, you can go to:
        <a href="https://emojipedia.org/" target="_blank">
          Emojipedia
          <font-awesome-icon icon="external-link-alt" size="sm" />
        </a>
      </p>
    </div>
    <form @submit.prevent="changePublisherIcon">
      <div class="mb-3">
        <label for="change-publisher-icon" class="form-label">Publisher Icon</label>
        <input
          id="change-publisher-icon"
          v-model="newPublisherIcon"
          type="text"
          class="form-control"
          :class="{ 'is-invalid': !iconIsValid }"
          :aria-invalid="!iconIsValid"
          aria-describedby="change-publisher-icon-rule" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canChangeIcon">Change Icon</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type ChangePublisherIconRequest } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherIconFormData {
  newPublisherIcon: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ChangePublisherIconFormData {
    return {
      newPublisherIcon: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher']),
    iconIsValid(): boolean {
      return publisherIconIsValid(this.newPublisherIcon.trim());
    },
    canChangeIcon(): boolean {
      return this.iconIsValid && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async changePublisherIcon(): Promise<void> {
      if (!this.canChangeIcon) {
        return;
      }

      const request: ChangePublisherIconRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherIcon: this.newPublisherIcon.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherIcon(request), 'Something went wrong when changing your publisher icon.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher icon changed.');
    },
    clearData(): void {
      this.newPublisherIcon = this.requiredUserPublisher.publisherIcon ?? '';
      this.submit.reset();
    }
  }
});
</script>
