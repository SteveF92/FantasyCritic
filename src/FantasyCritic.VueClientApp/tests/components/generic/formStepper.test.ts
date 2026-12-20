import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';

import FormStepper from '@/components/generic/formStepper.vue';
import { canOpenStep, nextStepKey, previousStepKey, restoredStepKey, stepIsReachable, stepKeyFromParam, stepParam, stepState, type StepperStep } from '@/utilities/stepper';

const steps: StepperStep[] = [
  { key: 'one', title: 'One', valid: true },
  { key: 'two', title: 'Two', valid: true },
  { key: 'three', title: 'Three', valid: true, disabled: true },
  { key: 'four', title: 'Four', valid: true }
];

describe('stepper rules', () => {
  it('skips disabled steps going forward and back', () => {
    expect(nextStepKey(steps, 'two')).toBe('four');
    expect(previousStepKey(steps, 'four')).toBe('two');
    expect(nextStepKey(steps, 'four')).toBeNull();
    expect(previousStepKey(steps, 'one')).toBeNull();
  });

  it('reaches only visited steps that apply and have every earlier step valid', () => {
    const visited = new Set(['one', 'two', 'four']);
    expect(stepIsReachable(steps, 3, visited)).toBe(true);
    expect(stepIsReachable(steps, 2, visited)).toBe(false);
    expect(stepIsReachable(steps, 3, new Set(['one', 'two']))).toBe(false);

    const brokenSecond = steps.map((step) => (step.key === 'two' ? { ...step, valid: false } : step));
    expect(stepIsReachable(brokenSecond, 3, visited)).toBe(false);
    expect(stepIsReachable(brokenSecond, 1, visited)).toBe(true);
  });

  it('marks a visited step done when valid and as a problem when not', () => {
    expect(stepState(steps[0], 'two', true)).toBe('done');
    expect(stepState({ ...steps[0], valid: false }, 'two', true)).toBe('problem');
    expect(stepState(steps[3], 'two', false)).toBe('upcoming');
    expect(stepState(steps[2], 'two', true)).toBe('disabled');
    expect(stepState(steps[1], 'two', true)).toBe('current');
  });

  it('puts step keys in the URL in kebab case and reads them back', () => {
    expect(stepParam('inSeason')).toBe('in-season');
    expect(stepParam('basics')).toBe('basics');
    const urlSteps: StepperStep[] = [...steps, { key: 'inSeason', title: 'In-Season', valid: true }];
    expect(stepKeyFromParam(urlSteps, 'in-season')).toBe('inSeason');
    expect(stepKeyFromParam(urlSteps, 'nowhere')).toBeNull();
    expect(stepKeyFromParam(urlSteps, undefined)).toBeNull();
  });

  it('always goes back, and forward only to the next step or a visited one past valid steps', () => {
    const visited = new Set(['one', 'two']);
    expect(canOpenStep(steps, 'four', 'one', new Set(['one']))).toBe(true);
    expect(canOpenStep(steps, 'one', 'two', new Set(['one']))).toBe(true);
    expect(canOpenStep(steps, 'one', 'four', visited)).toBe(false);
    expect(canOpenStep(steps, 'one', 'four', new Set(['one', 'two', 'four']))).toBe(true);
    expect(canOpenStep(steps, 'one', 'three', new Set(['one', 'two', 'three']))).toBe(false);

    const brokenFirst = steps.map((step) => (step.key === 'one' ? { ...step, valid: false } : step));
    expect(canOpenStep(brokenFirst, 'one', 'two', visited)).toBe(false);
  });

  it('restores the step asked for if it was visited, otherwise the last visited step', () => {
    const visited = new Set(['one', 'two', 'three']);
    expect(restoredStepKey(steps, 'one', visited)).toBe('one');
    expect(restoredStepKey(steps, 'four', visited)).toBe('two');
    expect(restoredStepKey(steps, null, visited)).toBe('two');
    expect(restoredStepKey(steps, null, new Set())).toBe('one');
  });
});

describe('formStepper', () => {
  it('shows only the current step, with every body mounted', () => {
    const wrapper = mount(FormStepper, { props: { steps, modelValue: 'two', visited: ['one', 'two'] }, slots: { one: '<p>Body one</p>', two: '<p>Body two</p>' } });
    const bodies = wrapper.findAll('.stepper-body');
    expect(bodies).toHaveLength(4);
    expect(bodies[0].text()).toBe('Body one');
    expect(bodies[0].attributes('style')).toContain('display: none');
    expect(bodies[1].attributes('style') ?? '').not.toContain('display: none');
  });

  it('marks the current step and disables steps not yet visited', () => {
    const wrapper = mount(FormStepper, { props: { steps, modelValue: 'one', visited: ['one'] } });
    const buttons = wrapper.findAll('.stepper-header button');
    expect(buttons[0].attributes('aria-current')).toBe('step');
    expect(buttons[1].attributes('disabled')).toBeDefined();
    expect(buttons[2].attributes('disabled')).toBeDefined();
  });

  it('emits next for the page to handle, and goes back on its own', async () => {
    const wrapper = mount(FormStepper, { props: { steps, modelValue: 'four', visited: ['one', 'two', 'four'] } });
    const navigation = wrapper.findAll('.stepper-navigation button');
    expect(navigation).toHaveLength(1);
    await navigation[0].trigger('click');
    expect(wrapper.emitted('update:modelValue')).toEqual([['two']]);

    await wrapper.setProps({ modelValue: 'one' });
    await wrapper.findAll('.stepper-navigation button')[0].trigger('click');
    expect(wrapper.emitted('next')).toHaveLength(1);
  });

  it('lets the header return to a visited step', async () => {
    const wrapper = mount(FormStepper, { props: { steps, modelValue: 'two', visited: ['one', 'two'] } });
    await wrapper.findAll('.stepper-header button')[0].trigger('click');
    expect(wrapper.emitted('update:modelValue')).toEqual([['one']]);
  });

  it('adds a step it moves to to the visited steps', async () => {
    const wrapper = mount(FormStepper, { props: { steps, modelValue: 'one', visited: ['one'] } });
    expect(wrapper.emitted('update:visited')).toBeUndefined();
    await wrapper.setProps({ modelValue: 'two' });
    expect(wrapper.emitted('update:visited')).toEqual([[['one', 'two']]]);
  });
});
