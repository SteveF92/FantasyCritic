import { beforeEach, describe, expect, it } from 'vitest';
import { savedForm } from '@/utilities/savedForm';

interface TestForm {
  name: string;
}

const options = { version: 2, year: 2027, userID: 'user-1' };

describe('savedForm', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('loads what it saved, and nothing once cleared', () => {
    const form = savedForm<TestForm>('test', options);
    expect(form.load()).toBeNull();
    form.save({ name: 'League' });
    expect(form.load()).toEqual({ name: 'League' });
    form.clear();
    expect(form.load()).toBeNull();
  });

  it('keeps each user apart', () => {
    savedForm<TestForm>('test', options).save({ name: 'League' });
    expect(savedForm<TestForm>('test', { ...options, userID: 'user-2' }).load()).toBeNull();
  });

  it('throws away a form saved by another version or for another year', () => {
    savedForm<TestForm>('test', options).save({ name: 'League' });
    expect(savedForm<TestForm>('test', { ...options, version: 3 }).load()).toBeNull();
    expect(savedForm<TestForm>('test', options).load()).toBeNull();

    savedForm<TestForm>('test', options).save({ name: 'League' });
    expect(savedForm<TestForm>('test', { ...options, year: 2028 }).load()).toBeNull();
    expect(savedForm<TestForm>('test', options).load()).toBeNull();
  });

  it('throws away what it cannot read', () => {
    localStorage.setItem('savedForm:test:user-1', '{not json');
    expect(savedForm<TestForm>('test', options).load()).toBeNull();
    expect(localStorage.getItem('savedForm:test:user-1')).toBeNull();
  });
});
