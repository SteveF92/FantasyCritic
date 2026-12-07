import { describe, expect, it } from 'vitest';

import type { ManagerClaimResultViewModel } from '@/api/clients';
import { useManagerClaim } from '@/composables/useManagerClaim';

const success: ManagerClaimResultViewModel = { success: true, errors: [], overridable: true, showAsWarning: true, noEligibleSpaceError: false };
const refusal: ManagerClaimResultViewModel = { success: false, errors: ['Someone has it.'], overridable: false, showAsWarning: false, noEligibleSpaceError: false };
const overridable: ManagerClaimResultViewModel = { success: false, errors: ['Already released.'], overridable: true, showAsWarning: true, noEligibleSpaceError: false };
const ineligibleSlot: ManagerClaimResultViewModel = { success: false, errors: ['No eligible slot.'], overridable: false, showAsWarning: true, noEligibleSpaceError: true };

describe('useManagerClaim', () => {
  it("can't be sent again once it succeeds", async () => {
    const claim = useManagerClaim();
    expect(await claim.send(() => Promise.resolve(success), 'Failed.')).toBe(true);
    expect(claim.problem).toBeNull();
    expect(claim.canSend).toBe(false);
  });

  it('can be sent again after a refusal, which asks nothing', async () => {
    const claim = useManagerClaim();
    expect(await claim.send(() => Promise.resolve(refusal), 'Failed.')).toBe(false);
    expect(claim.problem).toEqual(refusal);
    expect(claim.question).toBeNull();
    expect(claim.canSend).toBe(true);
  });

  it('waits for a yes to a question, and keeps it up while the claim is sent again', async () => {
    const claim = useManagerClaim();
    await claim.send(() => Promise.resolve(overridable), 'Failed.');
    expect(claim.question).toBe('override');
    expect(claim.canSend).toBe(false);

    claim.answer(true);
    expect(claim.canSend).toBe(true);
    expect(claim.managerOverride).toBe(true);

    const pending = claim.send(() => Promise.resolve(success), 'Failed.');
    expect(claim.problem).toEqual(overridable);
    expect(await pending).toBe(true);
  });

  it('keeps the first answer when the server asks the other question', async () => {
    const claim = useManagerClaim();
    await claim.send(() => Promise.resolve(overridable), 'Failed.');
    claim.answer(true);
    await claim.send(() => Promise.resolve(ineligibleSlot), 'Failed.');

    expect(claim.question).toBe('ineligibleSlot');
    expect(claim.answeredYes).toBe(false);
    expect(claim.canSend).toBe(false);

    claim.answer(true);
    expect(claim.managerOverride).toBe(true);
    expect(claim.allowIneligibleSlot).toBe(true);
    expect(claim.canSend).toBe(true);
  });

  it('forgets its answers when reset', async () => {
    const claim = useManagerClaim();
    await claim.send(() => Promise.resolve(overridable), 'Failed.');
    claim.answer(true);
    claim.reset();

    expect(claim.problem).toBeNull();
    expect(claim.managerOverride).toBe(false);
    expect(claim.canSend).toBe(true);
  });
});
