import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ScoreGauge } from './score-gauge';

describe('ScoreGauge', () => {
  let fixture: ComponentFixture<ScoreGauge>;
  const figure = () => fixture.nativeElement.querySelector('figure') as HTMLElement;

  async function render(score: number) {
    fixture = TestBed.createComponent(ScoreGauge);
    fixture.componentRef.setInput('score', score);
    await fixture.whenStable();
  }

  it('shows the score and the verdict', async () => {
    await render(86);

    expect(figure().querySelector('strong')?.textContent).toBe('86');
    expect(figure().querySelector('figcaption')?.textContent?.trim()).toBe('Strong match');
    expect(figure().classList).toContain('strong');
    expect(figure().getAttribute('aria-label')).toBe('Match score 86 out of 100, Strong match');
  });

  it('fills the ring in proportion to the score', async () => {
    await render(25);

    const fill = figure().querySelector('.fill')!;
    const circumference = Number(fill.getAttribute('stroke-dasharray'));
    expect(Number(fill.getAttribute('stroke-dashoffset'))).toBeCloseTo(circumference * 0.75);
    expect(figure().classList).toContain('weak');
  });

  it('keeps an out-of-range score inside 0 to 100', async () => {
    await render(140);
    expect(figure().querySelector('strong')?.textContent).toBe('100');
  });
});
