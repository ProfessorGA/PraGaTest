import { Studio } from './studio';
import { translateNav } from './languages';
import { Capability } from './capability';
import { device } from './device';
import { HttpTransportType } from '@microsoft/signalr';
import {
  Component,
  provideZoneChangeDetection,
  HostListener,
  importProvidersFrom,
  ChangeDetectorRef,
  ViewEncapsulation,
} from '@angular/core';
import { OperationStatus,operations } from './progress';
import { bootstrapApplication } from '@angular/platform-browser';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HubConnectionBuilder, HubConnection } from '@microsoft/signalr';
import {
  LucideAngularModule,
  LayoutDashboard,
  Map,
  BookOpen,
  BrainCircuit,
  ClipboardCheck,
  CodeXml,
  ChartNoAxesCombined,
  Radar,
  Trophy,
  Medal,
  History,
  Newspaper,
  Bookmark,
  Settings,
  PanelLeft,
  Menu,
  Search,
  Sun,
  Moon,
  Bell,
  ChevronDown,
  ChevronRight,
  ChevronLeft,
  ChevronUp,
  ArrowRight,
  ArrowLeft,
  ArrowUpRight,
  ArrowUp,
  ArrowDown,
  Flame,
  Zap,
  Target,
  Pencil,
  Play,
  CircleCheck,
  Check,
  Info,
  Clock,
  Clock3,
  CalendarDays,
  Layers,
  RotateCcw,
  RefreshCw,
  ShieldCheck,
  LogOut,
  UserRound,
  X,
  Plus,
  Upload,
  FileText,
  Flag,
  Download,
  LockKeyhole,
  Sparkles,
  Send,
  GraduationCap,
  Lightbulb,
  CalendarCheck,
  ListChecks,
  Award,
  Star,
  ExternalLink,
  Ellipsis,
  Eye,
  CheckCheck,
  Timer,
  BookMarked,
  SquarePen,
  Activity,
  TrendingUp,
  CircleHelp,
  Trash2,
  Compass,
  BriefcaseBusiness,
  Gamepad2,
  Users,
  SlidersHorizontal,
  Braces,
  Database,
  LibraryBig,
  FolderOpen,
  Link,
  NotebookTabs,
} from 'lucide-angular';
import { Admin } from './admin';
import { request } from './request';
const icons = {
  LayoutDashboard,
  Map,
  BookOpen,
  BrainCircuit,
  ClipboardCheck,
  CodeXml,
  ChartNoAxesCombined,
  Radar,
  Trophy,
  Medal,
  History,
  Newspaper,
  Bookmark,
  Settings,
  PanelLeft,
  Menu,
  Search,
  Sun,
  Moon,
  Bell,
  ChevronDown,
  ChevronRight,
  ChevronLeft,
  ChevronUp,
  ArrowRight,
  ArrowLeft,
  ArrowUpRight,
  ArrowUp,
  ArrowDown,
  Flame,
  Zap,
  Target,
  Pencil,
  Play,
  CircleCheck,
  Check,
  Info,
  Clock,
  Clock3,
  CalendarDays,
  Layers,
  RotateCcw,
  RefreshCw,
  ShieldCheck,
  LogOut,
  UserRound,
  X,
  Plus,
  Upload,
  FileText,
  Flag,
  Download,
  LockKeyhole,
  Sparkles,
  Send,
  GraduationCap,
  Lightbulb,
  CalendarCheck,
  ListChecks,
  Award,
  Star,
  ExternalLink,
  Ellipsis,
  Eye,
  CheckCheck,
  Timer,
  BookMarked,
  SquarePen,
  Activity,
  TrendingUp,
  CircleHelp,
  Trash2,
  Compass,
  BriefcaseBusiness,
  Gamepad2,
  Users,
  SlidersHorizontal,
  Braces,
  Database,
  LibraryBig,
  FolderOpen,
  Link,
  NotebookTabs,
};
const sections = [
  {
    label: 'Workspace',
    items: [
      ['dashboard', 'Dashboard', 'layout-dashboard'],
      ['roadmap', 'My roadmap', 'map'],
      ['learn', 'Learning center', 'book-open'],
      ['practice', 'Practice center', 'brain-circuit'],
      ['assessments', 'Assessments', 'clipboard-check'],
      ['tasks', 'Practical tasks', 'code-xml'],
    ],
  },
  {
    label: 'Career',
    items: [
      ['career', 'Career Intelligence', 'compass'],
      ['jobs', 'Job analysis', 'briefcase-business'],
      ['interviews', 'Interview preparation', 'users'],
      ['resume', 'Resume builder', 'file-text'],
      ['code', 'Coding workspace', 'braces'],
    ],
  },
  {
    label: 'Progress',
    items: [
      ['analytics', 'Analytics', 'chart-no-axes-combined'],
      ['gaps', 'Skill gaps', 'radar'],
      ['leaderboard', 'Leaderboard', 'trophy'],
      ['achievements', 'Achievements', 'medal'],
      ['history', 'Learning history', 'history'],
    ],
  },
  {
    label: 'Resources',
    items: [
      ['hub', 'Knowledge hub', 'newspaper'],
      ['bookmarks', 'Bookmarks', 'bookmark'],
      ['notes', 'Study notes', 'notebook-tabs'],
      ['communication', 'Communication', 'send'],
      ['rooms', 'Challenges', 'gamepad-2'],
      ['wallet', 'Rewards', 'award'],
    ],
  },
];
const pages: Record<string, string> = {
  ...Object.fromEntries(sections.flatMap((x) => x.items.map((it) => [it[0], it[1]]))),
  preferences: 'Language and notifications',
  profile: 'My profile',
  market: 'Market analysis',
  daily: 'Daily challenge',
  weekly: 'Weekly assessment',
  initial: 'Initial assessment',
  settings: 'Settings',
  notifications: 'Notifications',
  onboarding: 'Profile setup',
  session: 'Study session',
  lesson: 'Lesson',
  admin: 'Administration',
};
const modes = [
  'AI recommended',
  'Weak areas',
  'Topic practice',
  'Random questions',
  'Interview preparation',
  'Scenario practice',
  'Practical challenges',
  'Previously incorrect',
  'Advanced knowledge',
  'Latest trends',
];
const types = [
  'Mixed',
  'Single choice',
  'Multiple select',
  'True or false',
  'Written',
  'Scenario',
  'Logical reasoning',
  'Problem solving',
  'Practical',
  'Coding',
];
const blank = () => ({
  name: '',
  picture: '',
  language: 'English',
  employment: 'Employed',
  years: 0,
  relevant: 0,
  consent: false,
  reminders: true,
  alias: '',
  public: false,
});
@Component({
  selector: 'forge-root',
  standalone: true,
  imports: [CommonModule, FormsModule, LucideAngularModule, Admin, Capability, Studio, OperationStatus],
  templateUrl: './app.html',
  encapsulation: ViewEncapsulation.None,
})
class App {
  sections = sections;
  pages = pages;
  mobileItems = sections[0].items.slice(0, 4);
  modes = modes;
  types = types;
  levels = ['Beginner', 'Intermediate', 'Advanced', 'Expert'];
  people = [
    'Alen · Software Engineer',
    'Maya · QA Engineer',
    'James · Accountant',
    'Aisha · Digital Marketing Executive',
    'Noah · Customer Support Engineer',
  ];
  auth: any = {};
  shownPassword = false;
  devices: any[] = [];
  boardFilter: any = { industry: '', profession: '', role: '', search: '', page: 1 };
  lastAction = Date.now();
  heartbeat: any;
  @HostListener('window:pointerdown')
  @HostListener('window:scroll')
  @HostListener('window:keydown')
  active() {
    this.lastAction = Date.now();
  }
  async pulse() {
    if (!this.connection || this.connection.state !== 'Connected') return;
    try {
      await this.connection.invoke('Heartbeat', {
        module: this.route || 'login',
        secondsIdle: Math.floor((Date.now() - this.lastAction) / 1000),
        device: JSON.stringify(device()),
      });
    } catch {
      this.live = false;
    }
  }
  get strength() {
    const p = this.form.password || '';
    return [p.length >= 10, /[A-Z]/.test(p), /[a-z]/.test(p), /\d/.test(p), /[^A-Za-z0-9]/.test(p)].filter(
      Boolean,
    ).length;
  }
  get boardFields() {
    return ['industry', 'profession', 'role'].slice(
      0,
      ['Global', 'Industry', 'Profession', 'Target role'].indexOf(this.scope),
    );
  }
  options(field: string) {
    let list = this.cat(field === 'role' ? 'Role' : field === 'profession' ? 'Profession' : 'Industry');
    if (field === 'profession' && this.boardFilter.industry)
      list = list.filter((x: any) => this.name(x.parentId) === this.boardFilter.industry);
    if (field === 'role' && this.boardFilter.profession)
      list = list.filter((x: any) => this.name(x.parentId) === this.boardFilter.profession);
    return list;
  }
  boardReset() {
    this.boardFilter = { industry: '', profession: '', role: '', search: '', page: 1 };
    this.loadBoard();
  }
  revoke(reference?: string) {
    this.run(async () => {
      await request('devices/revoke', { reference, all: !reference });
      if (!reference || this.devices.some((d) => d.reference === reference && d.current))
        (location.replace('/#/login'), location.reload());
      else this.devices = await request('devices');
    });
  }

  s: any = {};
  route = '';
  param = 0;
  extra = 0;
  ready = false;
  working = false;
  alert = '';
  error = false;
  toastTimer: any;
  collapsed = false;
  drawer = false;
  menu = false;
  dark = localStorage.getItem('theme') === 'dark';
  modal = '';
  reportId = 0;
  reportNote = '';
  form: any = { email: '', password: '', remember: false };
  mail: any = null;
  account: any = {};
  confirm = '';
  step = 1;
  profile: any = blank();
  goal: any = {};
  claims: any[] = [];
  search = '';
  resume: any;
  resumeConsent = false;
  targetIndustry = 0;
  steps = ['Personal', 'Profession', 'Skills', 'Career goal', 'Résumé'];
  entries: any = {};
  records: any[] = [];
  latest: any;
  priority: any[] = [];
  stats: any = {};
  day = 1;
  view = 'Daily';
  query = '';
  filter = '';
  shown = 10;
  board: any = {};
  scope = 'Global';
  period = 'All time';
  live = false;
  connection?: HubConnection;
  practice: any = {
    mode: modes[0],
    count: 10,
    format: 'Mixed',
    difficulty: 'Adaptive',
    timed: false,
    skillId: 0,
    topic: '',
  };
  session: any;
  qs: any[] = [];
  index = 0;
  left = 0;
  timer: any;
  pending = Promise.resolve();
  delayed: any;
  saveState = '';

  conceptId = 0;
  lesson: any;
  follow = '';
  reply = '';
  hover = '';
  weights = [
    'Knowledge',
    'Practical ability',
    'Problem solving',
    'Role coverage',
    'Decision-making',
    'Communication',
  ];
  filters: any = { range: 30, mode: '', skill: 0, goal: 0 };
  analysis: any = {};
  today = new Date();
  Math = Math;
  json = JSON;
  days = Array.from({ length: 30 }, (_, i) => i + 1);
  now = Date.now();
  constructor(private cd: ChangeDetectorRef) {}
  async ngOnInit() {
    this.theme(false);
    if (location.pathname.startsWith('/certificate/')) {
      try {
        this.certificate = await request(
          'certificate/' + encodeURIComponent(location.pathname.split('/')[2]),
        );
      } catch {
        this.certificate = { invalid: true };
      }
      this.ready = true;
      return;
    }
    await this.run(async () => {
      this.auth = await request('auth/status');
      if (
        !this.auth.signedIn &&
        this.auth.demo &&
        location.pathname === '/' &&
        !location.hash &&
        !localStorage.getItem('loggedout')
      )
        await this.loginDemo(0, false);
      else if (this.auth.signedIn) {await this.sync();void operations.recover()}
      await this.navigate();
      this.ready = true;
    });
    if (!this.ready) {
      this.route = 'home';
      this.ready = true;
    }
  }
  private pendingNavigation = false;
  @HostListener('window:hashchange') changed() {
    // If navigation arrives during a save or an asynchronous route load, honor the latest URL.
    if (this.working) {
      this.pendingNavigation = true;
      return;
    }
    if (this.ready) this.run(() => this.navigate());
  }
  @HostListener('window:keydown.escape') close() {
    this.modal = '';
    this.drawer = false;
    this.menu = false;
  }
  @HostListener('window:click', ['$event']) dismiss(e: MouseEvent) {
    if (!(e.target as Element).closest('.account')) this.menu = false;
  }
  go(path: string) {
    this.close();
    if (location.hash === '#/' + path) this.changed();
    else location.hash = '/' + path;
  }
  async navigate() {
    if (this.route === 'session' && this.session && !this.session.submitted) {
      this.jump(this.index);
      await this.pending;
    }
    this.close();
    clearInterval(this.timer);
    window.scrollTo(0, 0);
    this.search = '';
    this.filter = '';
    this.query = '';
    this.shown = 10;
    this.mail = null;
    this.recovery = '';
    const [path, q] = (location.hash.slice(2) || location.pathname.slice(1)).split('?');
    this.shownPassword = false;
    const [page, k, a] = path.split('/');
    if (page === 'rooms' && k) sessionStorage.setItem('invite', k);
    this.translated = '';
    this.param = +k || 0;
    this.extra = +a || 0;
    const params = new URLSearchParams(q);
    this.form = {
      email: params.get('email') || '',
      token: params.get('token') || '',
      password: '',
      remember: false,
    };
    if (['home', 'register', 'login', 'forgot', 'reset', 'recover'].includes(page)) this.route = page;
    else if (!this.auth.signedIn)
      this.route = page || localStorage.getItem('loggedout') ? 'login' : 'register';
    else if (page === 'admin' && this.auth.admin) this.route = 'admin';
    else if (this.auth.admin && !this.s.profile) this.route = 'admin';
    else if (!this.s.profile) this.route = 'onboarding';
    else this.route = pages[page] && page !== 'admin' ? page : 'dashboard';
    document.title = (pages[this.route] || 'Career development') + ' · PraGa Test';
    if (this.route === 'onboarding' || this.route === 'settings') this.edit();
    if (this.route === 'session') {
      this.session = null;
      await this.loadSession();
    }
    if (this.route === 'lesson') {
      this.lesson = null;
      this.reply = '';
      this.follow = '';
      this.conceptId = +params.get('concept')! || this.cat('Concept', this.param)[0]?.id || 0;
      this.lesson = await request('lesson/' + this.param, { follow: '', conceptId: this.conceptId });
    }
    if (this.route === 'leaderboard') await this.loadBoard();
    if (this.route === 'settings') this.devices = await request('devices');
    if (this.route === 'analytics') this.analyze();
    if (this.live) this.pulse();
    if (this.route === 'practice' && this.param) {
      this.practice.skillId = this.param;
      this.practice.mode = modes[2];
    }
    if (this.route === 'roadmap') this.day = this.currentDay;
    if (this.route === 'dashboard') this.animate();
  }
  async run(fn: () => Promise<any>) {
    if (this.working) return;
    this.working = true;
    try {
      await fn();
    } catch (e: any) {
      this.toast(e.message, true);
    } finally {
      this.working = false;
      if (this.pendingNavigation) {
        this.pendingNavigation = false;
        queueMicrotask(() => this.changed());
      }
      this.cd.detectChanges();
    }
  }
  toast(msg: string, error = false) {
    clearTimeout(this.toastTimer);
    this.alert = msg;
    this.error = error;
    this.toastTimer = setTimeout(() => (this.alert = ''), 5200);
  }
  theme(toggle = true) {
    if (toggle) this.dark = !this.dark;
    document.documentElement.classList.toggle('dark', this.dark);
    localStorage.setItem('theme', this.dark ? 'dark' : 'light');
  }
  async sync() {
    this.s = await request('state');
    this.preferences = JSON.parse(this.s.preferences || '{}');
    this.upcoming = JSON.parse(this.s.job || '{}');
    this.language = this.preferences.language || this.s.profile?.language || 'English';
    document.documentElement.classList.toggle('midnight', this.s.rewards?.includes('Midnight theme'));
    if (this.upcoming.date)
      this.countdown = Math.ceil(
        (Date.parse(this.upcoming.date) -
          Date.parse(new Intl.DateTimeFormat('sv-SE', { timeZone: this.s.zone }).format(new Date()))) /
          86400000,
      );
    if (window.matchMedia('(display-mode: standalone)').matches && !this.s.demo)
      request('file', { kind: 'Install', key: 'main', data: { standalone: true } }).catch(() => {});

    this.entries = Object.fromEntries(this.s.cat.map((e: any) => [e.id, e]));
    this.records = this.s.sessions.filter((x: any) => x.submitted && x.goalId === this.s.active?.id);
    this.latest = this.records[0];
    this.priority = [...this.s.skills].sort((a, b) => b.priority - a.priority);
    if(this.route!=='leaderboard')this.board = this.s.board;
    if (!this.connection) {
      this.connection = new HubConnectionBuilder()
        .withUrl('/board', { transport: HttpTransportType.LongPolling })
        .withAutomaticReconnect()
        .build();
      this.connection.on('progress',operations.update);
      const refreshBoard=()=>{if(!document.hidden && this.auth.signedIn && ['dashboard','leaderboard'].includes(this.route))void this.loadBoard().catch(()=>this.live=false)};
      this.connection.on('changed',refreshBoard);
      this.connection.onreconnecting(()=>this.live=false);
      window.addEventListener('focus',refreshBoard);
      document.addEventListener('visibilitychange',refreshBoard);
      setInterval(()=>{if(!this.live||this.board?.reset&&Date.parse(this.board.reset)<=Date.now()||Date.now()-Date.parse(this.board?.updated||0)>60000)refreshBoard()},15000);
      this.connection.on('roomChanged', (code: string) =>
        window.dispatchEvent(new CustomEvent('matchchanged', { detail: code })),
      );
      this.connection.on('accountChanged', () => this.run(() => this.sync()));
      this.connection.onreconnected(()=>{this.live=true;refreshBoard()});
      this.connection.onclose(async () => {
        this.live = false;
        clearInterval(this.heartbeat);
        try {
          if (this.auth.signedIn && !(await request('auth/status')).signedIn) {
            location.replace('/#/login');
            location.reload();
          }
        } catch {}
      });
      this.connection
        .start()
        .then(() => {
          this.live = true;
          this.pulse();
          clearInterval(this.heartbeat);
          this.heartbeat = setInterval(() => this.pulse(), 22000);
        })
        .catch(() => (this.live = false));
    }
  }
  async loginDemo(n: number, redirect = true) {
    await this.connection?.stop();
    this.connection = undefined;
    await request('auth/demo/' + n, {});
    this.auth = await request('auth/status');
    await this.sync();
    localStorage.removeItem('loggedout');
    if (redirect) this.go('dashboard');
  }
  demo(n: number) {
    this.run(() => this.loginDemo(n));
  }
  @HostListener('window:update-ready') updateReady() {
    this.toast('Update available. Refresh after saving your work.');
  }
  upcoming: any = {};
  countdown = 0;
  preferences: any = {};
  language = 'English';
  translateNav = translateNav;
  translated = '';
  certificate: any = null;
  saveQuestion(q: any) {
    this.run(async () => {
      await request('file', {
        kind: 'Bookmark',
        key: String(q.itemId),
        data: { prompt: q.prompt, explanation: q.explanation, missed: q.score < 70 },
      });
      this.toast('Saved to study notes');
    });
  }
  translateReview(x: any) {
    if (x.translation) {
      x.translation = '';
      return;
    }
    this.run(async () => {
      const r = await request('coach', { kind: 'Translate', text: x.explanation, language: this.language });
      x.translation = r.revision || r.summary;
    });
  }
  translate(text: string) {
    if (this.translated) {
      this.translated = '';
      return;
    }
    this.run(async () => {
      const r = await request('coach', { kind: 'Translate', text, language: this.language });
      this.translated = r.revision || r.summary;
    });
  }
  year = new Date().getFullYear();
  zones = ['UTC', ...((Intl as any).supportedValuesOf?.('timeZone') || [])];
  recovery = '';
  installPrompt: any;
  @HostListener('window:beforeinstallprompt', ['$event']) captureInstall(e: Event) {
    e.preventDefault();
    this.installPrompt = e;
  }
  async install() {
    if (this.installPrompt) {
      await this.installPrompt.prompt();
      this.installPrompt = null;
    } else
      window.alert(
        'On iPhone or iPad open Safari, tap Share and choose Add to Home Screen. On desktop or Android use Install app in the browser menu.',
      );
  }
  makeRecovery(input: HTMLInputElement) {
    this.run(async () => {
      this.recovery = (await request('recovery-code', { email: 'recovery', password: input.value })).code;
      input.value = '';
    });
  }
  setZone() {
    this.run(async () => {
      await request('zone', { title: this.s.zone, route: '' });
      await this.sync();
      this.toast('Time zone updated');
    });
  }
  get medical() {
    return (
      this.s?.profile &&
      (this.name(this.s.profile.industryId) === 'Medical and Healthcare' ||
        this.name(this.entries[this.entries[this.s.active?.roleId]?.parentId]?.parentId) ===
          'Medical and Healthcare')
    );
  }
  authAction() {
    this.run(async () => {
      const result = await request('auth/' + this.route, this.form);
      if (this.route === 'register') {
        await request('auth/login', { email: this.form.email, password: this.form.password });
        await request('zone', {
          title: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC',
          route: '',
        });
      }
      if (this.route === 'login' || this.route === 'register') {
        localStorage.removeItem('loggedout');
        this.auth = await request('auth/status');
        await this.sync();
        this.go(this.auth.admin ? 'admin' : this.s.profile ? 'dashboard' : 'onboarding');
      } else if (['reset', 'recover'].includes(this.route)) {
        this.toast('Password updated.');
        this.go('login');
      } else this.mail = result;
    });
  }
  logout(remove = false) {
    this.run(async () => {
      if (remove) await request('account', { email: 'delete', password: this.account.password || '' });
      else await request('auth/logout', {});
      this.auth.signedIn = false;
      await this.connection?.stop();
      localStorage.setItem('loggedout', '1');
      location.replace('/#/home');
      location.reload();
    });
  }
  edit() {
    this.step = Math.min(this.param || 1, 5);
    this.profile = { ...blank(), name: this.s.fullName || '', ...this.s.profile };
    this.goal = { minutes: 30, days: 30, location: 'Remote', ...this.s.active };
    if (this.route === 'onboarding' && this.extra && this.entries[this.extra]?.kind === 'Role')
      this.goal.roleId = this.extra;
    this.claims = structuredClone(this.s.claims);
    this.targetIndustry = this.entries[this.entries[this.goal.roleId]?.parentId]?.parentId || 0;
    if (!this.s.profile && this.s.draft) {
      const draft = JSON.parse(this.s.draft);
      this.step = draft.step;
      this.profile = draft.profile;
      this.claims = draft.skills;
      this.goal = draft.goal;
      this.targetIndustry = draft.industry;
    }
    this.resume = null;
  }
  cat(kind: string, parent?: number) {
    return (this.s.cat || []).filter(
      (e: any) => e.kind === kind && e.enabled && (!parent || parent === e.parentId),
    );
  }
  name(id: number) {
    return this.entries[id]?.name || '—';
  }
  get role() {
    return this.name(this.s.active?.roleId);
  }
  get availableSkills() {
    return this.cat('Skill').filter(
      (e: any) =>
        !this.claims.some((x) => x.skillId === e.id) &&
        e.name.toLowerCase().includes(this.search.toLowerCase()),
    );
  }
  get targets() {
    return this.cat('Role').filter(
      (e: any) => !this.targetIndustry || this.entries[e.parentId]?.parentId === this.targetIndustry,
    );
  }
  get completeness() {
    let p = this.s.profile;
    return (
      [
        p.name,
        p.country,
        p.location,
        p.industryId,
        p.professionId,
        p.currentRoleId,
        p.education,
        p.responsibilities,
        this.s.claims.length,
        this.s.active,
      ].filter(Boolean).length * 10
    );
  }
  addSkill(id: number) {
    if (!this.claims.find((x) => x.skillId === id)) this.claims.push({ skillId: id, level: 2 });
    this.search = '';
  }
  photo(event: any) {
    const file = event.target.files[0];
    if (!file) return;
    if (file.size > 365000 || !/^image\/(png|jpeg|webp)$/.test(file.type))
      return this.toast('Use a JPEG, PNG or WebP under 360 KB.', true);
    const reader = new FileReader();
    reader.onload = () => (this.profile.picture = reader.result);
    reader.readAsDataURL(file);
  }
  upload(event: any) {
    const file = event.target.files[0];
    if (!file) return;
    this.run(async () => {
      const data = new FormData();
      data.append('file', file);
      data.append('consent', String(this.resumeConsent));
      this.resume = await request('resume', data);
    });
  }
  applyResume() {
    const d = this.resume.data;
    for (const k of ['name', 'years', 'education', 'responsibilities', 'projects'])
      if (d[k]) this.profile[k] = d[k];
    for (const skill of d.skills) {
      const e = this.cat('Skill').find((x: any) => x.name.toLowerCase() === skill.toLowerCase());
      if (e) this.addSkill(e.id);
    }
    this.resume = null;
    this.step = 1;
    this.toast('Draft applied. Review before saving.');
  }
  saveProfile(settings = false) {
    if (!settings && this.step < 5) {
      if (this.s.profile) {
        this.step++;
        return;
      }
      const step = this.step + 1;
      this.run(async () => {
        await request('draft', {
          step,
          profile: this.profile,
          goal: this.goal,
          skills: this.claims,
          industry: this.targetIndustry || 0,
        });
        this.step = step;
      });
      return;
    }
    this.run(async () => {
      if (!this.profile.alias) this.profile.alias = this.profile.name.split(' ')[0];
      if (
        this.s.active &&
        this.goal.roleId !== this.s.active.roleId &&
        !confirm('Change your active target role? Previous results will remain in history.')
      )
        return;
      const r = await request('profile', { profile: this.profile, goal: this.goal, skills: this.claims });
      await this.sync();
      this.toast('Profile saved');
      this.go(r.change ? 'market' : settings ? 'settings' : 'profile');
    });
  }
  changePassword() {
    this.run(async () => {
      await request('account', { email: 'change', ...this.account });
      this.account = {};
      this.toast('Password changed');
    });
  }
  get currentDay() {
    return this.s.plan?.find((x: any) => !x.done)?.day || 1;
  }
  tasks(day: number) {
    return this.s.plan.filter((a: any) => a.day === day);
  }
  done(day: number) {
    return this.tasks(day).filter((x: any) => x.done).length;
  }
  get week() {
    return this.days.filter((n) => Math.floor((n - 1) / 7) === Math.floor((this.day - 1) / 7));
  }
  get unread() {
    return this.s.notices?.some((x: any) => !x.seen);
  }
  get best() {
    return Math.max(0, ...this.records.map((x: any) => x.accuracy));
  }
  get scoreParts() {
    return JSON.parse(this.latest?.breakdown || '[]');
  }
  get skillGroups() {
    return [
      { label: 'Strongest skills', values: this.s.skills.filter((x: any) => x.score >= 80) },
      {
        label: 'Needs revision',
        values: this.s.skills.filter((x: any) => x.score != null && x.score < this.s.bands[2]),
      },
      { label: 'Needs assessment', values: this.s.skills.filter((x: any) => x.score == null && !x.level) },
      { label: 'Self-reported only', values: this.s.skills.filter((x: any) => x.score == null && x.level) },
    ].filter((g) => g.values.length);
  }
  get coverage(){return this.s.measurement?.coverage.percent??0}
  reported:any={};
  localDate(date:any){return new Intl.DateTimeFormat('sv-SE',{timeZone:this.s.zone}).format(new Date(date))}
  accuracyOf(a:any[]){const n=a.reduce((s,x)=>s+x.evaluated,0);return n?Math.round(a.reduce((s,x)=>s+x.correct,0)*100/n):'—'}
  get estimate() {
    return Math.max(
      1,
      Math.ceil(
        this.s.skills.reduce((sum: number, s: any) => sum + Math.max(0, 80 - (s.score ?? 0)) * 3, 0) /
          this.s.active.minutes,
      ),
    );
  }
  get increase() {
    return (this.latest?.readiness || 0) - (this.records[7] || this.records.at(-1))?.readiness || 0;
  }
  get completePlan() {
    return this.s.plan.every((x: any) => x.done);
  }
  get articles() {
    return [...this.cat('News'), ...this.cat('Article')]
      .filter(
        (e: any) =>
          (this.route === 'bookmarks'
            ? this.s.pins.includes(e.id)
            : this.s.skills.some((s: any) => s.id === e.parentId) ||
              this.s.claims.some((x: any) => x.skillId === e.parentId)) &&
          e.name.toLowerCase().includes(this.query.toLowerCase()),
      )
      .sort((a, b) => b.created.localeCompare(a.created));
  }
  get history() {
    return this.s.sessions.filter((x: any) => !this.filter || this.filter === x.mode);
  }
  get sessionModes() {
    return Array.from(new Set<string>(this.s.sessions.map((x: any) => x.mode)));
  }
  get baseline(){return this.records.some((x:any)=>x.mode==='Initial assessment')}
  get daily() {
    const completed = this.s.week.days.find((d: any) => d.today)?.attempt;
    return this.s.sessions?.find((x: any) => (completed ? x.id === completed : x.period === this.s.daily));
  }
  get weekly() {
    return this.s.sessions?.find((x: any) => x.period === this.s.weekly);
  }
  get activeSession() {
    return this.s.sessions.find((x: any) => !x.submitted && x.goalId === this.s.active.id);
  }
  get radar() {
    return this.s.skills.slice(0, 6);
  }
  point(i: number, n: number, r: number) {
    const angle = (i * Math.PI * 2) / n;
    return [180 + Math.sin(angle) * r, 121 - Math.cos(angle) * r];
  }
  polygon(r: number, actual = false) {
    return this.radar
      .map((x: any, i: number) =>
        this.point(i, this.radar.length, r * (actual ? (x.score || 0) / 100 : 1)).join(','),
      )
      .join(' ');
  }
  animate() {
    let start = performance.now();
    const tick = (t: number) => {
      let f = Math.min(1, (t - start) / 650);
      this.stats.score = Math.round((this.latest?.readiness || 0) * (1 - Math.pow(1 - f, 3)));
      if (f < 1) requestAnimationFrame(tick);
    };
    if (matchMedia('(prefers-reduced-motion:reduce)').matches) this.stats.score = this.latest?.readiness;
    else requestAnimationFrame(tick);
  }
  act(t: any) {
    if (t.kind === 'Lesson' || t.kind === 'Revision') this.go('lesson/' + t.skillId + '/' + t.id);
    else
      this.start(
        t.kind === 'Practical' ? modes[6] : modes[2],
        t.kind === 'Practical' ? 1 : 5,
        t.skillId,
        t.id,
      );
  }
  post(url: string, message: string, body: any = {}) {
    this.run(async () => {
      await request(url, body);
      await this.sync();
      this.close();
      this.toast(message);
    });
  }
  ask() {
    this.run(async () => {
      this.reply = (
        await request('lesson/' + this.param, { follow: this.follow, conceptId: this.conceptId })
      ).lesson.answer;
    });
  }
  start(mode = '', count = 10, skillId = 0, activityId?: number, format = 'Mixed') {
    this.run(async () => {
      const data = mode
        ? {
            mode,
            count,
            skillId,
            activityId,
            format,
            topic: mode === 'Knowledge check' && this.conceptId ? this.name(this.conceptId) : '',
          }
        : this.practice;
      const result = await request('start', data);
      this.go('session/' + result.id);
    });
  }
  async loadSession() {
    await this.pending;
    const data = await request('session/' + this.param);
    this.session = data.session;this.reported=JSON.parse(data.session.result||'{}');
    this.qs = data.questions;
    this.stats.changes = data.scores;
    this.index = Math.max(
      0,
      this.qs.findIndex((x) => !x.value),
    );
    this.saveState = '';
    this.unsaved.clear();
    if (!this.session.submitted && this.session.limit) {
      const until =
        Date.now() +
        Date.parse(this.session.created) +
        this.session.limit * 1000 -
        Date.parse(data.serverTime);
      this.timer = setInterval(() => {
        this.left = Math.max(0, Math.ceil((until - Date.now()) / 1000));
        if (this.left <= 0) {
          clearInterval(this.timer);
          this.finish();
        }
      }, 500);
    }
  }
  get q() {
    return this.qs[this.index];
  }
  get answered() {
    return this.qs.filter((x) => x.value.trim()).length;
  }
  get correct() {
    return this.qs.filter((x) => x.score >= 70).length;
  }
  get previousWeekly() {
    return this.s.sessions
      .filter(
        (x: any) =>
          x.goalId === this.session.goalId &&
          x.id < this.session.id &&
          x.mode === 'Weekly assessment' &&
          x.submitted,
      )
      .at(0);
  }
  get previous() {
    return this.records.find((x: any) => x.mode === this.session.mode && x.id < this.session.id);
  }
  choose(opt: string) {
    let q = this.q;
    if (q.format === 'Multiple select') {
      const a = new Set<string>(q.value ? q.value.split('|') : []);
      a.has(opt) ? a.delete(opt) : a.add(opt);
      q.value = [...a].join('|');
    } else q.value = opt;
    this.save();
  }
  private revision = 0;
  private unsaved = new globalThis.Map<number, { id: number; value: string; flag: boolean }>();
  private flush?: () => void;
  save(slow = false) {
    clearTimeout(this.delayed);
    const { id, value, flag } = this.q;
    const payload = { id, value, flag };
    const revision = ++this.revision;
    this.unsaved.set(id, payload);
    this.saveState = 'Saving…';
    const send = () => {
      this.flush = undefined;
      this.pending = this.pending.then(async () => {
        try {
          await request('answer', payload);
          if (this.unsaved.get(id) === payload) this.unsaved.delete(id);
          if (revision === this.revision) this.saveState = this.unsaved.size ? 'Save failed' : 'Saved';
        } catch (e: any) {
          this.toast(e.message, true);
          if (revision === this.revision) this.saveState = 'Save failed';
        }
      });
    };
    if (slow) {
      this.flush = send;
      this.delayed = setTimeout(send, 350);
    } else send();
  }
  jump(i: number) {
    this.translated = '';
    clearTimeout(this.delayed);
    this.flush?.();
    this.index = i;
  }
  finish() {
    this.run(async () => {
      this.jump(this.index);
      await this.pending;
      if (!this.session.limit || this.left > 0) {
        for (const item of this.unsaved.values()) await request('answer', item);
      }
      this.unsaved.clear();
      await request('finish/' + this.param, {});
      clearInterval(this.timer);
      this.close();
      await this.sync();
      await this.loadSession();
      window.scrollTo(0, 0);
      this.toast('Session completed · +' + this.session.xp + ' XP');
    });
  }
  boardSequence = 0;
  async loadBoard() {
    const sequence = ++this.boardSequence;
    const result = await request(
      'board?' + new URLSearchParams(this.route==='dashboard'?{scope:'Global',period:'All time'}:{ ...this.boardFilter, scope: this.scope, period: this.period }),
    );
    if(sequence===this.boardSequence){this.board=result;if(this.route==='dashboard')this.s.board=result;}
  }
  analyze() {
    const f = this.filters;
    let cutoff = Date.now() - f.range * 86400000;
    const scores = this.s.scores.filter((x: any) => !f.skill || f.skill === x.skillId);
    let sessions = this.s.sessions
      .filter(
        (x: any) =>
          x.submitted &&
          Date.parse(x.submitted) >= cutoff &&
          (!f.mode || x.mode === f.mode) &&
          x.goalId === (f.goal||this.s.active.id) &&
          (!f.skill || scores.some((r: any) => r.attemptId === x.id)),
      )
      .reverse();
    let answers = this.s.stats.filter(
      (x: any) => x.evaluated && sessions.some((a: any) => a.id === x.attemptId) && (!f.skill || x.skillId === f.skill),
    );
    let avg = (arr: any[], key: string) =>
      Math.round(arr.reduce((n, x) => n + x[key], 0) / (arr.length || 1));
    let diff = ['Beginner', 'Intermediate', 'Advanced'].map((label) => ({
      label,
      score: avg(
        answers.filter((x: any) => x.difficulty === label),
        'score',
      ),
    }));
    let calendar = Array.from({ length: Math.min(90, f.range) }, (_, i) => {
      let date=this.localDate(Date.now() - (Math.min(90, f.range) - i - 1) * 86400000);
      return { date, count: sessions.filter((x: any) => this.localDate(x.submitted)===date).length };
    });
    const groups = new globalThis.Map<string, any[]>();
    for (const x of sessions) {
      const t = new Date(this.localDate(x.submitted));
      t.setUTCDate(t.getUTCDate() - ((t.getUTCDay() + 6) % 7));
      let k = t.toISOString().slice(0, 10);
      if (!groups.has(k)) groups.set(k, []);
      groups.get(k)!.push(x);
    }
    const weeks = [...groups].map(([date, a]) => ({
      date,
      count: a.length,
      score: this.accuracyOf(a),
      readiness: a.at(-1).readiness,
    }));
    this.analysis = {
      sessions,
      answers,
      diff,
      calendar,
      weeks,
      accuracy: answers.length?Math.round(100*answers.filter((x:any)=>x.score>=70).length/answers.length):'—',
      minutes: Math.round(sessions.reduce((n: number, x: any) => n + x.seconds, 0) / 60),
      practical: avg(
        answers.filter((x: any) => ['Practical', 'Coding'].includes(x.format)),
        'score',
      ),
      growth: (sessions.at(-1)?.readiness || 0) - (sessions[0]?.readiness || 0),
      skills: this.cat('Skill')
        .map((e: any) => {
          const group = answers.filter((a: any) => a.skillId === e.id);
          const seen = sessions
            .map((a: any) => scores.find((x: any) => x.attemptId === a.id && x.skillId === e.id))
            .filter(Boolean);
          return {
            name: e.name,
            first: seen[0]?.score,
            last: seen.at(-1)?.score,
            retention: seen.length > 1 ? seen.at(-1).score - seen[0].score : null,
            score: group.length?Math.round(100*group.filter((x:any)=>x.score>=70).length/group.length):0,
            errors: group.filter((a: any) => a.score < 70).length,
            total: group.length,
          };
        })
        .filter((e: any) => e.total)
        .sort((a: any, b: any) => b.score - a.score),
    };
  }
  earned(id: number) {
    return this.s.awards.some((b: any) => b.badgeId === id);
  }
  goalRole(id: number) {
    return this.s.goals.find((g: any) => g.id === id)?.roleId;
  }
  goalName(id: number) {
    return this.name(this.goalRole(id));
  }
  completeLesson() {
    this.run(async () => {
      await request('complete/' + this.extra, {});
      await this.sync();
      this.toast('Lesson completed');
      this.go('roadmap');
    });
  }
  print() {
    this.run(async () => {
      const { progressReport } = await import('./report');
      const f = this.filters;
      await progressReport(
        this.s.profile.name,
        f.goal ? this.goalName(f.goal) : 'All career goals',
        [
          'Last ' + f.range + ' days',
          f.skill ? this.name(f.skill) : 'All skills',
          f.mode || 'All sessions',
        ].join(' • '),
        this.analysis,
        this.s.demo,
      );
      this.toast('PDF ready');
    });
  }
  dialog(type: string, id = 0) {
    this.modal = type;
    this.reportId = id;
    this.reportNote = '';
    this.confirm = '';
    this.cd.detectChanges();
    document.querySelector('dialog')?.showModal();
  }
}
bootstrapApplication(App, {
  providers: [provideZoneChangeDetection(), importProvidersFrom(LucideAngularModule.pick(icons))],
}).catch(console.error);

if ('serviceWorker' in navigator) {
  navigator.serviceWorker
    .register('/sw.js', { updateViaCache: 'none' })
    .then((reg) => {
      reg.addEventListener('updatefound', () => {
        const worker = reg.installing;
        worker?.addEventListener('statechange', () => {
          if (worker.state === 'installed' && navigator.serviceWorker.controller)
            window.dispatchEvent(new Event('update-ready'));
        });
      });
    })
    .catch(() => {});
}
