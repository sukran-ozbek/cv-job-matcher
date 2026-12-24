import { Injectable, PendingTasks, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { MatchApi } from '../core/match-api';
import { MatchResponse, Sample, Status } from '../core/models';

/** The page's state in signals: what the server allows, the samples, and the last result. */
@Injectable()
export class MatchStore {
  private readonly api = inject(MatchApi);
  // Registering the requests as pending tasks lets the app (and the tests) know when the page has settled.
  private readonly pendingTasks = inject(PendingTasks);

  readonly status = signal<Status | null>(null);
  readonly samples = signal<Sample[]>([]);
  readonly loading = signal(false);
  readonly response = signal<MatchResponse | null>(null);
  readonly error = signal<string | null>(null);

  readonly isLive = computed(() => this.status()?.mode === 'live');
  readonly remainingToday = computed(
    () => this.response()?.remainingToday ?? this.status()?.remainingToday ?? null,
  );
  readonly outOfAllowance = computed(() => this.isLive() && this.remainingToday() === 0);

  load(): Promise<void> {
    return this.tracked(() => this.loadNow());
  }

  compare(cvText: string, jobText: string): Promise<void> {
    return this.tracked(() => this.compareNow(cvText, jobText));
  }

  private async tracked(work: () => Promise<void>): Promise<void> {
    const done = this.pendingTasks.add();
    try {
      await work();
    } finally {
      done();
    }
  }

  private async loadNow(): Promise<void> {
    try {
      const [status, samples] = await Promise.all([
        firstValueFrom(this.api.status()),
        firstValueFrom(this.api.samples()),
      ]);
      this.status.set(status);
      this.samples.set(samples);
    } catch (e) {
      this.error.set(messageOf(e));
    }
  }

  private async compareNow(cvText: string, jobText: string): Promise<void> {
    if (this.loading()) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      this.response.set(await firstValueFrom(this.api.match(cvText, jobText)));
    } catch (e) {
      this.error.set(messageOf(e));
    } finally {
      this.loading.set(false);
    }
  }

  clearResult(): void {
    this.response.set(null);
    this.error.set(null);
  }
}

function messageOf(e: unknown): string {
  return e instanceof Error ? e.message : 'Something went wrong. Please try again.';
}
