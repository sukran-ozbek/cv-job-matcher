import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { MatchApi, toMessage } from './match-api';

describe('MatchApi', () => {
  let api: MatchApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(MatchApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts both texts to /api/match', async () => {
    const pending = firstValueFrom(api.match('my cv', 'the job'));

    const request = http.expectOne('/api/match');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ cvText: 'my cv', jobText: 'the job' });
    request.flush({ source: 'mock', remainingToday: null, result: { score: 1 } });

    expect((await pending).source).toBe('mock');
  });

  it("passes on the server's error message", async () => {
    const pending = firstValueFrom(api.match('a', 'b'));

    http
      .expectOne('/api/match')
      .flush({ error: 'The CV is too short.' }, { status: 400, statusText: 'Bad Request' });

    await expect(pending).rejects.toThrow('The CV is too short.');
  });
});

describe('toMessage', () => {
  const messageOf = async (error: HttpErrorResponse) =>
    firstValueFrom(toMessage(error)).catch((e: Error) => e.message);

  it('explains a network failure', async () => {
    expect(await messageOf(new HttpErrorResponse({ status: 0 }))).toContain(
      "Can't reach the server",
    );
  });

  it('falls back to a general message', async () => {
    expect(await messageOf(new HttpErrorResponse({ status: 500, error: 'oops' }))).toBe(
      'Something went wrong. Please try again.',
    );
  });
});
