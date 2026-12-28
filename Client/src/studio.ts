import { Component, Input, Output, EventEmitter, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { request } from './request';
import {Challenge} from './challenge';
import {ResumeDraft} from './resume';
import { CodeLab } from './code-lab';
import { Room } from './room';
import { practice, compose, jobMatch, paths, scoreReply, rounds, communication } from './career';
import { translateNav } from './languages';

@Component({
  selector: 'career-studio',
  standalone: true,
  imports: [CommonModule, FormsModule, CodeLab, Room,ResumeDraft,Challenge],
  templateUrl: './studio.html',
})
export class Studio {
  @Input() s: any;
  @Input() view = '';
  @Output() refresh = new EventEmitter();
  data: any;
  files: any[] = [];
  loading = false;
  message = '';
  error = '';
  advice: any;
  allPaths: any[] = [];
  categories = [
    'Immediate Career Opportunities',
    'Next Career Progression',
    'Long-Term Future Opportunities',
  ];
  job: any = {};
  resume: any = {};
  interests: any = {};
  prefs: any = {};
  note: any = {};
  card: any = {};
  match: any;
  role = '';
  today = '';
  remaining = 0;
  draft = '';
  feedback = '';
  practice = practice;
  compose = compose;
  rounds = rounds;
  english = communication;
  exercise = communication[0];
  game: any = {};
  reveal = false;
  filter = '';
  translateNav = translateNav;
  language = 'English';
  original = '';
  translated = '';
  displayTranslation = false;
  ready = false;
  math = Math;
  category(i: number) {
    return this.allPaths.filter((x) => x.category === i);
  }
  recalculate() {
    this.allPaths = paths(this.s, this.interests.focus);
    this.run(async () => {
      await this.store('Interest', this.interests);
      await this.store('Career', { paths: this.allPaths.map((x) => x.id) });
    });
  }
  jobKey(j: any) {
    return j.url.slice(-78);
  }
  editNote(n: any) {
    this.note = { ...n };
    window.scrollTo(0, 0);
  }
  name(id: number) {
    return this.s.cat.find((e: any) => e.id === id)?.name || '—';
  }
  get date() {
    return new Intl.DateTimeFormat('sv-SE', { timeZone: this.s.zone }).format(new Date());
  }
  get text() {
    return compose(this.resume);
  }
  get roleSkills() {
    return this.s.skills.map((x: any) => x.name).join(', ');
  }
  get ats() {
    const terms = this.match?.skills || [];
    return terms.length ? Math.round((100 * (terms.length - this.missing.length)) / terms.length) : null;
  }
  get missing() {
    return (this.match?.skills || []).filter(
      (x: any) => !this.text.toLowerCase().includes(x.toLowerCase()),
    );
  }
  get market() {
    try {
      return JSON.parse(this.s.market?.references || '[]')
        .filter((x: any) => x.url?.startsWith('https://'))
        .map((x: any) => ({ ...x, fit: jobMatch(this.s, x.summary + ' ' + x.title) }))
        .filter(
          (x: any) =>
            !this.interests.location ||
            x.location?.toLowerCase().includes(this.interests.location.toLowerCase()),
        )
        .filter((x: any) => !this.interests.salary || !x.max || x.max >= this.interests.salary)
        .sort((a: any, b: any) => (b.fit.score ?? -1) - (a.fit.score ?? -1));
    } catch {
      return [];
    }
  }
  get notes() {
    return this.list('Note').filter((x) =>
      (x.title + ' ' + x.skill + ' ' + x.body).toLowerCase().includes(this.filter.toLowerCase()),
    );
  }
  get due() {
    return this.list('Card')
      .filter((x) => !x.due || x.due <= this.date)
      .sort((a, b) => (a.due || '').localeCompare(b.due || ''));
  }
  get plan() {
    return Array.from({ length: Math.min(30, Math.max(1, this.remaining + 1)) }, (_, i) => {
      const day = new Date(Date.parse(this.today) + i * 86400000).toISOString().slice(0, 10);
      const pool = [
        ...(this.match?.priorities || []),
        ...this.s.skills
          .filter((x: any) => x.score != null && x.score < 75)
          .sort((a: any, b: any) => a.score - b.score)
          .map((x: any) => x.name),
        this.job.role || this.role,
      ];
      const subject = pool[i % pool.length],
        task =
          (i === this.remaining
            ? 'Rehearse one answer and check interview logistics'
            : i % 3 === 0
              ? 'Work through a practical task'
              : i % 3 === 1
                ? 'Explain a decision and its trade-offs'
                : 'Review a mistake and retest') +
          ' · ' +
          subject;
      return { day, task: this.job.done?.[day] || task };
    });
  }
  list(kind: string) {
    return this.files.filter((x) => x.kind === kind).map((x) => ({ ...x.value, key: x.key }));
  }
  get history(){return this.files.find(x=>x.kind==='Interview'&&x.key==='challenge')?.value}
  value(kind: string) {
    return this.files.find((x) => x.kind === kind && x.key === 'main')?.value || {};
  }
  private loadedView = '';
  async ngOnChanges() {
    if (this.ready && this.loadedView === this.view) return;
    this.loadedView = this.view;
    if (!this.s?.profile) return;
    this.advice = null;
    this.error = this.message = this.draft = this.feedback = '';
    this.ready = false;
    try {
      await this.reload();
      this.role = this.name(this.s.active.roleId);
      this.today = this.date;
      this.job = {
        role: this.role,
        level: this.name(this.s.active.levelId),
        body: '',
        ...this.value('Job'),
      };
      this.remaining = this.daysLeft();
      this.interests = this.value('Interest');
      this.allPaths = paths(this.s, this.interests.focus);
      this.resume = {
        name: this.s.profile.name,
        summary: '',
        experience: this.s.profile.responsibilities,
        projects: this.s.profile.projects,
        education: this.s.profile.education,
        skills: '',
        ...this.value('Resume'),
      };
      this.prefs = {
        reminders: true,
        weekly: true,
        interview: true,
        achievements: true,
        rank: true,
        readiness: true,
        approval: true,
        start: 22,
        end: 7,
        ...this.value('Preferences'),
      };
      this.language = this.prefs.language || this.s.profile.language || 'English';
      this.match = jobMatch(this.s, this.job.body || '');
      this.game = this.value('Interview');
      this.ready = true;
    } catch (e: any) {
      this.error = e.message;
    }
  }
  daysLeft() {
    return this.job.date ? Math.ceil((Date.parse(this.job.date) - Date.parse(this.today)) / 86400000) : 0;
  }
  async reload() {
    this.data = await request('studio');
    this.files = this.data.files.map((x: any) => ({ ...x, value: JSON.parse(x.data) }));
  }
  async run(fn: () => Promise<any>) {
    if (this.loading) return;
    this.loading = true;
    this.error = this.message = '';
    try {
      await fn();
    } catch (e: any) {
      this.error = e.message || 'Unable to complete the action.';
    } finally {
      this.loading = false;
    }
  }
  async store(kind: string, data: any, key = 'main', remove = false) {
    await request('file', { kind, key, data, delete: remove });
    await this.reload();
    this.message = remove ? 'Removed.' : 'Saved privately.';
    if (kind === 'Job' || kind === 'Preferences') this.refresh.emit();
  }
  save(kind: string, value: any, key = 'main') {
    this.run(() => this.store(kind, value, key));
  }
  remove(kind: string, item: any) {
    if (confirm('Delete this item?')) this.run(() => this.store(kind, {}, item.key, true));
  }
  async coach(kind: string, text: string) {
    return await request('coach', { kind, text, language: this.language });
  }
  ask(kind: string, input: any) {
    this.run(async () => {
      this.advice = null;
      this.advice = await this.coach(kind, typeof input === 'string' ? input : JSON.stringify(input));
    });
  }
  async importFile(event: Event) {
    const input = event.target as HTMLInputElement,
      file = input.files?.[0];
    if (!file) return;
    await this.run(async () => {
      const form = new FormData();
      form.append('file', file);
      form.append('document', 'true');
      const result = await request('resume', form);
      this.job.body = result.text;
      this.message = 'Text imported for your review.';
    });
    input.value = '';
  }
  posting() {
    this.run(async () => {
      this.job.body = (await request('posting', { title: this.job.url, route: '' })).text;
      this.analyze();
    });
  }
  analyze() {
    this.match = jobMatch(this.s, this.job.body || '');
    this.advice = null;
    this.remaining = this.daysLeft();
  }
  planJob(item?: any) {
    if (item) {
      if (!confirm('Replace your current preparation brief? Your active career target stays the same.'))
        return;
      this.job = {
        company: item.company,
        role: item.title,
        body: item.summary,
        url: item.url,
        level: this.job.level,
      };
    }
    this.analyze();
    this.save('Job', { ...this.job, plan: true });
  }
  check(day: string, task: string) {
    this.job.done ??= {};
    if (this.job.done[day]) delete this.job.done[day];
    else this.job.done[day] = task;
    this.save('Job', this.job);
  }
  setDays(n: number) {
    this.job.date = new Date(Date.parse(this.today) + n * 86400000).toISOString().slice(0, 10);
    this.remaining = n;
  }
  focus(path: any) {
    if (confirm('Review ' + path.role + ' as your new target? Save your profile to confirm.'))
      location.hash = '/onboarding/5/' + path.id;
  }
  start() {
    this.game = {
      index: 0,
      answers: [],
      questions: practice(this.job, this.match, this.s),
      topic: this.match.skills?.[0] || this.s.skills[0]?.name || this.role,
      company: this.job.company,
      role: this.job.role || this.role,
    };
    this.draft = '';
    this.save('Interview', this.game);
  }
  reply() {
    this.run(async () => {
      if (!this.draft.trim()) throw Error('Write your response first.');
      const g = this.game,
        i = g.index,
        q = g.follow || g.questions[i];
      let result: any = scoreReply(this.draft, g.topic);
      if (this.s.ai && this.s.profile.consent) {
        try {
          const a = await this.coach(
            'Interview',
            JSON.stringify({
              role: g.role,
              company: g.company,
              round: rounds[i],
              question: q,
              previous: g.answers.slice(-2),
              answer: this.draft,
            }),
          );
          if (a.score != null)
            result = {
              score: a.score,
              why: a.summary + ' ' + a.suggestions.join(' '),
              follow: a.followUp,
              ai: true,
            };
        } catch {
          this.message = 'Using the local practice rubric.';
        }
      }
      const next = structuredClone(g);
      next.answers.push({ round: rounds[i], q, answer: this.draft, ...result });
      if (!g.follow && [1, 3, 6].includes(i))
        next.follow =
          result.follow ||
          'You mentioned “' +
            this.draft.slice(0, 90) +
            '”. What evidence would verify that, and what would change your decision?';
      else {
        next.follow = '';
        next.index++;
      }
      if (next.index >= rounds.length) {
        next.done = true;
        next.total = next.answers.some((a:any)=>!a.ai)?null:Math.round(
          next.answers.reduce((n: number, a: any) => n + a.score, 0) / next.answers.length,
        );
      }
      await this.store('Interview', next);
      this.game = next;
      this.draft = '';
    });
  }
  allAI=(a:any)=>!!a.ai;
  roundScore(name: string) {
    const a = this.game.answers.filter((r: any) => r.round === name);
    return a.length&&a.every((r:any)=>r.ai)?Math.round(a.reduce((n: number, r: any) => n + r.score, 0) / a.length)+'% AI':'Checklist';
  }
  reviewEnglish() {
    if (!this.draft.trim()) return;
    const corrections: string[] = [];
    let improved = this.draft
      .trim()
      .replace(/\bi\b/g, 'I')
      .replace(/\s+/g, ' ')
      .replace(/\bdiscuss about\b/gi, 'discuss');
    improved = improved.charAt(0).toUpperCase() + improved.slice(1);
    if (!/[.!?]$/.test(improved)) improved += '.';
    if (improved !== this.draft)
      corrections.push(
        'Check capitalization, punctuation, unnecessary prepositions and article choice. Review any specialized terms.',
      );
    if (this.draft.split(' ').length > 30 && !/[.!?] /.test(this.draft))
      corrections.push('Split the main action and the outcome into separate sentences.');
    this.feedback = improved + '\n' + corrections.join(' ') + '\n' + scoreReply(this.draft, '').why;
    this.save('English', { task: this.exercise[0], draft: this.draft, feedback: this.feedback });
  }
  translate() {
    this.run(async () => {
      const r = await this.coach('Translate', this.original);
      this.translated = r.revision || r.summary;
      this.displayTranslation = true;
    });
  }
  saveNote() {
    if (!this.note.body?.trim()) return;
    this.run(async () => {
      await this.store('Note', this.note, this.note.key || crypto.randomUUID());
      this.note = {};
    });
  }
  newCard(note: any) {
    this.run(async () => {
      const a = await this.coach('Flashcard', note.body);
      this.card = { front: a.summary, back: a.revision || a.suggestions.join(' ') };
    });
  }
  saveCard() {
    if (!this.card.front || !this.card.back) return;
    this.run(async () => {
      await this.store('Card', this.card, this.card.key || crypto.randomUUID());
      this.card = {};
    });
  }
  grade(c: any, ok: boolean) {
    const interval = ok ? Math.min(120, (c.interval || 1) * 2) : 1;
    c.interval = interval;
    c.due = new Date(Date.parse(this.date) + interval * 86400000).toISOString().slice(0, 10);
    this.reveal = false;
    this.save('Card', c, c.key);
  }
  exportNotes() {
    const a = document.createElement('a');
    a.href = URL.createObjectURL(
      new Blob([this.notes.map((n) => [n.title, n.skill, n.body, n.highlight].join('\n')).join('\n\n')], {
        type: 'text/plain',
      }),
    );
    a.download = 'PraGa-notes.txt';
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 2000);
  }
  download(kind: string, value: any) {
    this.run(async () => {
      const exporter = await import('./documents');
      await exporter.download(kind, value);
    });
  }
  redeem(item: any) {
    if (confirm('Spend ' + item.details + ' XP on ' + item.name + '?'))
      this.run(async () => {
        await request('redeem', { id: item.id });
        await this.reload();
        this.refresh.emit();
      });
  }
  owned(item: any) {
    return this.data.ledger.some((x: any) => x.source === 'reward-' + item.id);
  }
  get rewards() {
    return this.s.cat.filter((x: any) => x.kind === 'Reward' && x.enabled);
  }
  certificate() {
    if (
      !confirm(
        'Create a shareable learning certificate? Anyone with its link can view your name and result.',
      )
    )
      return;
    this.run(async () => {
      await request('certificate', {});
      await this.reload();
    });
  }
  push(enable: boolean) {
    this.run(async () => {
      if (!('serviceWorker' in navigator) || !('PushManager' in window) || !this.data.pushKey)
        throw Error('Push needs a supported browser, an installed app on iOS and a configured push key.');
      const registration = await navigator.serviceWorker.ready;
      let sub = await registration.pushManager.getSubscription();
      if (!enable) {
        await sub?.unsubscribe();
        await this.store('Subscription', {}, 'main', true);
        this.prefs.push = false;
      } else {
        if ((await Notification.requestPermission()) !== 'granted')
          throw Error('Notifications were not allowed.');
        sub ??= await registration.pushManager.subscribe({
          userVisibleOnly: true,
          applicationServerKey: this.data.pushKey,
        });
        await this.store('Subscription', sub.toJSON());
        this.prefs.push = true;
      }
      await this.store('Preferences', this.prefs);
    });
  }
}
