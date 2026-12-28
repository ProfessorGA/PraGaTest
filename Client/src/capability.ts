import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'skill-capability',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './capability.html',
})
export class Capability {
  math = Math;
  @Input() s: any;
  @Input() full = false;
  groups: any[] = [];
  best: any[] = [];
  areas: any[] = [];
  selected: any;
  bucket: any;
  records: any[] = [];
  history: any[] = [];
  trend: any[] = [];
  metric = 'Readiness';
  metrics = [
    'Readiness',
    'Knowledge',
    'Practical',
    'Interview',
    'Daily accuracy',
    'Weekly accuracy',
    'Study minutes',
  ];
  total = 0;
  accuracy: any;
  retention: any;
  coverage = 0;
  topics: any[] = [];
  sum = 0;
  heat: any[] = [];
  stats: any[] = [];
  ngOnChanges() {
    const s = this.s;
    const skills = [...s.skills].filter((x) => x.score != null).sort((a, b) => b.score - a.score);
    this.total = skills.length;
    this.best = skills.slice(0, 5);
    this.areas = skills
      .filter((x) => x.score < s.bands[2])
      .reverse()
      .slice(0, 5);
    this.coverage=s.measurement?.coverage.percent??0;
    const palette=['#6744eb','#3082f3','#13ad8c','#eba525','#e85d71','#adb7ce','#7586b8','#298683','#bc7941'];
    let start=0;
    this.groups=['Expert','Advanced','Proficient','Developing','Needs Improvement','Not assessed','Provisional','Validation pending','Stale'].map((name,i)=>{
      const items=s.skills.filter((x:any)=>(x.proof?.status||'Not assessed')===name);
      const width = (100 * items.length) / Math.max(s.skills.length, 1);
      const g = {
        name,
        items,
        width,
        start,
        color: palette[i],
        range: i >= 5 ? '' : (s.bands[i] ?? 0) + '–' + ((s.bands[i - 1] ?? 101) - 1) + '%',
      };
      start += width;
      return g;
    });
    this.records = s.sessions.filter((a: any) => a.submitted && a.goalId === s.active.id).reverse();
    const ids = this.records.map((r) => r.id);
    this.stats = s.stats.filter((a: any) => a.evaluated && ids.includes(a.attemptId));
    this.sum = Math.round(this.records.reduce((a, b) => a + b.seconds, 0) / 60);
    const repeats = new Map<number, any[]>();
    for (const x of [...this.stats].sort((a, b) => ids.indexOf(a.attemptId) - ids.indexOf(b.attemptId))) {
      if (!repeats.has(x.itemId)) repeats.set(x.itemId, []);
      repeats.get(x.itemId)!.push(x);
    }
    const ret = [...repeats.values()].filter((a) => a.length > 1 && a[0].score >= 70);
    this.retention = ret.length
      ? Math.round((100 * ret.filter((a) => a.at(-1).score >= 70).length) / ret.length) +
        '% · ' +
        ret.length +
        ' repeats'
      : 'No eligible retests';
    this.topics = skills
      .map((x) => ({ ...x, errors: this.stats.filter((t) => t.skillId === x.id && t.score < 70).length }))
      .filter((x) => x.errors)
      .sort((a, b) => b.errors - a.errors)
      .slice(0, 5);
    this.heat = Array.from({ length: 35 }, (_, i) => {
      const d = this.day(new Date(Date.now() - (34 - i) * 86400000));
      return { day: d, count: this.records.filter((x) => this.day(x.submitted) === d).length };
    });
    this.chart();
  }
  day(d: any) {
    return new Intl.DateTimeFormat('sv-SE', { timeZone: this.s.zone }).format(new Date(d));
  }
  chart() {
    const map = new Map<string, number[]>();
    for (const a of this.records) {
      let d = this.day(a.submitted);
      if (this.metric === 'Weekly accuracy') {
        const date = new Date(d);
        date.setUTCDate(date.getUTCDate() - ((date.getUTCDay() + 6) % 7));
        d = date.toISOString().slice(0, 10);
      }
      if(this.metric.includes('accuracy')){
        if(a.evaluated){const sum=map.get(d)||[0,0];sum[0]+=a.correct;sum[1]+=a.evaluated;map.set(d,sum)}continue
      }
      const v =
        this.metric === 'Knowledge'
          ? JSON.parse(a.breakdown || '[]')[0]
          : this.metric === 'Study minutes'
            ? a.seconds / 60
            : this.metric.includes('accuracy')
              ? a.accuracy
              : a[this.metric.toLowerCase()];
      if (v == null) continue;
      if (!map.has(d)) map.set(d, []);
      map.get(d)!.push(v);
    }
    this.trend = [...map].map(([day, values]) => ({
      day,
      score: this.metric.includes("accuracy") ? Math.round(100*values[0]/values[1]):Math.round(
        values.reduce((a, b) => a + b, 0) / (this.metric === 'Study minutes' ? 1 : values.length),
      ),
    }));
    const max = Math.max(100, ...this.trend.map((v) => v.score));
    this.trend.forEach((v, i) => {
      v.x = 12 + (476 * i) / Math.max(1, this.trend.length - 1);
      v.y = 142 - (v.score * 130) / max;
    });
  }
  get points() {
    return this.trend.map((t) => t.x + ',' + t.y).join(' ');
  }
  get radar() {
    return this.best
      .map((t, i) => {
        const a = (Math.PI * 2 * i) / this.best.length;
        return 100 + Math.sin(a) * 0.88 * t.score + ',' + (100 - Math.cos(a) * 0.88 * t.score);
      })
      .join(' ');
  }
  select(skill: any) {
    this.selected = skill;
    this.history = this.records.flatMap((a) =>
      this.s.scores
        .filter((x: any) => x.skillId === skill.id && x.attemptId === a.id)
        .map((x: any) => ({ ...x, date: a.submitted, mode: a.mode })),
    );
  }
}
