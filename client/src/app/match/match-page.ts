import { Component, computed, inject, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Sample } from '../core/models';
import { MatchStore } from './match-store';
import { ResultPanel } from './result-panel';

@Component({
  selector: 'app-match-page',
  imports: [ReactiveFormsModule, ResultPanel],
  providers: [MatchStore],
  templateUrl: './match-page.html',
  styleUrl: './match-page.scss',
})
export class MatchPage implements OnInit {
  protected readonly store = inject(MatchStore);

  // The server checks the same limits; these just give feedback before sending.
  protected readonly form = new FormGroup({
    cv: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    job: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  private readonly values = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly min = computed(() => this.store.status()?.minInputChars ?? 50);
  protected readonly max = computed(() => this.store.status()?.maxInputChars ?? 12000);
  protected readonly cvLength = computed(() => (this.values().cv ?? '').trim().length);
  protected readonly jobLength = computed(() => (this.values().job ?? '').trim().length);
  protected readonly canSubmit = computed(
    () =>
      !this.store.loading() &&
      !this.store.outOfAllowance() &&
      this.inRange(this.cvLength()) &&
      this.inRange(this.jobLength()),
  );

  ngOnInit(): void {
    void this.store.load();
  }

  protected useSample(sample: Sample): void {
    this.form.setValue({ cv: sample.cv, job: sample.job });
    this.store.clearResult();
  }

  protected clear(): void {
    this.form.reset();
    this.store.clearResult();
  }

  protected submit(): void {
    if (!this.canSubmit()) return;
    const { cv, job } = this.form.getRawValue();
    void this.store.compare(cv, job);
  }

  protected hint(length: number): string {
    if (length === 0) return `${this.min()} to ${this.max().toLocaleString('en')} characters`;
    if (length < this.min()) return `${length} characters, at least ${this.min()} needed`;
    if (length > this.max())
      return `${length.toLocaleString('en')} characters, ${this.max().toLocaleString('en')} at most`;
    return `${length.toLocaleString('en')} characters`;
  }

  protected outOfRange(length: number): boolean {
    return length > 0 && !this.inRange(length);
  }

  private inRange(length: number): boolean {
    return length >= this.min() && length <= this.max();
  }
}
