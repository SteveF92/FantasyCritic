<template>
  <responsiveModal id="change-league-options-form" ref="modal" title="Change League Options" no-footer @show="initialize">
    <form @submit.prevent="changeLeagueOptions">
      <div class="mb-3">
        <label for="newLeagueName" class="form-label">League Name</label>
        <input id="newLeagueName" v-model="newLeagueName" type="text" maxlength="150" class="form-control" />
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="publicLeague">
          <span class="checkbox-label">Public League</span>
          <p>If checked, anyone with a link to your league will be able to view it. If unchecked, your league will only be viewable by its members.</p>
        </b-form-checkbox>
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="customRulesLeague">
          <span class="checkbox-label">Custom Rules League</span>
          <p>
            If checked, this league won't affect the site's overall stats. Please use this if you are running a "highly custom" league, such as a league where you are picking the
            <em>worst</em>
            games of the year. If you want to change a custom rules league into a regular league, you'll need to contact us.
          </p>
        </b-form-checkbox>
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="testLeague">
          <span class="checkbox-label">Test League</span>
          <p>
            If checked, this league won't affect the site's overall stats. Please check this if you are just testing out the site. If you want to change a test league into a regular league, you'll
            need to contact us.
          </p>
        </b-form-checkbox>
      </div>
      <div class="alert alert-info">
        The difference between a "Custom Rules League" and a "Test League" is that a "Custom Rules League" will still be listed alongside your normal leagues and you will see upcoming games for that
        league on your home page. There is a dedicated home page tab for test leagues, and the games are not listed in your upcoming games on the home page. You
        <em>are</em>
        allowed to change your "Test League" into a "Custom Rules League", since neither affect the site's stats.
      </div>
      <b-alert v-if="showDiscordWarning" variant="warning" :model-value="true">
        Changing a public league to a private league will remove it from any Discord servers it may be linked to via the official Discord bot.
      </b-alert>

      <b-button type="submit" variant="primary" class="w-100" :disabled="!canChangeOptions">Change Settings</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type ChangeLeagueOptionsRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ChangeLeagueOptionsFormData {
  newLeagueName: string;
  publicLeague: boolean;
  testLeague: boolean;
  customRulesLeague: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ChangeLeagueOptionsFormData {
    return {
      newLeagueName: '',
      publicLeague: true,
      testLeague: false,
      customRulesLeague: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeague']),
    somethingChanged(): boolean {
      const league = this.requiredLeague;
      return (
        this.newLeagueName.trim() !== league.leagueName || this.publicLeague !== league.publicLeague || this.testLeague !== league.testLeague || this.customRulesLeague !== league.customRulesLeague
      );
    },
    canChangeOptions(): boolean {
      return this.newLeagueName.trim().length > 0 && this.somethingChanged && !this.submit.isBusy;
    },
    showDiscordWarning(): boolean {
      return this.requiredLeague.publicLeague && !this.publicLeague;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.newLeagueName = this.requiredLeague.leagueName;
      this.publicLeague = this.requiredLeague.publicLeague;
      this.testLeague = this.requiredLeague.testLeague;
      this.customRulesLeague = this.requiredLeague.customRulesLeague;
      this.submit.reset();
    },
    async changeLeagueOptions(): Promise<void> {
      if (!this.canChangeOptions) {
        return;
      }

      const request: ChangeLeagueOptionsRequest = {
        leagueID: this.requiredLeague.leagueID,
        leagueName: this.newLeagueName.trim(),
        publicLeague: this.publicLeague,
        testLeague: this.testLeague,
        customRulesLeague: this.customRulesLeague
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.changeLeagueOptions(request), 'Something went wrong when changing the league options.');
      if (!result.ok) {
        // On a phone, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('League options have been updated.');
    }
  }
});
</script>
