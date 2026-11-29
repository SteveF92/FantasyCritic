<template>
  <b-modal id="change-publisher-icon-form" ref="changePublisherIconRef" title="Change Publisher Icon" @hidden="clearData" @show="clearData">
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
      <input type="submit" class="btn btn-primary" value="Change Icon" :disabled="!iconIsValid || submit.isBusy" @click="changePublisherIcon" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueClient, type ChangePublisherIconRequest } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherIconFormData {
  newPublisherIcon: string | undefined;
}

export default defineComponent({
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
      return publisherIconIsValid(this.newPublisherIcon);
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async changePublisherIcon(): Promise<void> {
      const request: ChangePublisherIconRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherIcon: this.newPublisherIcon
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherIcon(request), 'Something went wrong when changing your publisher icon.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changePublisherIconRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('Publisher icon changed.');
    },
    clearData(): void {
      this.newPublisherIcon = this.requiredUserPublisher.publisherIcon;
      this.submit.reset();
    }
  }
});
</script>
