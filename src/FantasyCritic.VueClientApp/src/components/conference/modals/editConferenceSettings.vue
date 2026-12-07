<template>
  <responsiveModal id="editConferenceSettings" ref="modal" title="Change Conference Options" no-footer @show="initialize">
    <p>If you want to edit the actual game settings, like how many games per player, or what games are allowed, you'll need to do that inside each of the leagues.</p>
    <form @submit.prevent="changeConferenceSettings">
      <div class="mb-3">
        <label for="newConferenceName" class="form-label">Conference Name</label>
        <input id="newConferenceName" v-model="newConferenceName" type="text" maxlength="150" class="form-control" />
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="customRulesConference">
          <span class="checkbox-label">Custom Rules Conference</span>
          <p>
            If checked, the leagues in this conference won't affect the site's overall stats. Please use this if you are running a "highly custom" conference, such as a league where you are picking
            the
            <em>worst</em>
            games of the year. If you want to change a custom rules conference into a regular conference, you'll need to contact us.
          </p>
        </b-form-checkbox>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canChangeSettings">Change Settings</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type EditConferenceRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface EditConferenceSettingsData {
  newConferenceName: string;
  customRulesConference: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference']),
    canChangeSettings(): boolean {
      return this.newConferenceName.trim().length > 0 && !this.submit.isBusy;
    }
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
      if (!this.canChangeSettings) {
        return;
      }

      const request: EditConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        conferenceName: this.newConferenceName.trim(),
        customRulesConference: this.customRulesConference
      };

      const result = await this.submit.makeRequest(() => conferenceClient.editConference(request), 'Something went wrong when changing the conference settings.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Conference settings have been updated.');
    }
  }
});
</script>
