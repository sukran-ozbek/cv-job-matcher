import { verdictFor } from './models';

describe('verdictFor', () => {
  it('uses the same bands as the prompt', () => {
    expect(verdictFor(100)).toBe('strong');
    expect(verdictFor(80)).toBe('strong');
    expect(verdictFor(79)).toBe('partial');
    expect(verdictFor(50)).toBe('partial');
    expect(verdictFor(49)).toBe('weak');
    expect(verdictFor(0)).toBe('weak');
  });
});
