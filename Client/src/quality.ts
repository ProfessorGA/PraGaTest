import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { request } from './request';
@Component({
  selector: 'quality-panel',
  imports: [CommonModule, FormsModule],
  template: ` <section class="card stack">
    <h3>Catalog and source quality</h3>
    @if (source) {
      <p>
        AI {{ source.available ? 'configured' : 'unavailable' }} · Jobs
        {{ source.jobs ? 'configured' : 'unavailable' }} · Runner
        {{ source.sandbox ? 'configured' : 'unavailable' }}
      </p>
      <p>
        Latest market update {{ (source.last | date: 'medium') || '—' }} · {{ source.retry }} due to retry ·
        {{ source.pending }} drafts · {{ source.failures }} provider failures in 24h ·
        {{ source.tokensPerDay }} tokens/day
      </p>
      <p>{{ roles }}</p>
      <button class="outline" [disabled]="busy" (click)="retry()">Retry due feeds</button>
    }
    <details>
      <summary>Coverage · {{ ready }} of {{ coverage.length }} roles ready</summary>
      @for (r of coverage; track r.id) {
        <p>
          {{ r.role }} · {{ r.skills }} skills · {{ r.families }} families · {{ r.applied }} practical ·
          {{ r.interviews }} interview · {{ r.ready ? 'Ready' : 'Review required' }}
        </p>
      }
    </details>
    <details>
      <summary>Review catalog changes</summary>
      <div class="stack">
        <p>
          Preview affected roles before publishing. Merging moves mappings to an existing skill. Retiring
          hides the skill from new work. Existing submissions retain their original question.
        </p>
        <label
          >Action<select [(ngModel)]="action" (change)="preview = null">
            @for (a of ['Import', 'Merge', 'Retire', 'Rollback', 'Correct', 'Reverse']; track a) {
              <option>{{ a }}</option>
            }
          </select></label
        >
        @if (action === 'Import') {
          <label
            >Role ID, skill name, importance · one row per line<textarea
              [(ngModel)]="text"
              placeholder="12,SQL,90"
            ></textarea>
          </label>
        } @else if (action === 'Merge' || action === 'Retire') {
          <label
            >Skill<select [(ngModel)]="id">
              @for (s of skills; track s.id) {
                <option [ngValue]="s.id">{{ s.name }}</option>
              }
            </select></label
          >
          @if (action === 'Merge') {
            <label
              >Merge into<select [(ngModel)]="target">
                @for (s of skills; track s.id) {
                  <option [ngValue]="s.id">{{ s.name }}</option>
                }
              </select></label
            >
          }
        } @else {
          <label
            >{{ action === 'Correct' ? 'Question ID' : 'Revision ID' }}<input type="number" [(ngModel)]="id"
          /></label>
          @if (action === 'Correct') {
            <label>Correct answer from the options<input [(ngModel)]="text" /></label>
          }
        }
        <label>Review reason<input [(ngModel)]="reason" /></label
        ><button class="outline" (click)="act(false)">Preview affected roles</button>
        @if (preview) {
          <p>{{ preview.summary }}</p>
          <button class="primary" [disabled]="busy" (click)="act(true)">Confirm reviewed change</button>
        }
      </div>
    </details>
    <p aria-live="polite">{{ message }}</p>
  </section>`,
})
export class QualityPanel {
  @Input() catalog: any[] = [];
  coverage: any[] = [];
  source: any;
  busy = false;
  message = '';
  id = 0;
  target = 0;
  text = '';
  reason = '';
  action = 'Import';
  preview: any;
  get ready() {
    return this.coverage.filter((r) => r.ready).length;
  }
  get skills() {
    return this.catalog.filter((x) => x.kind === 'Skill');
  }
  get roles() {
    return this.catalog
      .filter((x) => this.source.affected.includes(x.id))
      .map((x) => x.name)
      .join(', ');
  }
  ngOnInit() {
    this.load();
  }
  async load() {
    try {
      this.source = await request('admin/publication');
      this.coverage = await request('admin/coverage');
    } catch (e: any) {
      this.message = e.message;
    }
  }
  async retry() {
    this.busy = true;
    try {
      await request('admin/retry', {});
      await this.load();
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
  async act(confirm: boolean) {
    this.busy = true;
    try {
      const v = await request('admin/editorial', {
        id: this.id,
        target: this.target,
        text: this.text,
        reason: this.reason,
        action: this.action,
        token: confirm ? this.preview.token : '',
      });
      this.preview = confirm ? null : v;
      this.message = confirm ? 'Recorded revision ' + v.revision : '';
      if (confirm) await this.load();
    } catch (e: any) {
      this.message = e.message;
      this.preview = null;
    } finally {
      this.busy = false;
    }
  }
}
