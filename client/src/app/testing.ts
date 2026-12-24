import { Observable, of, throwError } from 'rxjs';
import { MatchApi } from './core/match-api';
import { MatchResponse, Sample, Status } from './core/models';

export const mockStatus: Status = {
  mode: 'mock',
  model: null,
  minInputChars: 50,
  maxInputChars: 12000,
  dailyLimitPerVisitor: null,
  remainingToday: null,
};

export const liveStatus: Status = {
  ...mockStatus,
  mode: 'live',
  model: 'claude-opus-5-6',
  dailyLimitPerVisitor: 10,
  remainingToday: 3,
};

export const sample: Sample = {
  id: 'backend-strong',
  title: '.NET developer → Backend Developer',
  description: 'A close fit with one gap.',
  cv: 'Backend developer with five years of C#, ASP.NET Core and PostgreSQL experience.',
  job: 'We need a developer with C#, ASP.NET Core, PostgreSQL, Docker and Kubernetes.',
};

export function responseWith(score: number, overrides: Partial<MatchResponse> = {}): MatchResponse {
  return {
    source: 'mock',
    remainingToday: null,
    result: {
      score,
      summary: 'A reasonable fit with two gaps.',
      matchedSkills: ['C#', 'PostgreSQL'],
      missingSkills: ['Docker', 'Kubernetes'],
      suggestions: ['Add your Docker work.', 'Name PostgreSQL in the summary.'],
    },
    ...overrides,
  };
}

/** Stands in for the HTTP API: records calls and answers with whatever the test set. */
export class FakeMatchApi implements Pick<MatchApi, 'status' | 'samples' | 'match'> {
  statusValue: Status = mockStatus;
  samplesValue: Sample[] = [sample];
  matchResult: MatchResponse | Error = responseWith(60);
  readonly matchCalls: [string, string][] = [];

  status(): Observable<Status> {
    return of(this.statusValue);
  }

  samples(): Observable<Sample[]> {
    return of(this.samplesValue);
  }

  match(cvText: string, jobText: string): Observable<MatchResponse> {
    this.matchCalls.push([cvText, jobText]);
    const result = this.matchResult;
    return result instanceof Error ? throwError(() => result) : of(result);
  }
}
