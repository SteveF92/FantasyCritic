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

// A step's key as it goes in the URL, in kebab case: inSeason is in-season.
export function stepParam(key: string): string {
  return key.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
}

export function stepKeyFromParam(steps: StepperStep[], param: unknown): string | null {
  return typeof param === 'string' ? (steps.find((step) => stepParam(step.key) === param)?.key ?? null) : null;
}

function stepIndex(steps: StepperStep[], key: string): number {
  return steps.findIndex((step) => step.key === key);
}

export function isForwardMove(steps: StepperStep[], currentKey: string, targetKey: string): boolean {
  return stepIndex(steps, targetKey) > stepIndex(steps, currentKey);
}

// Whether a move asked for by the URL, the header, Back or Next may go ahead, once the page has checked the current step
// as Next does. Going back is always allowed. Going forward needs every step before the target valid, and the target
// visited before unless it is the next step.
export function canOpenStep(steps: StepperStep[], currentKey: string, targetKey: string, visitedKeys: ReadonlySet<string>): boolean {
  const targetIndex = stepIndex(steps, targetKey);
  if (targetIndex < 0 || steps[targetIndex].disabled) {
    return false;
  }
  if (!isForwardMove(steps, currentKey, targetKey)) {
    return true;
  }
  const earlierStepsValid = steps.slice(0, targetIndex).every((earlier) => earlier.disabled || earlier.valid);
  return earlierStepsValid && (visitedKeys.has(targetKey) || nextStepKey(steps, currentKey) === targetKey);
}

// The step to show when a saved form is restored: the one asked for if it was visited and applies, otherwise the last
// visited step that applies.
export function restoredStepKey(steps: StepperStep[], targetKey: string | null, visitedKeys: ReadonlySet<string>): string {
  const target = steps.find((step) => step.key === targetKey);
  if (target && !target.disabled && visitedKeys.has(target.key)) {
    return target.key;
  }
  return steps.findLast((step) => !step.disabled && visitedKeys.has(step.key))?.key ?? steps[0].key;
}
