import { computed, reactive, ref } from 'vue';

import type { ManagerClaimResultViewModel } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

// A manager's request to put a game on a publisher's roster. Something wrong with it may be a question, which the manager
// can answer yes to and send it again: to override the warnings, or to let the game go in an ineligible slot. The server
// only asks one at a time, and an earlier answer still stands when it asks the other.
export function useManagerClaim() {
  const submit = useRequest();
  const problem = ref<ManagerClaimResultViewModel | null>(null);
  const managerOverride = ref(false);
  const allowIneligibleSlot = ref(false);
  // So a second click as the modal closes doesn't send it again.
  const succeeded = ref(false);

  const question = computed<'override' | 'ineligibleSlot' | null>(() => {
    if (problem.value?.noEligibleSpaceError) {
      return 'ineligibleSlot';
    }
    return problem.value?.overridable ? 'override' : null;
  });
  const answeredYes = computed(() => (question.value === 'ineligibleSlot' ? allowIneligibleSlot.value : question.value === 'override' && managerOverride.value));
  const canSend = computed(() => !submit.isBusy && !succeeded.value && (question.value === null || answeredYes.value));

  function answer(yes: boolean): void {
    if (question.value === 'ineligibleSlot') {
      allowIneligibleSlot.value = yes;
    } else if (question.value === 'override') {
      managerOverride.value = yes;
    }
  }

  // Whether the game was claimed. If not, problem or submit.errorInfo says why.
  async function send(request: () => Promise<ManagerClaimResultViewModel>, errorMessageFallback: string): Promise<boolean> {
    // A question stays up, with its answer, until there's a result.
    if (!question.value) {
      problem.value = null;
    }

    const result = await submit.makeRequest(request, errorMessageFallback);
    if (!result.ok) {
      return false;
    }

    succeeded.value = result.value.success;
    if (!result.value.success) {
      problem.value = result.value;
    }
    return result.value.success;
  }

  // For when it's a different claim: another game, or another publisher.
  function reset(): void {
    submit.reset();
    problem.value = null;
    managerOverride.value = false;
    allowIneligibleSlot.value = false;
    succeeded.value = false;
  }

  return reactive({ submit, problem, question, answeredYes, managerOverride, allowIneligibleSlot, canSend, answer, send, reset });
}

export type ManagerClaim = ReturnType<typeof useManagerClaim>;
