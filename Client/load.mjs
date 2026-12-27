// Isolated loopback check for the V2 development stack. Never point this at a hosted environment.
import { randomUUID } from 'node:crypto';
import { strict as assert } from 'node:assert';
const origin = 'http://localhost:5190/api/';
const count = 12,
  run = randomUUID(),
  people = [];
async function call(client, path, body) {
  const start = performance.now();
  const response = await fetch(origin + path, {
    method: body ? 'POST' : 'GET',
    redirect: 'error',
    headers: {
      'X-Forge': '1',
      'Content-Type': 'application/json',
      ...(client.cookie ? { cookie: client.cookie } : {}),
    },
    body: body && JSON.stringify(body),
  });
  const content = await response.text();
  if (response.status !== 200) throw Error(path + ' returned ' + response.status);
  if (response.headers.has('set-cookie'))
    client.cookie = response.headers
      .getSetCookie()
      .find((c) => c.startsWith('PraGa.Dev='))
      ?.split(';')[0];
  return { value: content ? JSON.parse(content) : null, ms: performance.now() - start };
}
async function setup(i) {
  const who = { email: 'load-' + i + '-' + run + '@example.test', password: 'T9!a' + randomUUID() },
    c = { ...who };
  const r = (
    await call(c, 'auth/register', {
      ...who,
      fullName: 'Test Learner',
      accept: true,
      confirm: who.password,
    })
  ).value;
  await call(c, 'auth/verify', { ...who, token: new URLSearchParams(r.route.split('?')[1]).get('token') });
  await call(c, 'auth/login', who);
  people.push(c);
  const s = (await call(c, 'state')).value;
  const id = (kind, name) => s.cat.find((e) => e.kind === kind && e.name === name).id;
  const profile = {
    name: 'Test Learner',
    alias: 'Load ' + i,
    country: 'India',
    location: 'Delhi',
    industryId: id('Industry', 'Information Technology'),
    professionId: id('Profession', 'Software Engineer'),
    currentRoleId: id('Role', 'Software Engineer'),
    public: true,
  };
  const goal = {
    roleId: id('Role', 'Senior Full Stack .NET Developer'),
    location: 'Remote',
    levelId: id('Level', 'Senior'),
  };
  await call(c, 'profile', { profile, goal, skills: [] });
  const initial = (await call(c, 'state')).value;
  assert.equal(initial.xp, 0);
  assert.equal(initial.streak, 0);
  assert.equal(initial.board.myRank, null);
  assert.equal(initial.awards.length, 0);
  const session = await call(c, 'start', { mode: 'Topic practice', count: 2 });
  c.session = session.value.id;
  const item = (await call(c, 'session/' + c.session)).value.questions[0];
  c.response = { id: item.id, value: item.options[0], flag: false };
  await call(c, 'answer', c.response);
  await call(c, 'finish/' + c.session, {});
  const draft = await call(c, 'start', { mode: 'Topic practice', count: 2 });
  c.draft = draft.value.id;
  const question = (await call(c, 'session/' + c.draft)).value.questions[0];
  c.response = { id: question.id, value: question.options[0], flag: false };
}
async function runPhase(concurrency, loops, pause = 0) {
  const start = performance.now(),
    durations = [],
    errors = [],
    endpoints = {};
  await Promise.all(
    people.slice(0, concurrency).map(async (c, index) => {
      for (let i = 0; i < loops; i++) {
        const [path, data] = [
          ['state'],
          ['board?scope=Global&period=Weekly'],
          ['session/' + c.session],
          ['answer', { ...c.response, flag: !!(i % 2) }],
          ['devices'],
          ['session/' + c.draft],
        ][(i + index) % 6];
        try {
          const { ms } = await call(c, path, data);
          durations.push(ms);
          const key = path.split(/[/?]/)[0];
          (endpoints[key] ??= []).push(ms);
        } catch (e) {
          errors.push(e.message);
        }
        if (pause) await new Promise((resolve) => setTimeout(resolve, pause));
      }
    }),
  );
  const elapsed = (performance.now() - start) / 1000;
  const p = (arr, n) => Math.round(arr.sort((a, b) => a - b)[Math.ceil(n * arr.length) - 1]);
  console.log(
    JSON.stringify({
      concurrency,
      requests: loops * concurrency,
      errors: errors.length,
      seconds: +elapsed.toFixed(2),
      rps: Math.round(durations.length / elapsed),
      p50: p(durations, 0.5),
      p95: p(durations, 0.95),
      p99: p(durations, 0.99),
      perRouteP95: Object.fromEntries(Object.entries(endpoints).map(([k, v]) => [k, p(v, 0.95)])),
    }),
  );
  assert.equal(errors.length, 0, errors.slice(0, 3).join(','));
}
try {
  const auth = (await call({}, 'auth/status')).value;
  assert.ok(auth.demo && auth.mail);
  for (let i = 0; i < count; i++) await setup(i);
  if (process.argv.includes('--soak')) await runPhase(12, 120, 500);
  else {
    await runPhase(1, 36);
    await runPhase(6, 36);
    await runPhase(12, 54);
  }
} finally {
  const removed = await Promise.allSettled(
    people.map((c) => call(c, 'account', { email: 'delete', password: c.password })),
  );
  console.log('Deleted temporary accounts:', removed.filter((r) => r.status === 'fulfilled').length);
  assert.ok(removed.every((r) => r.status === 'fulfilled'));
}
