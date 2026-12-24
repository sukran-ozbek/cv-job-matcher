import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { MatchResponse, Sample, Status } from './models';

@Injectable({ providedIn: 'root' })
export class MatchApi {
  private readonly http = inject(HttpClient);

  status(): Observable<Status> {
    return this.http.get<Status>('/api/status').pipe(catchError(toMessage));
  }

  samples(): Observable<Sample[]> {
    return this.http.get<Sample[]>('/api/samples').pipe(catchError(toMessage));
  }

  match(cvText: string, jobText: string): Observable<MatchResponse> {
    return this.http
      .post<MatchResponse>('/api/match', { cvText, jobText })
      .pipe(catchError(toMessage));
  }
}

/** Turns an HTTP error into an Error whose message can be shown as it is. */
export function toMessage(error: HttpErrorResponse): Observable<never> {
  const serverMessage = typeof error.error?.error === 'string' ? error.error.error : null;
  const message =
    serverMessage ??
    (error.status === 0
      ? "Can't reach the server. Is the API running?"
      : 'Something went wrong. Please try again.');
  return throwError(() => new Error(message));
}
