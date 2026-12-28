import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
@Component({
  selector: 'daily-brief',
  imports: [CommonModule],
  template: ` <section class="card stack">
    <div class="between">
      <h3>What changed today?</h3>
      <span class="pill">{{
        s.market ? (s.todaySource?.status==='Live'?'Live listings':'Cached listings') : s.todaySource?.status === 'Retry' ? 'Retry scheduled' : 'Editorial'
      }}</span>
    </div>
    @if (change) {
      <p>{{ change }}</p>
    } @else {
      <p>
        No reliable market change to report.
        {{
          task?.proof?.status === 'Stale'
            ? 'Refresh older evidence.'
            : task?.proof?.sufficient
              ? 'Apply your current skill to a new case.'
              : 'Establish a baseline for a target requirement.'
        }}
      </p>
    }
    <small
      >{{ s.market ? s.market.source + ' · ' + count + ' listings' : 'Market data unavailable' }} · Last
      successful update {{ (s.market?.created | date: 'medium') || '—' }} · {{ s.zone }}</small
    >
    @if (task) {
      <a [href]="'#/lesson/' + task.id">Practise {{ task.name }} →</a>
    }
  </section>`,
})
export class Today {
  @Input() s: any;
  task: any;
  count = 0;
  change = '';
  ngOnChanges() {
    this.task = [...this.s.skills].sort((a, b) => b.priority - a.priority)[0];
    this.count = JSON.parse(this.s.market?.references || '[]').length;
    this.change = this.s.emerging?.length
      ? 'Emerging skills to explore · ' + this.s.emerging.join(', ') + '. Your existing marks are unchanged.'
      : '';
  }
}
