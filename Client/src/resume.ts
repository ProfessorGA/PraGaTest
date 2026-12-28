import { Component, Input, Output, EventEmitter } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TitleCasePipe } from '@angular/common';
import { CvReview } from './cv';
import { request } from './request';
import { compose, sections } from './career';
@Component({
  selector: 'resume-draft',
  imports: [FormsModule, TitleCasePipe, CvReview],
  template: ` <div class="stack">
    <cv-review [existing]="draft" [skills]="skills" (commit)="change($event)" />
    <div class="chips">
      <label
        >Role variant<select [ngModel]="key" (ngModelChange)="open($event)">
          @for (k of variants; track k) {
            <option [value]="k">{{ k }}</option>
          }
        </select></label
      >
      <button class="soft" (click)="fork()">Copy for another role</button>
    </div>
    <div class="vgrid">
      <div class="stack">
        @for (k of order; track k; let i = $index) {
          <label
            >{{ k | titlecase
            }}<textarea
              [rows]="k === 'experience' ? 6 : 2"
              [ngModel]="draft[k]"
              (ngModelChange)="edit(k, $event)"
            ></textarea>
          </label>
          <div class="chips">
            @if (i > 1) {
              <button class="text" (click)="move(i)" [attr.aria-label]="'Move ' + k + ' up'">
                ↑ Move up
              </button>
            }
            @if (['experience', 'projects', 'internships'].includes(k)) {
              <button class="text" (click)="entry = k">
                + Add {{ k === 'projects' ? 'project' : 'employer' }}
              </button>
            }
            @if (k === 'summary' && ai) {
              <button class="text" (click)="rewrite()" [disabled]="!draft.summary">Suggest rewrite</button>
            }
          </div>
          @if (entry === k) {
            <label>Organization or project<input [(ngModel)]="company" /></label
            ><label>Position and dates<input [(ngModel)]="dates" /></label
            ><label
              >Responsibilities or results, one per line<textarea [(ngModel)]="bullets"></textarea>
            </label>
            <button class="outline" (click)="append()" [disabled]="!company.trim()">Add entry</button>
          }
          @if (k === 'summary' && revision) {
            <article class="callout">
              <b>Proposed replacement</b>
              <p>{{ revision }}</p>
              Check every claim against the original above.
              <button class="soft" (click)="edit('summary', revision); revision = ''">Accept rewrite</button
              ><button class="text" (click)="revision = ''">Reject</button>
            </article>
          }
        }
      </div>
      <div>
        <h3>ATS preview · single column</h3>
        <article style="white-space:pre-wrap;overflow-wrap:anywhere">{{ preview(draft) }}</article>
      </div>
    </div>
    <small role="status">{{ status }}</small>
    <button class="primary" (click)="checkpoint()">Save resume</button>
    @for (h of history; track h.key) {
      <details>
        <summary>Saved version · {{ h.value.saved }}</summary>
        <p style="white-space:pre-wrap">{{ preview(h.value) }}</p>
        <button class="outline" (click)="restore(h.value)">Restore version</button>
      </details>
    }
  </div>`,
})
export class ResumeDraft {
  @Input() draft: any;
  @Input() files: any[] = [];
  @Input() skills: any[] = [];
  @Input() ai = false;
  @Output() draftChange = new EventEmitter<any>();
  key = 'main';
  saved: any[] = [];
  status = '';
  preview = compose;
  timer: any;
  queue = Promise.resolve();
  entry = '';
  company = '';
  dates = '';
  bullets = '';
  revision = '';
  ngOnInit() {
    this.saved = this.files.filter((x) => x.kind === 'Resume');
    this.remember('main', this.draft);
  }
  get order() {
    return sections(this.draft);
  }
  get variants() {
    return this.saved.filter((x) => !x.key.startsWith('version-')).map((x) => x.key);
  }
  get history() {
    return this.saved.filter((x) => x.key.startsWith('version-') && x.value.variant === this.key);
  }
  remember(key: string, value: any) {
    this.saved = [{ key, value }, ...this.saved.filter((x) => x.key !== key)];
  }
  edit(k: string, value: string) {
    this.change({ ...this.draft, [k]: value });
  }
  change(v: any) {
    this.draft = v;
    this.draftChange.emit(v);
    this.remember(this.key, v);
    clearTimeout(this.timer);
    this.status = 'Saving draft…';
    this.timer = setTimeout(() => this.flush(), 1000);
  }
  move(i: number) {
    const order = this.order;
    [order[i], order[i - 1]] = [order[i - 1], order[i]];
    this.change({ ...this.draft, order });
  }
  append() {
    this.edit(
      this.entry,
      [
        this.draft[this.entry],
        this.company,
        this.dates,
        ...this.bullets
          .split('\n')
          .filter(Boolean)
          .map((x) => '• ' + x),
      ]
        .filter(Boolean)
        .join('\n'),
    );
    this.entry = this.company = this.dates = this.bullets = '';
  }
  async rewrite() {
    if (!confirm('Send only the summary to the configured AI provider for rewriting?')) return;
    const summary = this.draft.summary;
    try {
      const r = await request('coach', { kind: 'Resume', text: summary, language: 'English' });
      if (this.draft.summary === summary) this.revision = r.revision || '';
    } catch (e: any) {
      this.status = e.message;
    }
  }
  flush() {
    clearTimeout(this.timer);
    this.timer = null;
    this.persist(this.key, this.draft);
  }
  persist(key: string, data: any) {
    this.queue = this.queue
      .then(async () => {
        await request('file', { kind: 'Resume', key, data });
        if(key.startsWith('version-')||!this.saved.find(x=>x.key===key)) this.remember(key, data);
        this.status = 'Saved privately · ' + key;
      })
      .catch((e) => {
        this.status = 'Save failed. ' + e.message;
      });
  }
  checkpoint() {
    this.flush();
    this.persist('version-' + crypto.randomUUID(), {
      ...this.draft,
      variant: this.key,
      saved: new Date().toLocaleString(),
    });
  }
  restore(v: any) {
    if (confirm('Replace this draft with the selected version?')) {
      this.checkpoint();
      this.change({ ...v });
    }
  }
  open(k: string) {
    if (this.timer) this.flush();
    const v = this.saved.find((x) => x.key === k)?.value;
    this.key = k;
    this.revision = this.entry = '';
    this.change(v || structuredClone(this.draft));
  }
  fork() {
    const name = prompt('Target role')?.trim();
    if (name && name.length <= 60 && !this.variants.includes(name) && !name.startsWith('version-'))
      this.open(name);
  }
  ngOnDestroy() {
    if (this.timer) this.flush();
  }
}
