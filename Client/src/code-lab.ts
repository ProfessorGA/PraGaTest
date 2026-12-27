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
        >Language<select [(ngModel)]="draft.language" (change)="switch()">
          @for (l of languages; track l) {
            <option>{{ l }}</option>
          }
        </select></label
      >
      <label
        >Assignment<select [(ngModel)]="draft.task" (change)="loadTask()">
          @for (t of tasks; track t[0]) {
            <option>{{ t[0] }}</option>
          }
        </select></label
      >
    </div>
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
      <button class="primary" [disabled]="busy" (click)="run()">Run isolated test</button
      ><button class="soft" (click)="save.emit(value())">Save code</button
      ><button class="outline" (click)="review.emit(value())">AI review and complexity</button>
    </div>
    <p>
      Execution requires an authorized isolated runtime and external processing consent. Never submit
      secrets or private data.
    </p>
    @if (message) {
      <p class="callout">{{ message }}</p>
    }
    @if (result) {
      <pre
        >{{ result.status }}
{{ result.output }}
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
      'Aggregate orders',
      'In SQL, create orders(customer,amount), add two orders for A worth 4 and 7, and print the total by customer.',
      ' → A|11',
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
  get task() {
    return this.tasks.find((t) => t[0] === this.draft.task) || this.tasks[0];
  }
  ngOnInit() {
    this.draft = { task: this.tasks[0][0], language: 'Python', ...this.saved };
    if (!this.draft.code) this.loadTask();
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
        this.draft.code = this.value().code;
        this.view.destroy();
      }
      const { mount } = await import('./editor');
      this.view = await mount(this.container.nativeElement, this.draft.language, this.draft.code || '');
    } finally {
      this.busy = false;
    }
  }
  async run() {
    this.busy = true;
    this.result = null;
    this.message = '';
    try {
      this.result = await request('compile', this.value());
    } catch (e: any) {
      this.message = e.message;
    } finally {
      this.busy = false;
    }
  }
}
