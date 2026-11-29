<template>
  <b-modal id="editConferenceSettings" ref="editConferenceSettingsRef" title="Change Conference Options" @show="initialize">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info">If you want to edit the actual game settings, like how many games per player, or what games are allowed, you'll need to do that inside each of the leagues.</div>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="newConferenceName" class="control-label">Conference Name</label>
        <input id="newConferenceName" v-model="newConferenceName" name="newConferenceName" type="text" class="form-control input" />
      </div>
      <div class="form-group">
        <b-form-checkbox v-model="customRulesConference">
          <span class="checkbox-label">Custom Rules Conference</span>
          <p>
            If checked, the leagues in this conference won't affect the site's overall stats. Please use this if you are running a "highly custom" custom, such as a league where you are picking the
            <em>worst</em>
            games of the year. If you want to change a custom rules conference into a regular conference, you'll need to contact us.
          </p>
        </b-form-checkbox>
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Change Settings" :disabled="!newConferenceName.trim() || submit.isBusy" @click="changeConferenceSettings" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { conferenceClient, type EditConferenceRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import { useRequest } from '@/composables/useRequest';

interface EditConferenceSettingsData {
  newConferenceName: string;
  customRulesConference: boolean;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference'])
  },
  data(): EditConferenceSettingsData {
    return {
      newConferenceName: '',
      customRulesConference: false
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    initialize(): void {
      this.newConferenceName = this.requiredConference.conferenceName;
      this.customRulesConference = this.requiredConference.customRulesConference;
      this.submit.reset();
    },
    async changeConferenceSettings(): Promise<void> {
      const request: EditConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        conferenceName: this.newConferenceName,
        customRulesConference: this.customRulesConference
      };

      const result = await this.submit.makeRequest(() => conferenceClient.editConference(request), 'Something went wrong when changing the conference settings.');
      if (!result.ok) {
        return;
      }

      (this.$refs.editConferenceSettingsRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('Conference settings have been updated.');
    }
  }
});
</script>
