import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import Multiselect from '@/components/generic/multiselect.vue';

interface Fruit {
  code: string;
  name: string;
}

const apple: Fruit = { code: 'a', name: 'Apple' };
const banana: Fruit = { code: 'b', name: 'Banana' };

function mountMultiselect(modelValue: Fruit[], id?: string) {
  return mount(Multiselect<Fruit>, {
    props: { modelValue, options: [apple, banana], keyField: 'code', labelField: 'name', placeholder: 'Pick fruit', id },
    global: { stubs: { FontAwesomeIcon: true } },
    attachTo: document.body
  });
}

describe('multiselect', () => {
  it('puts its id on the input, so a label can name it', () => {
    const wrapper = mountMultiselect([], 'fruit');
    expect(wrapper.find('input').attributes('id')).toBe('fruit');
    wrapper.unmount();
  });

  it('shows the placeholder only while nothing is chosen', () => {
    const empty = mountMultiselect([]);
    expect(empty.find('input').attributes('placeholder')).toBe('Pick fruit');
    empty.unmount();

    const chosen = mountMultiselect([apple]);
    expect(chosen.find('input').attributes('placeholder')).toBeUndefined();
    chosen.unmount();
  });
});
