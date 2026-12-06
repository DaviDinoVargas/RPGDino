import { formatCode } from './room-code';

describe('formatCode', () => {
  it('normaliza para maiúsculas e insere o hífen após quatro caracteres', () => {
    expect(formatCode('abcd2345')).toBe('ABCD-2345');
  });

  it('descarta caracteres inválidos e limita a oito', () => {
    expect(formatCode(' ab-cd 23_45 99 ')).toBe('ABCD-2345');
  });

  it('mantém códigos parciais sem hífen', () => {
    expect(formatCode('ab3')).toBe('AB3');
  });
});
