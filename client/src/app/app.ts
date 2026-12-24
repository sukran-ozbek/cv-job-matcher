import { Component } from '@angular/core';
import { MatchPage } from './match/match-page';

@Component({
  selector: 'app-root',
  imports: [MatchPage],
  template: `
    <nav class="topbar">
      <span class="brand">✓ CV Job Matcher</span>
      <a href="https://github.com/sukran-ozbek/cv-job-matcher" class="muted" rel="noopener"
        >GitHub</a
      >
    </nav>
    <main class="container">
      <app-match-page />
    </main>
  `,
})
export class App {}
