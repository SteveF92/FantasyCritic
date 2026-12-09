import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import ToggleSwitch from '@/components/generic/toggleSwitch.vue';

const labels = { checked: 'Recent', unchecked: 'Upcoming' };

function mountSwitch(modelValue: boolean, extra: { id?: string; disabled?: boolean } = {}) {
  return mount(ToggleSwitch, { props: { modelValue, labels, ...extra } });
}

describe('toggleSwitch', () => {
  it('is a switch, checked when on', () => {
    const input = mountSwitch(true).find('input');
    expect(input.attributes('role')).toBe('switch');
    expect((input.element as HTMLInputElement).checked).toBe(true);
  });

  it('puts its id on the checkbox, so a label can name it', () => {
    expect(mountSwitch(false, { id: 'recent' }).find('input').attributes('id')).toBe('recent');
  });

  it('gives a screen reader its state text as the description, not as more text', () => {
    const wrapper = mountSwitch(false);
    const state = wrapper.find(`#${wrapper.find('input').attributes('aria-describedby')}`);
    expect(state.text()).toBe('Upcoming');
    expect(state.attributes('aria-hidden')).toBe('true');
  });

  it('shows the text for the new state when the model changes', async () => {
    const wrapper = mountSwitch(false);
    await wrapper.setProps({ modelValue: true });
    expect(wrapper.text()).toBe('Recent');
  });

  it('emits the new value when changed', async () => {
    const wrapper = mountSwitch(false);
    await wrapper.find('input').trigger('change');
    expect(wrapper.emitted('update:modelValue')).toEqual([[true]]);
    expect(wrapper.emitted('change')).toEqual([[true]]);
  });

  it('disables the checkbox', () => {
    expect(mountSwitch(false, { disabled: true }).find('input').attributes('disabled')).toBeDefined();
  });
});
