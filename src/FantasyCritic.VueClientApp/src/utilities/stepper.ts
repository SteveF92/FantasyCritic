export interface StepperStep {
  key: string;
  title: string;
  valid: boolean;
  disabled?: boolean;
}

export type StepState = 'current' | 'done' | 'problem' | 'upcoming' | 'disabled';

export function stepState(step: StepperStep, currentKey: string, visited: boolean): StepState {
  if (step.key === currentKey) {
    return 'current';
  }
  if (step.disabled) {
    return 'disabled';
  }
  if (!visited) {
    return 'upcoming';
  }
  return step.valid ? 'done' : 'problem';
}

// A step can be opened from the header once it has been visited, if it applies and every step before it is valid, so
// a step that was broken on the way back can't be skipped.
export function stepIsReachable(steps: StepperStep[], index: number, visitedKeys: ReadonlySet<string>): boolean {
  const step = steps[index];
  if (step.disabled || !visitedKeys.has(step.key)) {
    return false;
  }
  return steps.slice(0, index).every((earlier) => earlier.disabled || earlier.valid);
}

export function nextStepKey(steps: StepperStep[], currentKey: string): string | null {
  const index = steps.findIndex((step) => step.key === currentKey);
  return steps.slice(index + 1).find((step) => !step.disabled)?.key ?? null;
}

export function previousStepKey(steps: StepperStep[], currentKey: string): string | null {
  const index = steps.findIndex((step) => step.key === currentKey);
  return steps.slice(0, Math.max(index, 0)).findLast((step) => !step.disabled)?.key ?? null;
}
