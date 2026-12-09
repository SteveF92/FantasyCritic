<template>
  <div class="claim-submit">
    <!-- Above the button, since it has a question to answer before trying again. -->
    <template v-if="claim.problem && claim.question">
      <b-alert variant="warning" :model-value="true">
        <p class="fs-5 mb-2">Warning!</p>
        <ul class="mb-0">
          <li v-for="error in claim.problem.errors" :key="error">{{ error }}</li>
        </ul>
        <p v-if="claim.question === 'ineligibleSlot'" class="mt-2 mb-0">This game is going to end up in an ineligible slot.</p>
      </b-alert>
      <b-form-checkbox :model-value="claim.answeredYes" :disabled="claim.submit.isBusy" class="mb-3" @update:model-value="claim.answer($event === true)">
        {{ claim.question === 'ineligibleSlot' ? ineligibleSlotQuestion : 'Do you want to override these warnings?' }}
      </b-form-checkbox>
    </template>

    <b-button type="submit" variant="primary" class="w-100" :disabled="disabled || !claim.canSend">{{ buttonText }}</b-button>

    <b-alert v-if="claim.submit.errorInfo" variant="danger" :model-value="true" class="mt-3 mb-0">{{ claim.submit.errorInfo }}</b-alert>
    <b-alert v-if="claim.problem && !claim.question" variant="danger" :model-value="true" class="mt-3 mb-0">
      <p class="fs-5 mb-2">Error!</p>
      <ul class="mb-0">
        <li v-for="error in claim.problem.errors" :key="error">{{ error }}</li>
      </ul>
    </b-alert>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { ManagerClaim } from '@/composables/useManagerClaim';

// The end of a form that gives a publisher a game: the question the server asked, if it did, the form's button, and what
// went wrong.
export default defineComponent({
  props: {
    claim: { type: Object as PropType<ManagerClaim>, required: true },
    buttonText: { type: String, required: true },
    // For a form that isn't filled in.
    disabled: { type: Boolean, default: false },
    ineligibleSlotQuestion: { type: String, default: '' }
  },
  watch: {
    'claim.problem': 'showProblem',
    'claim.submit.errorInfo': 'showProblem'
  },
  methods: {
    // On a phone, the button is near the bottom of the screen and what went wrong would be below it.
    async showProblem(): Promise<void> {
      if (!this.claim.problem && !this.claim.submit.errorInfo) {
        return;
      }
      await this.$nextTick();
      (this.$el as HTMLElement).scrollIntoView({ block: 'nearest' });
    }
  }
});
</script>

<style scoped>
/* Scrolled into view, it keeps the modal's padding under it. */
.claim-submit {
  scroll-margin-bottom: 1rem;
}
</style>
