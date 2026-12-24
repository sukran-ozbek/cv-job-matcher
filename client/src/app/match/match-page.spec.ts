import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatchApi } from '../core/match-api';
import { FakeMatchApi, liveStatus, responseWith, sample } from '../testing';
import { MatchPage } from './match-page';

describe('MatchPage', () => {
  let api: FakeMatchApi;
  let fixture: ComponentFixture<MatchPage>;
  const el = () => fixture.nativeElement as HTMLElement;
  const compareButton = () => el().querySelector('button[type="submit"]') as HTMLButtonElement;

  async function render() {
    TestBed.configureTestingModule({ providers: [{ provide: MatchApi, useValue: api }] });
    fixture = TestBed.createComponent(MatchPage);
    await fixture.whenStable();
  }

  function type(index: number, value: string) {
    const area = el().querySelectorAll('textarea')[index] as HTMLTextAreaElement;
    area.value = value;
    area.dispatchEvent(new Event('input'));
  }

  beforeEach(() => (api = new FakeMatchApi()));

  it('says it is in mock mode', async () => {
    await render();
    expect(el().querySelector('.mode')?.textContent).toContain('Mock mode');
  });

  it('keeps Compare off until both texts are long enough', async () => {
    await render();
    expect(compareButton().disabled).toBe(true);

    type(0, sample.cv);
    type(1, 'short');
    await fixture.whenStable();
    expect(compareButton().disabled).toBe(true);
    expect(el().querySelector('#job-hint')?.textContent).toContain('at least 50');

    type(1, sample.job);
    await fixture.whenStable();
    expect(compareButton().disabled).toBe(false);
  });

  it('fills both texts from a sample and shows the result after Compare', async () => {
    await render();

    (el().querySelector('.samples button') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect((el().querySelectorAll('textarea')[0] as HTMLTextAreaElement).value).toBe(sample.cv);

    compareButton().click();
    await fixture.whenStable();

    expect(api.matchCalls).toEqual([[sample.cv, sample.job]]);
    expect(el().querySelector('app-result-panel')).not.toBeNull();
    expect(el().querySelector('app-score-gauge strong')?.textContent).toBe('60');
  });

  it('shows the error from the server', async () => {
    api.matchResult = new Error('The AI service is busy right now.');
    await render();
    type(0, sample.cv);
    type(1, sample.job);
    await fixture.whenStable();

    compareButton().click();
    await fixture.whenStable();

    expect(el().querySelector('[role="alert"]')?.textContent).toContain('busy right now');
  });

  it('shows the remaining allowance in live mode and stops at zero', async () => {
    api.statusValue = liveStatus;
    api.matchResult = responseWith(70, { source: 'claude', remainingToday: 0 });
    await render();
    expect(el().querySelector('.mode')?.textContent).toContain('3 of 10 free analyses left today');

    type(0, sample.cv);
    type(1, sample.job);
    await fixture.whenStable();
    compareButton().click();
    await fixture.whenStable();

    expect(el().querySelector('.notice')?.textContent).toContain("used today's free analyses");
    expect(compareButton().disabled).toBe(true);
  });
});
