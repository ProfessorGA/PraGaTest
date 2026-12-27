import { Component, Input, HostListener } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { request } from './request';
@Component({
  selector: 'match-room',
  imports: [FormsModule],
  template: ` <div class="stack">
    <h1>Knowledge challenges</h1>
    <p>
      Private matches · 10 points per correct answer. Results stay separate from XP and career readiness.
      Rooms expire after 24 hours.
    </p>
    @if (message) {
      <p role="alert" class="callout">{{ message }}</p>
    }
    @if (!room) {
      <div class="vgrid">
        <section class="card stack">
          <h3>Host a challenge</h3>
          <label
            >Skill<select [(ngModel)]="skill">
              <option [ngValue]="0">Use profession</option>
              @for (x of s.skills; track x.id) {
                <option [ngValue]="x.id">{{ x.name }}</option>
              }
            </select></label
          >
          @if (!skill) {
            <label
              >Profession<select [(ngModel)]="profession">
                @for (x of professions; track x.id) {
                  <option [ngValue]="x.id">{{ x.name }}</option>
                }
              </select></label
            >
          }
          <label>Players<input type="number" min="2" max="12" [(ngModel)]="capacity" /></label
          ><label
            >Seconds per question<input type="number" min="10" max="120" [(ngModel)]="seconds"
          /></label>
          <button class="primary" [disabled]="busy" (click)="act('create')">Create room</button>
        </section>
        <section class="card stack">
          <h3>Join a friend</h3>
          <label>Private room code<input [(ngModel)]="code" maxlength="12" /></label
          ><button class="soft" (click)="act('join')">Join challenge</button>
        </section>
      </div>
    } @else {
      <div class="card stack">
        <div class="between">
          <h2>{{ room.topic }}</h2>
          <button class="text" (click)="leave()">Leave</button>
        </div>
        @if (room.number === -1) {
          <p>Room code · {{ room.code }}</p>
          <input readonly [value]="invite" (click)="$any($event.target).select()" /><button
            class="outline"
            (click)="copy()"
          >
            Copy invitation link
          </button>
          @if (room.host) {
            <button class="primary" [disabled]="room.players.length < 2 || busy" (click)="act('start')">
              Start match
            </button>
          } @else {
            <p>Waiting for host</p>
          }
        } @else if (room.finished) {
          <h3>Final standings</h3>
        } @else {
          <p>Question {{ room.number + 1 }} of {{ room.count }} · {{ left }} s</p>
          <h3>{{ room.prompt }}</h3>
          @if (room.answered) {
            <b>Answer locked. Scores update after this question closes.</b>
          } @else {
            @for (o of room.options; track o) {
              <button class="outline" [disabled]="busy" (click)="act('answer', o)">{{ o }}</button>
            }
          }
        }
        @for (p of room.players; track p.alias) {
          <div class="line">
            {{ p.alias }} {{ p.me ? '· You' : '' }}<b class="end">{{ p.score }} pts</b>
          </div>
        }
        @for (x of room.review; track $index) {
          <h4>{{ x.prompt }}</h4>
          <p>{{ x.answer }} · {{ x.explanation }}</p>
        }
      </div>
    }
  </div>`,
})
export class Room {
  @Input() s: any;
  room: any;
  message = '';
  busy = false;
  code = '';
  profession = 0;
  skill = 0;
  seconds = 30;
  capacity = 4;
  left = 0;
  timer: any;
  last = 0;
  pending = false;
  get professions() {
    return this.s.cat.filter((x: any) => x.kind === 'Profession' && x.enabled);
  }
  get invite() {
    return location.origin + '/#/rooms/' + this.code;
  }
  async copy() {
    try {
      await navigator.clipboard.writeText(this.invite);
      this.message = 'Invitation copied.';
    } catch {
      this.message = 'Select and copy the invitation link.';
    }
  }
  ngOnInit() {
    this.profession = this.s.profile.professionId;
    this.code = location.hash.split('/')[2] || sessionStorage.getItem('invite') || '';
    this.timer = setInterval(() => {
      if (!this.room || this.room.finished) return;
      this.left = Math.max(0, Math.ceil(this.room.seconds - (Date.now() - this.last) / 1000));
      if ((this.left === 0 && this.room.number >= 0) || Date.now() - this.last > 14000) this.act('state');
    }, 500);
  }
  ngOnDestroy() {
    clearInterval(this.timer);
  }
  @HostListener('window:matchchanged', ['$event']) change(e: any) {
    if (e.detail === this.code && this.room) {
      if (this.busy) this.pending = true;
      else this.act('state');
    }
  }
  leave() {
    this.room = null;
    this.message = '';
    sessionStorage.removeItem('invite');
  }
  async act(action: string, value = '') {
    if (this.busy) return;
    this.busy = true;
    try {
      const prior = this.room;
      const r = await request('room', {
        action,
        code: this.code,
        skill: this.skill,
        profession: this.profession,
        capacity: this.capacity,
        seconds: this.seconds,
        number: prior?.number || 0,
        value,
      });
      if (prior && r.number === prior.number) r.options = prior.options;
      this.room = r;
      this.code = r.code;
      this.last = Date.now();
      this.left = Math.ceil(r.seconds);
      this.message = '';
      sessionStorage.setItem('invite', r.code);
    } catch (e: any) {
      this.message = e.message;
      if (action === 'state') this.room = null;
    } finally {
      this.busy = false;
      if (this.pending) {
        this.pending = false;
        this.act('state');
      }
    }
  }
}
