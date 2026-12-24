import { TestBed } from '@angular/core/testing';
import { MatchApi } from '../core/match-api';
import { FakeMatchApi, liveStatus, responseWith } from '../testing';
import { MatchStore } from './match-store';

describe('MatchStore', () => {
  let api: FakeMatchApi;
  let store: MatchStore;

  beforeEach(() => {
    api = new FakeMatchApi();
    TestBed.configureTestingModule({
      providers: [MatchStore, { provide: MatchApi, useValue: api }],
    });
    store = TestBed.inject(MatchStore);
  });

  it('loads the status and the samples', async () => {
    await store.load();

    expect(store.status()?.mode).toBe('mock');
    expect(store.samples()).toHaveLength(1);
    expect(store.isLive()).toBe(false);
  });

  it('keeps the result of a comparison', async () => {
    await store.compare('cv', 'job');

    expect(api.matchCalls).toEqual([['cv', 'job']]);
    expect(store.response()?.result.score).toBe(60);
    expect(store.loading()).toBe(false);
    expect(store.error()).toBeNull();
  });

  it('shows the error and keeps no result when the comparison fails', async () => {
    api.matchResult = new Error('The AI service is busy right now.');

    await store.compare('cv', 'job');

    expect(store.error()).toBe('The AI service is busy right now.');
    expect(store.response()).toBeNull();
    expect(store.loading()).toBe(false);
  });

  it('tracks the daily allowance in live mode', async () => {
    api.statusValue = liveStatus;
    await store.load();
    expect(store.remainingToday()).toBe(3);

    api.matchResult = responseWith(70, { source: 'claude', remainingToday: 0 });
    await store.compare('cv', 'job');

    expect(store.remainingToday()).toBe(0);
    expect(store.outOfAllowance()).toBe(true);
  });

  it('never counts mock mode as out of allowance', async () => {
    await store.load();
    expect(store.outOfAllowance()).toBe(false);
  });
});
