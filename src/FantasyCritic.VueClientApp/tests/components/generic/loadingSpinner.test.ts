import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';

describe('loadingSpinner', () => {
  it('tells a screen reader that something is loading', () => {
    const wrapper = mount(LoadingSpinner, { global: { stubs: { FontAwesomeIcon: true } } });
    expect(wrapper.attributes('role')).toBe('status');
    expect(wrapper.text()).toBe('Loading');
  });
});
