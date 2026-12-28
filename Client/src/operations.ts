import { QualityPanel } from './quality';
import { Component, Input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { request } from './request';
@Component({
  selector: 'v3-operations',
  imports: [FormsModule, CommonModule, QualityPanel],
  template: ` <div class="stack"><quality-panel [catalog]="catalog" />
    <div class="chips filterbox">
      @for (k of ['Industry', 'Profession', 'Role', 'Level']; track k) {
        <label
          >{{ k
          }}<select [(ngModel)]="filter[k.toLowerCase()]">
            <option [ngValue]="0">All</option>
            @for (e of options(k); track e.id) {
              <option [ngValue]="e.id">{{ e.name }}</option>
            }
          </select></label
        >
      }
      <label>From<input type="date" [(ngModel)]="from" /></label
      ><label>Through<input type="date" [(ngModel)]="until" /></label
      ><button class="primary" (click)="load()">Apply filters</button>
    </div>
    @if (message) {
      <div class="callout">{{ message }}</div>
    }
    @if (data) {
      <div class="vgrid">
        <div class="card stack">
          <h3>{{ data.completed }} five-day weeks</h3>
          <p>Completed inside this date range</p>
          <h4>Latest assessed skill levels</h4>
          @for (x of data.distribution; track x.band) {
            <div class="line">
              {{ bands[x.band] }}<b class="end">{{ x.count }}</b>
            </div>
          }
        </div>
        <div class="card">
          <h3>Workspace activity</h3>
          <small>Private items last saved in this period</small>
          @for (x of data.modules; track x.module) {
            <p>{{ x.module }} · {{ x.saves }} items from {{ x.learners }} learners</p>
          } @empty {
            <p>No saved activity</p>
          }
          @for (x of data.coach; track x.module) {
            <p>{{ x.module }} · {{ x.requests }} requests</p>
          }
        </div>
      </div>
      <div class="card stack">
        <h3>Access plans · billing disabled</h3>
        <p>
          Daily limits apply to V3 coaching. Assign plans in Account approvals. Existing learning stays
          available. Select modules to disable.
        </p>
        @for (k of ['Free', 'Pro', 'Premium']; track k) {
          @let plan = data.plans[k.toLowerCase()];
          ><label
            >{{ k }} · coaching calls per UTC day<input
              type="number"
              min="0"
              max="1000"
              [(ngModel)]="plan.limit"
          /></label>
          <div class="chips">
            @for (m of modules; track m) {
              <label class="inline"
                ><input
                  type="checkbox"
                  [checked]="plan.features.includes(m)"
                  (change)="toggle(plan, m)"
                />{{ m }}</label
              >
            }
          </div>
        }
        <button class="primary" (click)="save()">Save permissions</button>
      </div>
      <section class="card">
        <h3>Multiplayer rooms</h3>
        @for (x of data.rooms; track x.id) {
          <div class="line">
            {{ x.topic }} · {{ x.created | date: 'short'
            }}<button class="outline end" (click)="close('room', x.id)">Close room</button>
          </div>
        } @empty {
          <p>No rooms</p>
        }
      </section>
      <section class="card">
        <h3>Certificates</h3>
        @for (x of data.certs; track x.id) {
          <div class="line">
            {{ x.learner }} · {{ x.title
            }}<button class="outline end" (click)="close('certificate', x.id)">Revoke certificate</button>
          </div>
        } @empty {
          <p>No certificates issued</p>
        }
      </section>
    }
  </div>`,
})
export class Operations {
  @Input() catalog: any[] = [];
  data: any;
  message = '';
  filter: any = {};
  from = new Date(Date.now() - 29 * 86400000).toISOString().slice(0, 10);
  until = new Date().toISOString().slice(0, 10);
  bands = ['Expert', 'Advanced', 'Proficient', 'Developing', 'Needs Improvement'];
  modules = [
    'Room',
    'Code',
    'Reward',
    'Certificate',
    'Interview',
    'Career',
    'Job',
    'Company',
    'Resume',
    'Flashcard',
    'Translate',
    'English',
  ];
  ngOnInit() {
    this.load();
  }
  options(k: string) {
    return this.catalog.filter((x) => x.kind === k);
  }
  toggle(plan: any, m: string) {
    plan.features = plan.features.includes(m)
      ? plan.features.filter((x: string) => x !== m)
      : [...plan.features, m];
  }
  async load() {
    try {
      this.data = await request(
        'admin/operations?' +
          new URLSearchParams({
            ...this.filter,
            from: new Date(this.from).toISOString(),
            until: new Date(Date.parse(this.until) + 86400000).toISOString(),
          }),
      );
    } catch (e: any) {
      this.message = e.message;
    }
  }
  async close(kind: string, id: number) {
    if (!confirm('Confirm this action?')) return;
    try {
      await request('admin/control/' + kind, { id });
      await this.load();
    } catch (e: any) {
      this.message = e.message;
    }
  }
  async save() {
    try {
      await request('admin/plans', this.data.plans);
      this.message = 'Plan permissions saved.';
    } catch (e: any) {
      this.message = e.message;
    }
  }
}
