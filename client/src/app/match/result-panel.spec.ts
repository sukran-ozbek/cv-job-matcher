import { ComponentFixture, TestBed } from '@angular/core/testing';
import { responseWith } from '../testing';
import { ResultPanel } from './result-panel';

describe('ResultPanel', () => {
  let fixture: ComponentFixture<ResultPanel>;
  const el = () => fixture.nativeElement as HTMLElement;
  const texts = (selector: string) =>
    Array.from(el().querySelectorAll(selector)).map((e) => e.textContent?.trim());

  async function render(response = responseWith(60)) {
    fixture = TestBed.createComponent(ResultPanel);
    fixture.componentRef.setInput('response', response);
    await fixture.whenStable();
  }

  it('shows the summary, both skill lists and the suggestions', async () => {
    await render();

    expect(el().querySelector('.summary')?.textContent).toContain('two gaps');
    expect(texts('.chip.good')).toEqual(['C#', 'PostgreSQL']);
    expect(texts('.chip.bad')).toEqual(['Docker', 'Kubernetes']);
    expect(texts('.suggestions li')).toEqual([
      'Add your Docker work.',
      'Name PostgreSQL in the summary.',
    ]);
  });

  it('says plainly when the result comes from mock mode', async () => {
    await render();
    expect(el().querySelector('.source')?.textContent).toContain('no AI');
  });

  it('credits Claude for a live result', async () => {
    await render(responseWith(80, { source: 'claude' }));
    expect(el().querySelector('.source')?.textContent?.trim()).toBe('Analysed by Claude');
  });

  it('says so when nothing is missing', async () => {
    const response = responseWith(100);
    response.result.missingSkills = [];
    await render(response);

    expect(el().textContent).toContain('Nothing missing.');
  });
});
