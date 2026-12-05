import { describe, expect, it } from 'vitest';
import en from './en.json';
import { isMessageKey, t } from './index';

describe('i18n', () => {
  it('has no empty messages', () => {
    expect(Object.entries(en).filter(([, value]) => value.trim() === '')).toEqual([]);
  });

  it('replaces placeholders and leaves unknown ones visible', () => {
    expect(t('detail.rows', { value: 42 })).toBe('42 rows');
    expect(t('detail.rows')).toBe('{value} rows');
  });

  it('recognizes message keys', () => {
    expect(isMessageKey('count.tables')).toBe(true);
    expect(isMessageKey('count.unknown')).toBe(false);
  });
});
