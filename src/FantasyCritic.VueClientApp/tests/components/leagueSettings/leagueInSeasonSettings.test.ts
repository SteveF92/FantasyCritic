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
      gameMode: 'Multi Draft' as const,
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
    const wrapper = mountSettings({ enableBids: false }, { isMultiDraft: false, gameMode: 'One Shot' });
    await wrapper.setProps({ gameMode: 'Standard' });
    expect(wrapper.props('modelValue').enableBids).toBe(false);

    const standard = mountSettings({ enableBids: false }, { isMultiDraft: false, gameMode: 'Standard' });
    expect(standard.props('modelValue').enableBids).toBe(false);
  });

  it('offers bids to a league with one draft only when it was loaded without them', () => {
    const oneDraft = { isMultiDraft: false, gameMode: 'Standard' as const };
    expect(mountSettings({}, oneDraft).text()).not.toContain('Enable Bids');
    expect(mountSettings({ enableBids: false }, { ...oneDraft, loadedWithoutBids: true }).text()).toContain('Enable Bids');
    expect(mountSettings({ enableBids: true }, { ...oneDraft, loadedWithoutBids: true }).text()).toContain('Enable Bids');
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
