import { describe, expect, it } from 'vitest';
import { legacySettings, withDefaultsFor } from '@/utilities/legacySettings';

const recommended = { scoringSystem: 'LinearPositive', ineligibleGameSystem: 'DroppableAsWillNotRelease' };

describe('legacy settings', () => {
  it('are none with the recommended options', () => {
    expect(legacySettings(recommended, 'Standard')).toEqual([]);
  });

  it('include any 90+ Points Rule but 1', () => {
    expect(legacySettings({ ...recommended, scoringSystem: 'HalfBonus' }, 'Standard')).toEqual(['scoringSystem']);
    expect(legacySettings({ ...recommended, scoringSystem: 'Standard' }, 'One Shot')).toEqual(['scoringSystem']);
  });

  it('include Case by Case Basis, except in a One Shot league', () => {
    expect(legacySettings({ ...recommended, ineligibleGameSystem: 'CaseByCase' }, 'Multi Draft')).toEqual(['ineligibleGameSystem']);
    expect(legacySettings({ ...recommended, ineligibleGameSystem: 'CaseByCase' }, 'One Shot')).toEqual([]);
  });

  it('go back to their defaults, which are not legacy', () => {
    const legacy = { scoringSystem: 'Standard', ineligibleGameSystem: 'CaseByCase' };
    const fixed = withDefaultsFor(legacy, ['scoringSystem', 'ineligibleGameSystem'], 2027);
    expect(legacySettings(fixed, 'Standard')).toEqual([]);
  });

  it('change only the settings asked for', () => {
    const legacy = { scoringSystem: 'Standard', ineligibleGameSystem: 'CaseByCase' };
    expect(withDefaultsFor(legacy, ['scoringSystem'], 2027).ineligibleGameSystem).toBe('CaseByCase');
  });
});
