import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { mount } from '@vue/test-utils';
import Countdown from '@/components/generic/countdown.vue';

const start = new Date('2026-06-10T12:00:00Z');

function mountCountdown(endTime: string) {
  return mount(Countdown, {
    props: { endTime },
    slots: { default: '<template #default="{ timeRemaining }">{{ timeRemaining }}</template>' }
  });
}

describe('countdown', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(start);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('shows the time remaining', () => {
    const wrapper = mountCountdown('2026-06-11T14:03:09Z');
    expect(wrapper.text()).toBe('1 Days, 02 Hours, 03 Minutes, 09 Seconds');
  });

  it('counts down each second', async () => {
    const wrapper = mountCountdown('2026-06-10T12:01:00Z');
    await vi.advanceTimersByTimeAsync(1000);
    expect(wrapper.text()).toBe('0 Days, 00 Hours, 00 Minutes, 59 Seconds');
  });

  it('emits finish and shows nothing once the time is up', async () => {
    const wrapper = mountCountdown('2026-06-10T12:00:02Z');
    await vi.advanceTimersByTimeAsync(2000);
    expect(wrapper.emitted('finish')).toHaveLength(1);
    expect(wrapper.text()).toBe('');
  });

  it('emits finish at once for a time already past', () => {
    const wrapper = mountCountdown('2026-06-10T11:00:00Z');
    expect(wrapper.emitted('finish')).toHaveLength(1);
    expect(wrapper.text()).toBe('');
  });

  it('counts down to a new end time after finishing', async () => {
    const wrapper = mountCountdown('2026-06-10T12:00:01Z');
    await vi.advanceTimersByTimeAsync(1000);
    expect(wrapper.text()).toBe('');

    await wrapper.setProps({ endTime: '2026-06-10T12:01:01Z' });
    expect(wrapper.text()).toBe('0 Days, 00 Hours, 01 Minutes, 00 Seconds');
    await vi.advanceTimersByTimeAsync(1000);
    expect(wrapper.text()).toBe('0 Days, 00 Hours, 00 Minutes, 59 Seconds');
  });

  it('stops counting when unmounted', async () => {
    const wrapper = mountCountdown('2026-06-10T12:00:01Z');
    wrapper.unmount();
    await vi.advanceTimersByTimeAsync(2000);
    expect(wrapper.emitted('finish')).toBeUndefined();
  });
});
