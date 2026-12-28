import { Component, Input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { request } from './request';

const cases = [
  [
    'Technical decision',
    'A release made an order API slower. What did you do, and how did you know the change helped?',
    'Distinguish diagnosis from a guess. Explain your own action, the evidence for choosing SQL, and what you compared afterward.',
    'What did you measure before and after the change?',
    'I checked [evidence], traced the delay to [cause], changed [specific step] and verified [actual outcome].',
  ],
  [
    'Stakeholder update',
    'A dependency will delay a project milestone. How would you inform the sponsor?',
    'Make the impact, options, recommendation and next update clear.',
    'Which decision did you ask the sponsor to make, and by when?',
    '[Dependency] affects [milestone]. I checked [impact]. I recommend [option] because [trade-off]. Please confirm [decision] by [date]. I will update you at [time].',
  ],
  [
    'Introduction',
    'What experience best prepares you for this role?',
    'Connect one relevant responsibility to a verified example.',
    'Which detail shows your contribution?',
    'I worked on [scope]. My responsibility was [task]. I can show [evidence] relevant to [requirement].',
  ],
  [
    'Technical explanation',
    'How would you explain a difficult concept in your work to a new colleague?',
    'Define the problem in plain English, give an example and check understanding.',
    'How would you check they understood?',
    '[Concept] solves [problem]. For example, [real example]. I would ask [check].',
  ],
  [
    'Conflict',
    'Two colleagues disagree about a priority. What did you do?',
    'Show how you listened, identified constraints and resolved the disagreement.',
    'How did you confirm agreement?',
    'When [conflict] arose I needed to [task]. I checked [concerns], proposed [action] and observed [result].',
  ],
  [
    'Ownership',
    'Describe a risk that you took responsibility for.',
    'Separate your responsibility from the team’s actions.',
    'Which decision was yours alone?',
    'I noticed [risk]. My remit was [task]. I took [action] and checked [result].',
  ],
  [
    'Project decision',
    'Which option did you reject on a recent project and why?',
    'Compare alternatives using a real constraint.',
    'What evidence would reverse that decision?',
    'For [problem] I compared [options], chose [decision] because [constraint] and verified [outcome].',
  ],
  [
    'Failure',
    'What did you learn from a mistake?',
    'Explain what changed and how you checked for recurrence.',
    'What is different in your process today?',
    'During [situation] I missed [task]. I corrected [action] and checked [result].',
  ],
  [
    'Customer escalation',
    'How did you handle an upset customer when a fix was uncertain?',
    'Acknowledge impact, give a realistic commitment and close the loop.',
    'How did you keep that commitment?',
    'I acknowledged [impact], took ownership of [task], agreed [update] and confirmed [outcome].',
  ],
  [
    'HR',
    'Why do you want this position now?',
    'Link the work to your experience and a specific learning goal.',
    'Which requirement would stretch you?',
    '[Requirement] connects to [actual experience]. I want to develop [skill] through [work].',
  ],
];
@Component({
  selector: 'communication-challenge',
  imports: [FormsModule],
  template: ` <article class="card stack">
    <h2>Interview Communication Challenge</h2>
    <small>Optional practice · reviewed checklist · no XP or technical grade</small>
    <p>
      {{ profession }} → {{ job.role }} · {{ job.level }} · {{ years || 'No paid experience' }}
      {{ years ? 'years' : '' }}
    </p>
    @if (job.body || resume.projects) {
      <details>
        <summary>Use a confirmed example</summary>
        <p>{{ job.body }}</p>
        <p>{{ resume.projects }}</p>
        <p>{{ resume.experience }}</p>
      </details>
    }
    <label
      >Practice scenario<select [(ngModel)]="i" (change)="reset()">
        @for (c of cases; track c[0]) {
          <option [ngValue]="$index">{{ c[0] }}</option>
        }
      </select></label
    >
    <label class="inline"><input type="checkbox" [(ngModel)]="ml" />മലയാളം explanations</label>
    <h3>{{ question }}</h3>
    @if (!years) {
      <p>
        Use a course, a school project or volunteer work. For example, “In [class], I built [project]. I was
        responsible for [task]. I checked it by [method].”
      </p>
    }
    <p>{{ method }}</p>
    @if (ml) {
      <p lang="ml">
        {{
          method.startsWith('STAR')
            ? 'സാഹചര്യം, ചുമതല, സ്വന്തം നടപടി, ഫലം എന്നിവ ക്രമത്തിൽ പറയുക.'
            : 'പ്രശ്നം, സാധ്യതകൾ, തീരുമാനം, ഫലം പരിശോധിച്ച വിധം എന്നിവ വിശദീകരിക്കുക.'
        }}
        തെളിവില്ലാത്ത വിവരങ്ങൾ ചേർക്കരുത്.
      </p>
    }
    <label
      >Practice answer in English<textarea rows="4" maxlength="2400" [(ngModel)]="answer"></textarea>
    </label>
    <button class="primary" [disabled]="!answer.trim() || busy" (click)="check()">Review answer</button>
    @if (error) {
      <p role="alert">{{ error }}</p>
    }
    @if (latest) {
      <h3>Practice feedback</h3>
      <p><b>Intent and evidence to check</b> · {{ scenario[2] }}</p>
      <p>{{ feedback }}</p>
      <p>Phrase to revisit · “{{ quote }}”</p>
      <p><b>Model structure</b> · {{ model }}</p>
      <p>
        {{
          unknown
            ? 'Stating uncertainty protects accuracy. Give a concrete next check.'
            : 'Concrete actions distinguish your contribution and let the interviewer verify the outcome. Replace brackets only with facts you can defend.'
        }}
      </p>
      <small
        >Technical correctness has not been assessed. Check relevance, clarity, structure, ownership,
        evidence, concision and professional tone.</small
      >
      <div class="chips">
        <button class="outline" (click)="answer = latest">Try again</button>
        <button class="outline" (click)="compare = !compare" [disabled]="attempts.length < 2">
          Compare versions
        </button>
        <button class="soft" (click)="follow = true; answer = ''; compare = false">Follow-up</button>
        <button class="primary" (click)="i = (i + 1) % cases.length; reset()">Next question</button>
      </div>
      @if (compare) {
        <div class="vgrid">
          @for (t of attempts.slice(-2); track $index) {
            <article>
              <b>{{ $first ? 'Previous' : 'Latest' }}</b>
              <p>{{ t.answer }}</p>
              <p>{{ scenario[2] }}</p>
            </article>
          }
        </div>
        <p>
          New wording · {{ added || 'No new wording' }}. Which gap does it address? Check both versions
          against the same criteria above.
        </p>
      }
    }
  </article>`,
})
export class Challenge {
  @Input() job: any;
  @Input() resume: any;
  @Input() profession = '';
  @Input() years = 0;
  @Input() history: any;
  cases = cases;
  i = 0;
  ml = false;
  compare = false;
  answer = '';
  follow = false;
  busy = false;
  error = '';
  records: any[] = [];
  ngOnInit() {
    this.records = this.history?.items || [];
    if (!this.years) this.i = 2;
    else if (/coordinat|manager|analyst|support|designer/i.test(this.job.role)) this.i = 1;
  }
  reset() {
    this.answer = '';
    this.follow = this.compare = false;
  }
  get scenario() {
    return cases[this.i];
  }
  get question() {
    return this.scenario[this.follow ? 3 : 1];
  }
  get method() {
    return [0, 1, 3, 6].includes(this.i)
      ? 'Problem → options → decision → verification'
      : 'STAR · situation → task → action → result';
  }
  get attempts() {
    return this.records.filter((x) => x.question === this.question && x.role === this.job.role);
  }
  get latest() {
    return this.attempts.at(-1)?.answer || '';
  }
  get quote() {
    return (
      this.latest
        .split(/[.!?]/)
        .find((s: string) => s.trim())
        ?.trim() || this.latest
    );
  }
  get unknown() {
    return /don['’]?t know|unsure|not sure/i.test(this.latest);
  }
  get model() {
    return this.unknown
      ? 'I don’t know yet. I would check [source], test [assumption] and report [finding].'
      : this.scenario[4];
  }
  get feedback() {
    if (this.unknown) return 'You were candid about uncertainty. Add how you would verify the answer.';
    if (this.i === 0 && /sql/i.test(this.latest))
      return 'You identified the component. Explain your own action, the evidence for choosing SQL, and what you compared afterward.';
    if (this.i === 1 && /delay|late/i.test(this.latest))
      return 'You named the schedule risk. Check whether the sponsor knows the impact, decision deadline and next update.';
    return 'Build on your opening point. Check it against the question and replace vague claims with one verifiable example.';
  }
  get added() {
    const before = new Set(this.attempts.at(-2)?.answer.split(/\s+/));
    return this.latest
      .split(/\s+/)
      .filter((t: string) => !before.has(t))
      .join(' ');
  }
  async check() {
    this.busy = true;
    this.error = '';
    this.compare = false;
    const item = { question: this.question, answer: this.answer.trim(), role: this.job.role };
    const items = [...this.records, item];
    try {
      await request('file', { kind: 'Interview', key: 'challenge', data: { items } });
      this.records = items;
    } catch (e: any) {
      this.error = e.message;
    } finally {
      this.busy = false;
    }
  }
}
