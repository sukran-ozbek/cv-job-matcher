import { Component, computed, input } from '@angular/core';
import { verdictFor, verdictLabels } from '../core/models';

/** A ring that fills to the score, coloured by verdict. */
@Component({
  selector: 'app-score-gauge',
  template: `
    <figure class="gauge" [class]="verdict()" role="img" [attr.aria-label]="ariaLabel()">
      <svg viewBox="0 0 120 120" aria-hidden="true">
        <circle class="track" cx="60" cy="60" r="52" />
        <circle
          class="fill"
          cx="60"
          cy="60"
          r="52"
          [attr.stroke-dasharray]="circumference"
          [attr.stroke-dashoffset]="offset()"
        />
      </svg>
      <div class="value">
        <strong>{{ clamped() }}</strong><span>/100</span>
      </div>
      <figcaption>{{ label() }}</figcaption>
    </figure>
  `,
  styleUrl: './score-gauge.scss',
})
export class ScoreGauge {
  readonly score = input.required<number>();

  protected readonly circumference = 2 * Math.PI * 52;
  protected readonly clamped = computed(() => Math.max(0, Math.min(100, Math.round(this.score()))));
  protected readonly verdict = computed(() => verdictFor(this.clamped()));
  protected readonly label = computed(() => verdictLabels[this.verdict()]);
  protected readonly offset = computed(() => this.circumference * (1 - this.clamped() / 100));
  protected readonly ariaLabel = computed(
    () => `Match score ${this.clamped()} out of 100, ${this.label()}`,
  );
}
