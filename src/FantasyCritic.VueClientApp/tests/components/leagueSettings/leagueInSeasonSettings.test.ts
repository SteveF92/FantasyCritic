import { beforeEach, describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { ValidationField } from '@/validation';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';

const pickupSystems = ['SecretBidding', 'SemiPublicBidding', 'SemiPublicBiddingSecretCounterPicks', 'SemiPublicBiddingSemiPublicCounterPicks'];

function mountSettings(settings: Partial<LeagueYearSettingsRequest>, props: Partial<InstanceType<typeof LeagueInSeasonSettings>['$props']> = {}) {
  const wrapper = mount(LeagueInSeasonSettings, {
    props: {
      modelValue: { enableBids: true, minimumBidAmount: 0, pickupSystem: 'SecretBidding', tradingSystem: 'Standard', ...settings } as LeagueYearSettingsRequest,
      isMultiDraft: true,
      ...props,
      'onUpdate:modelValue': (modelValue: LeagueYearSettingsRequest) => wrapper.setProps({ modelValue })
    },
    global: { components: { ValidationField }, stubs: { FontAwesomeIcon: true, BFormCheckbox: { name: 'BFormCheckbox', template: '<div><slot /></div>' } } }
  });
  return wrapper;
}

describe('leagueInSeasonSettings', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { leagueOptions: { pickupSystems: pickupSystems.map((value) => ({ value, text: value })) } } as BasicDataViewModel;
  });

  it('asks about counter pick bids only for public bidding, and remembers the answer', async () => {
    const wrapper = mountSettings({ pickupSystem: 'SemiPublicBidding' });
    await wrapper.find('input[value="SemiPublicBiddingSemiPublicCounterPicks"]').setValue();
    expect(wrapper.props('modelValue').pickupSystem).toBe('SemiPublicBiddingSemiPublicCounterPicks');

    await wrapper.find('input[value="SecretBidding"]').setValue();
    expect(wrapper.props('modelValue').pickupSystem).toBe('SecretBidding');
    expect(wrapper.text()).not.toContain('Counter Pick Bids');

    await wrapper.find('input[value="PublicBidding"]').setValue();
    expect(wrapper.props('modelValue').pickupSystem).toBe('SemiPublicBiddingSemiPublicCounterPicks');
  });

  it('leaves out the bidding choices, but not the trading system, when bids are off', () => {
    const wrapper = mountSettings({ enableBids: false, pickupSystem: 'SemiPublicBidding' });
    const fieldsets = wrapper.findAll<HTMLFieldSetElement>('fieldset');
    expect(fieldsets).toHaveLength(1);
    expect(fieldsets[0].element.disabled).toBe(false);
    expect(wrapper.find('#minimumBidAmount').exists()).toBe(false);
  });

  it('never turns bids on by itself, for a league with one draft and none', async () => {
    const wrapper = mountSettings({ enableBids: false }, { isMultiDraft: false });
    await wrapper.find('input[value="PrivateUntilAccepted"]').setValue();
    expect(wrapper.props('modelValue').enableBids).toBe(false);
  });

  it.each([true, false])('has the Enable Bids checkbox with bids %s, unless the page asks elsewhere', (enableBids) => {
    for (const isMultiDraft of [true, false]) {
      expect(mountSettings({ enableBids }, { isMultiDraft }).text()).toContain('Enable Bids');
      expect(mountSettings({ enableBids }, { isMultiDraft, showBidToggles: false }).text()).not.toContain('Enable Bids');
    }
  });

  it('puts the bid settings back to the saved ones when bids are turned off, and keeps them when turned on', async () => {
    const savedBidSettings = { minimumBidAmount: 5, pickupSystem: 'SecretBidding' };
    const wrapper = mountSettings({ minimumBidAmount: 5 }, { isMultiDraft: false, savedBidSettings });
    const enableBids = wrapper.findAllComponents({ name: 'BFormCheckbox' }).find((x) => x.text().includes('Enable Bids'));
    await wrapper.find('#minimumBidAmount').setValue('');
    await wrapper.find('input[value="PublicBidding"]').setValue();
    expect(wrapper.props('modelValue').pickupSystem).not.toBe('SecretBidding');

    for (const checked of [false, true]) {
      enableBids?.vm.$emit('update:modelValue', checked);
      await wrapper.vm.$nextTick();
      expect(wrapper.props('modelValue')).toMatchObject({ enableBids: checked, ...savedBidSettings });
    }
  });

  it('clears an emptied drop limit when Unlimited hides it, but keeps a good one', async () => {
    const wrapper = mountSettings({ willReleaseDroppableGames: 2, willNotReleaseDroppableGames: 3 });
    await wrapper.find('#willReleaseDroppableGames').setValue('');
    for (const checkbox of wrapper.findAllComponents({ name: 'BFormCheckbox' }).filter((x) => x.text() === 'Unlimited')) {
      checkbox.vm.$emit('update:modelValue', true);
      await wrapper.vm.$nextTick();
    }
    const settings = wrapper.props('modelValue');
    expect(settings.unlimitedWillReleaseDroppableGames && settings.unlimitedWillNotReleaseDroppableGames).toBe(true);
    expect([settings.willReleaseDroppableGames, settings.willNotReleaseDroppableGames]).toEqual([0, 3]);
  });

  it('sets the trading system', async () => {
    const wrapper = mountSettings({});
    await wrapper.find('input[value="PrivateUntilAccepted"]').setValue();
    expect(wrapper.props('modelValue').tradingSystem).toBe('PrivateUntilAccepted');
  });
});
