import { EN } from './en';
import { PT_BR } from './pt-br';

describe('dicionários', () => {
  const placeholders = (text: string) => (text.match(/\{\w+\}/g) ?? []).sort().join(',');

  it('inglês cobre exatamente as chaves do português', () => {
    expect(Object.keys(EN).sort()).toEqual(Object.keys(PT_BR).sort());
  });

  it('as traduções preservam os parâmetros', () => {
    for (const [key, text] of Object.entries(PT_BR)) {
      expect(placeholders(EN[key as keyof typeof PT_BR]), key).toBe(placeholders(text));
    }
  });
});
