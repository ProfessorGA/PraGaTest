import { Component, Input, Output, EventEmitter, ViewChild, ElementRef } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { request } from './request';
@Component({
  selector: 'code-lab',
  imports: [FormsModule],
  template: ` <article class="card stack">
    <h1>Coding workspace</h1>
    <div class="fields">
      <label
        >Language<select [(ngModel)]="draft.language" (ngModelChange)="switch()" [disabled]="busy">
          @for (l of languages; track l) {
            <option [value]="l">
              {{ l === 'SQL' ? 'SQL · SQLite' : l }} · {{ status(l)?.version || 'Editor only' }}
            </option>
          }
        </select></label
      >
      <label
        >Assignment<select [(ngModel)]="draft.task" (ngModelChange)="switch()" [disabled]="busy">
          @for (t of compatible; track t[0]) {
            <option>{{ t[0] }}</option>
          }
        </select></label
      >
    </div>
    <p>{{ runtime?.status || 'Checking installed runtimes…' }} · {{ runtime?.version }}</p>
    <p>
      New to coding? Start with Debugging. Read the sample input, predict the result, then select a test. Run
      compares your output with the sample. Submit uses private tests.
    </p>
    <h3>{{ task[1] }}</h3>
    <p>{{ task[2] }}</p>
    <div class="chips">
      @for (pair of task.slice(3); track $index) {
        <button class="soft sm" (click)="sample(pair)">Test {{ $index + 1 }} · {{ pair }}</button>
      }
    </div>
    <div class="editor" #editor></div>
    <div class="fields">
      <label>Input<textarea [(ngModel)]="draft.input"></textarea></label
      ><label>Expected output<textarea [(ngModel)]="draft.expected"></textarea></label>
    </div>
    <div class="chips">
      <button class="primary" [disabled]="busy || !runtime?.id" (click)="run()">Run isolated test</button
      ><button class="primary" [disabled]="busy || !runtime?.id" (click)="submit()">
        Submit for assessment</button
      ><button class="soft" (click)="save.emit({ ...value(), drafts: cache })">Save code</button
      ><button class="outline" (click)="review.emit(value())">AI review and complexity</button>
    </div>
    <p>
      Execution requires an authorized isolated runtime and external processing consent. Never submit secrets
      or private data.
    </p>
    @if (message) {
      <p class="callout">{{ message }}</p>
    }
    @if (result) {
      <pre
        >{{ result.status }}
Expected · {{ result.expected }}
Actual · {{ result.output }}
{{ result.error }}
{{ result.time }} s · {{ result.memory }} KB</pre>
    }
  </article>`,
})
export class CodeLab {
  @Input() languages: string[] = [];
  @Input() saved: any;
  @Output() save = new EventEmitter();
  @Output() review = new EventEmitter();
  @ViewChild('editor') container!: ElementRef;
  tasks = [
    [
      'Algorithms',
      'Find the first unique integer',
      'Read space-separated integers. Print the first occurring once or -1. Explain your time and memory costs.',
      '2 4 2 9 → 4',
      '4 4 → -1',
    ],
    [
      'Debugging',
      'Fix an off-by-one error',
      'A loop visits indexes 0 through length inclusive. Repair the bound and print the sum, including the one-element case.',
      '7 → 7',
      '1 2 3 → 6',
    ],
    [
      'Refactoring',
      'Deduplicate without sorting',
      'Replace a nested duplicate scan with one pass. Preserve input order.',
      'a b a → a b',
      'x x → x',
    ],
    [
      'Database queries',
      'Reconcile orders · SQLite',
      'The isolated database contains orders A 4, A 7, B 2 and payments A 6, B 2. Return customer and outstanding balance for unpaid accounts in customer order.',
      'sample → A|5',
    ],
    [
      'API design',
      'Normalize an order request',
      'Read a request ID and integer quantity. Validate the quantity and return an HTTP-style status. Explain how you would handle a duplicate.',
      'A 0 → 400',
      'B 5 → 201',
    ],
  ];
  draft: any = {};
  view: any;
  message = '';
  result: any;
  busy = false;
  cache: Record<string, any> = {};
  selected = '';
  registry: any[] = [];
  status(l: string) {
    return this.registry.find((x) => x.language === l);
  }
  get runtime() {
    return this.status(this.draft.language);
  }
  get compatible() {
    return this.tasks.filter((t) => (t[0] === 'Database queries') === (this.draft.language === 'SQL'));
  }
  get task() {
    return this.compatible.find((t) => t[0] === this.draft.task) || this.compatible[0];
  }
  ngOnInit() {
    const { drafts, ...rest } = this.saved || {};
    this.cache = drafts || {};
    this.draft = { language: 'Python', task: 'Debugging', ...rest };
    if (rest.code) this.cache[this.draft.language + '/' + this.task[0]] = this.draft;
  }
  async ngAfterViewInit() {
    await this.switch();
  }
  ngOnDestroy() {
    this.view?.destroy();
  }
  sample(pair: string) {
    [this.draft.input, this.draft.expected] = pair.split(' → ');
  }
  loadTask() {
    this.sample(this.task[3]);
    this.result = null;
  }
  value() {
    return { ...this.draft, code: this.view?.state.doc.toString() || '' };
  }
  async switch() {
    this.busy = true;
    try {
      if (this.view) {
        this.cache[this.selected] = {
          code: this.value().code,
          input: this.draft.input,
          expected: this.draft.expected,
        };
        this.view.destroy();
      }
      if (!this.registry.length)
        try {
          this.registry = await request('runtimes');
        } catch {
          this.message = 'Runtime discovery failed. Editor only.';
        }
      this.draft.task = this.task[0];
      this.selected = this.draft.language + '/' + this.draft.task;
      this.loadTask();
      Object.assign(this.draft, { code: this.runtime?.template || '' }, this.cache[this.selected] || {});
      const { mount } = await import('./editor');
      this.view = await mount(this.container.nativeElement, this.draft.language, this.draft.code || '');
    } finally {
      this.busy = false;
    }
  }
  async submit() {
    this.busy = true;
    try {
      const value = this.value();
      const { id } = await request('start', {
        mode: 'Coding challenge',
        format: 'Coding',
        count: 1,
        language: value.language,
        task: value.task,
      });
      const session = await request('session/' + id);
      await request('answer', { id: session.questions[0].id, flag: false, value: value.code });
      location.hash = '/session/' + id;
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
  async run() {
    this.busy = true;
    this.result = null;
    this.message = '';
    try {
      this.result = { ...(await request('compile', this.value())), expected: this.draft.expected };
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
}
