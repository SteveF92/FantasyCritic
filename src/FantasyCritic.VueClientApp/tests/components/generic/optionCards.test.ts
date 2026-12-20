import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';

import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';

const options: OptionCard<string>[] = [
  { value: 'a', title: 'First', icon: 'trophy', description: 'About the first.' },
  { value: 'b', title: 'Second', icon: 'repeat', description: 'About the second.' }
];

function mountCards(modelValue: string) {
  return mount(OptionCards, {
    props: { options, label: 'Choice', modelValue },
    global: { stubs: { FontAwesomeIcon: true } }
  });
}

describe('optionCards', () => {
  it('is a group of radio buttons named by its legend', () => {
    const wrapper = mountCards('a');
    expect(wrapper.find('legend').text()).toBe('Choice');
    const radios = wrapper.findAll('input[type="radio"]');
    expect(radios).toHaveLength(2);
    expect((radios[0].element as HTMLInputElement).checked).toBe(true);
  });

  it('sends the chosen value', async () => {
    const wrapper = mountCards('a');
    await wrapper.findAll('input[type="radio"]')[1].setValue(true);
    expect(wrapper.emitted('update:modelValue')).toEqual([['b']]);
  });

  it('shows only the chosen option description, and links each radio to its own', () => {
    const wrapper = mountCards('b');
    const descriptions = wrapper.findAll('.option-card-description');
    expect(descriptions[0].attributes('style')).toContain('display: none');
    expect(descriptions[1].attributes('style') ?? '').not.toContain('display: none');
    const secondRadio = wrapper.findAll('input[type="radio"]')[1];
    expect(wrapper.find(`#${secondRadio.attributes('aria-describedby')}`).text()).toBe('About the second.');
  });

  it('cannot be changed while readonly', () => {
    const wrapper = mount(OptionCards, {
      props: { options, label: 'Choice', modelValue: 'a', readonly: true },
      global: { stubs: { FontAwesomeIcon: true } }
    });
    expect(wrapper.find('fieldset').element.disabled).toBe(true);
  });
});
