import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { operations } from './progress';
import { matchesSkill } from './career';
@Component({
  selector: 'cv-review',
  imports: [FormsModule],
  template: ` <div class="stack">
    <label
      >Import PDF or DOCX · 5 MB, 60 PDF pages, 50,000 characters
      <input type="file" [disabled]="busy" accept=".pdf,.docx" (change)="read($event)"
    /></label>
    <small
      >PDF and English OCR run locally. DOCX is processed in memory on the app server. No external AI or OCR
      receives this file. Check columns, dates and page coverage before accepting changes.</small
    >
    @if (busy) {
      <button type="button" class="outline" (click)="cancel.abort()">Cancel import</button>
    }
    @if (message) {
      <p role="status" class="callout">{{ message }}</p>
    }
    @if (sheets.length) {
      <div class="vgrid">
        <article>
          <h3>Original text · {{ sheets.length }} parts</h3>
          <div class="cvscroll">
            @for (s of sheets; track $index) {
              <label
                >{{ s.source }} {{ s.review
                }}<textarea rows="9" [attr.name]="'page' + $index" [(ngModel)]="s.text"></textarea>
              </label>
            }
          </div>
          <button type="button" class="outline" (click)="preview()">Review corrected text</button>
        </article>
        <article>
          <h3>Suggested changes</h3>
          <p>Check wording, dates and any conflicts. Unchecked fields are ignored.</p>
          <div class="cvscroll">
            @for (r of rows; track r.key) {
              <div class="stack">
                <b
                  >{{ r.key }} · {{ existing[r.key] ? 'Conflict · replaces existing value' : 'New field' }}</b
                >
                <small>Existing · {{ existing[r.key] || '—' }}</small>
                <small>Source · {{ r.source }} · Check extraction</small>
                <label
                  >Suggested {{ r.key
                  }}<textarea [attr.name]="'suggested' + r.key" rows="4" [(ngModel)]="r.suggested"></textarea>
                </label>
                <label class="inline"
                  ><input type="checkbox" [attr.name]="'accept' + r.key" [(ngModel)]="r.accept" />Accept
                  {{ r.key }}</label
                >
                <button type="button" class="text" (click)="r.accept = false; r.suggested = r.original">
                  Reject edit
                </button>
              </div>
            }
          </div>
        </article>
      </div>
      <p>
        {{ months }} distinct months in explicit MM/YYYY employment ranges. Check promotions, concurrent work,
        internships and ambiguous dates manually. Experience length will not change automatically.
      </p>
      <p>Unmatched skill terms · {{ unknown || 'None identified' }}</p>
      <button type="button" class="primary" [disabled]="!accepted.length" (click)="apply()">
        Apply selected fields ({{ accepted.length }})
      </button>
      <button type="button" class="text" (click)="sheets = []; rows = []; message = ''">
        Discard import
      </button>
    }
    @if (backup) {
      <button type="button" class="outline" (click)="undo()">Undo import</button>
    }
  </div>`,
  styles: [
    `
      .cvscroll {
        max-height: 470px;
        overflow: auto;
        overflow-wrap: anywhere;
      }
      .cvscroll > div {
        padding: 12px 0;
        border-bottom: 1px solid var(--line);
      }
      article {
        min-width: 0;
      }
    `,
  ],
})
export class CvReview {
  @Input() existing: any = {};
  @Input() skills: any[] = [];
  @Input() profile = false;
  @Output() commit = new EventEmitter<any>();
  cancel = new AbortController();
  message = '';
  busy = false;
  rows: any[] = [];
  sheets: any[] = [];
  backup: any;
  months = 0;
  unknown = '';
  fingerprint = '';
  get accepted() {
    return this.rows.filter((r) => r.accept);
  }
  ngOnDestroy() {
    this.cancel.abort();
  }
  async read(e: any) {
    const f = e.target.files[0];
    e.target.value = '';
    if (!f) return;
    this.busy = true;
    this.message = '';
    this.sheets = [];
    this.rows = [];
    this.cancel = new AbortController();
    const watchdog = setTimeout(() => this.cancel.abort(), 90000);
    try {
      if (f.size > 5000000) throw Error('Maximum file size is 5 MB.');
      const digest = Array.from(
        new Uint8Array(await crypto.subtle.digest('SHA-256', await f.arrayBuffer())),
      ).join('.');
      if (digest === this.fingerprint && !confirm('This document was already read. Re-import?')) return;
      const { readCV } = await import('./cv-reader');
      const signal = this.cancel.signal;
      this.sheets = await operations.track('Reading CV', (step) =>
        Promise.race([
          readCV(f, signal, step),
          new Promise<any[]>((_, reject) =>
            signal.addEventListener(
              'abort',
              () => reject(Error('Import interrupted. Retry with a smaller document.')),
              { once: true },
            ),
          ),
        ]),
      );
      this.fingerprint = digest;
      await this.preview();
    } catch (e: any) {
      this.message = e.message || 'Unable to read this file.';
    } finally {
      clearTimeout(watchdog);
      this.busy = false;
    }
  }
  async preview() {
    const { fields } = await import('./cv-reader');
    let r = fields(this.sheets);
    this.months = r.months;
    this.rows = r.rows;
    const terms = this.rows.find((x) => x.key === 'skills')?.suggested || '';
    this.unknown = terms
      .split(/[,;\n]/)
      .filter((t: string) => !this.skills.some((s) => matchesSkill(t, s.name)))
      .join(', ');
    if (this.profile) {
      for (const row of this.rows) if (row.key === 'experience') row.key = 'responsibilities';
      this.rows = this.rows.filter((r) =>
        ['name', 'location', 'education', 'projects', 'responsibilities'].includes(r.key),
      );
    }
    this.message =
      (this.sheets.some((s) => s.review) ? 'Partial or uncertain extraction. Check flagged parts. ' : '') +
      (this.profile
        ? 'Only matching profile text can be applied. Other sections remain in the source for manual review.'
        : 'Review every suggestion. No fields selected automatically.');
  }
  apply() {
    if (!confirm('Replace only ' + this.accepted.map((x) => x.key).join(', ') + '?')) return;
    this.backup = structuredClone(this.existing);
    this.commit.emit({
      ...this.existing,
      ...Object.fromEntries(this.accepted.map((r) => [r.key, r.suggested])),
    });
    this.sheets = [];
    this.rows = [];
    this.message = 'Selected fields applied to the draft.';
  }
  undo() {
    this.commit.emit(this.backup);
    this.backup = null;
    this.message = 'Restored the prior draft.';
  }
}
