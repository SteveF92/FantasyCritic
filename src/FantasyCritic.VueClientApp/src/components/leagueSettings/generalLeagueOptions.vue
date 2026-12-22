<template>
  <form @submit.prevent="saveOptions">
    <div ref="options" class="text-well" tabindex="-1" :inert="submit.isBusy">
      <h2>General League Options</h2>
      <explainerBox>These options apply to your entire league, across all years.</explainerBox>
      <div class="mb-3">
        <label for="leagueName" class="form-label">League Name</label>
        <ValidationField v-slot="{ errors }" :model-value="form.leagueName" name="League Name" rules="required">
          <input id="leagueName" v-model="form.leagueName" name="leagueName" type="text" maxlength="150" class="form-control" aria-describedby="leagueName-error" />
          <span id="leagueName-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="form.publicLeague">
          <span class="checkbox-label">Public League</span>
          <p>If checked, anyone with a link to your league will be able to view it. If unchecked, your league will only be viewable by its members.</p>
        </b-form-checkbox>
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="form.customRulesLeague">
          <span class="checkbox-label">Custom Rules League</span>
          <p>
            If checked, this league won't affect the site's overall stats. Please use this if you are running a "highly custom" league, such as a league where you are picking the
            <em>worst</em>
            games of the year. If you want to change a custom rules league into a regular league, you'll need to contact us.
          </p>
        </b-form-checkbox>
      </div>
      <div class="mb-3">
        <b-form-checkbox v-model="form.testLeague">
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
    </div>

    <saveBar v-if="hasChanges" id="generalSaveBar">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSave">Change Settings</b-button>
    </saveBar>
  </form>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { leagueManagerClient, type ChangeLeagueOptionsRequest, type LeagueViewModel } from '@/api/clients';
import { makeToast } from '@/utilities/toast';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import SaveBar from '@/components/generic/saveBar.vue';
import { useRequest } from '@/composables/useRequest';
import { ValidationField } from '@/validation';

export type GeneralLeagueOptions = Omit<ChangeLeagueOptionsRequest, 'leagueID'>;

// The options that belong to the league rather than one of its years, in a form with its own save. It's filled from the
// league once, so its edits stay if the page loads the league again.
export default defineComponent({
  components: {
    ExplainerBox,
    SaveBar,
    ValidationField
  },
  props: {
    league: { type: Object as PropType<LeagueViewModel>, required: true }
  },
  emits: {
    'update:changed': (_changed: boolean) => true,
    saved: (_options: GeneralLeagueOptions) => true
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): { form: GeneralLeagueOptions } {
    const { leagueName, publicLeague, testLeague, customRulesLeague } = this.league;
    return { form: { leagueName, publicLeague, testLeague, customRulesLeague } };
  },
  computed: {
    hasChanges(): boolean {
      const { league, form } = this;
      return form.leagueName.trim() !== league.leagueName || form.publicLeague !== league.publicLeague || form.testLeague !== league.testLeague || form.customRulesLeague !== league.customRulesLeague;
    },
    canSave(): boolean {
      return this.form.leagueName.trim().length > 0 && this.hasChanges && !this.submit.isBusy;
    },
    showDiscordWarning(): boolean {
      return this.league.publicLeague && !this.form.publicLeague;
    }
  },
  watch: {
    hasChanges: {
      flush: 'sync',
      handler(hasChanges: boolean) {
        this.$emit('update:changed', hasChanges);
      }
    }
  },
  methods: {
    async saveOptions(): Promise<void> {
      if (!this.canSave) {
        return;
      }

      const options: GeneralLeagueOptions = { ...this.form, leagueName: this.form.leagueName.trim() };
      const request: ChangeLeagueOptionsRequest = { leagueID: this.league.leagueID, ...options };
      const result = await this.submit.makeRequest(() => leagueManagerClient.changeLeagueOptions(request), 'Something went wrong when changing the league options.');
      if (!result.ok) {
        return;
      }

      this.form = { ...options };
      this.$emit('saved', options);
      makeToast('League options have been updated.', 'success');
      await this.$nextTick();
      (this.$refs.options as HTMLElement | undefined)?.focus({ preventScroll: true });
    }
  }
});
</script>
<style scoped>
.text-well:focus {
  outline: none;
}
</style>
