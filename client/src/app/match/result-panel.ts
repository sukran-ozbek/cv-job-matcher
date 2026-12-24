import { Component, computed, input, signal } from '@angular/core';
import { MatchResponse } from '../core/models';
import { ScoreGauge } from './score-gauge';

@Component({
  selector: 'app-result-panel',
  imports: [ScoreGauge],
  templateUrl: './result-panel.html',
  styleUrl: './result-panel.scss',
})
export class ResultPanel {
  readonly response = input.required<MatchResponse>();

  protected readonly result = computed(() => this.response().result);
  protected readonly sourceLabel = computed(() =>
    this.response().source === 'claude'
      ? 'Analysed by Claude'
      : 'Mock mode: keyword matching, no AI',
  );
  protected readonly copied = signal(false);

  protected async copySuggestions(): Promise<void> {
    const text = this.result()
      .suggestions.map((s) => `- ${s}`)
      .join('\n');
    try {
      await navigator.clipboard.writeText(text);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      // Clipboard access can be blocked; the list is still on screen to copy by hand.
    }
  }
}
