import { describe, expect, it } from 'vitest';
import { defineComponent, h } from 'vue';
import { mount } from '@vue/test-utils';
import GameSearchBox from '@/components/gameSearchBox.vue';

function mountBox(modelValue: string, busy = false) {
  return mount(GameSearchBox, { props: { modelValue, busy } });
}

function button(wrapper: ReturnType<typeof mountBox>) {
  return wrapper.get('button').element as HTMLButtonElement;
}

describe('gameSearchBox', () => {
  it('labels its input', () => {
    const wrapper = mountBox('');
    const input = wrapper.get('input');
    expect(wrapper.get('label').attributes('for')).toBe(input.attributes('id'));
  });

  it('gives each box on a page its own id', () => {
    const page = defineComponent({
      setup() {
        return () => [h(GameSearchBox, { modelValue: '' }), h(GameSearchBox, { modelValue: '' })];
      }
    });
    const ids = mount(page).findAll('input').map((input) => input.attributes('id'));
    expect(new Set(ids).size).toBe(2);
  });

  it('emits the typed name', async () => {
    const wrapper = mountBox('');
    await wrapper.get('input').setValue('Zelda');
    expect(wrapper.emitted('update:modelValue')).toEqual([['Zelda']]);
  });

  it('searches for the trimmed name when the form is submitted', async () => {
    const wrapper = mountBox('  Zelda ');
    await wrapper.get('form').trigger('submit');
    expect(wrapper.emitted('search')).toEqual([['Zelda']]);
  });

  it('is disabled, and does not search, for a blank name', async () => {
    const wrapper = mountBox('   ');
    expect(button(wrapper).disabled).toBe(true);
    await wrapper.get('form').trigger('submit');
    expect(wrapper.emitted('search')).toBeUndefined();
  });

  it('is disabled, and does not search, while busy', async () => {
    const wrapper = mountBox('Zelda', true);
    expect(button(wrapper).disabled).toBe(true);
    await wrapper.get('form').trigger('submit');
    expect(wrapper.emitted('search')).toBeUndefined();
  });

  it('is enabled for a name when not busy', () => {
    expect(button(mountBox('Zelda')).disabled).toBe(false);
  });
});
