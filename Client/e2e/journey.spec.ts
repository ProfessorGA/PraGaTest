import { test, expect, Page } from '@playwright/test';
const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });
const click = (page: Page, name: string) => button(page, name).click({ timeout: 5500 });
const api = (page: Page, path: string, data = {}) =>
  page.request.post('/api/' + path, { data, headers: { 'X-Forge': '1' } });
test.beforeEach(({ page }) => {
  page.on('pageerror', (e) => console.error(e.message));
  page.on('response', (r) => {
    if (r.status() >= 400) console.error(r.status(), new URL(r.url()).pathname);
  });
});
async function submit(page: Page) {
  await click(page, 'Submit session');
  await click(page, 'Submit answers');
  await expect(page.getByText('Answer review', { exact: true })).toBeVisible({ timeout: 12000 });
}
test('registration, immediate access, onboarding, assessment, review, lesson, practice, analytics, deletion', async ({
  page,
}) => {
  const email = 'qa-' + Date.now() + '@example.test',
    password = 'Test-For9e!123';
  await page.goto('/#/register');
  await page.locator('[name=email]').fill(email);
  await page.locator('[name=password]').fill(password);
  await page.locator('[name=fullName]').fill('Taylor Smith');
  await page.locator('[name=confirm]').fill(password);
  await page.locator('[name=accept]').check();
  await click(page, 'Create account');
  await page.locator('[name=name]').fill('Taylor');
  await page.locator('[name=country]').fill('India');
  await page.locator('[name=location]').fill('Mumbai');
  await click(page, 'Continue');
  await page.locator('[name=industry]').selectOption({ label: 'Information Technology' });
  await page.locator('[name=profession]').selectOption({ label: 'Software Engineer' });
  await page.locator('[name=current]').selectOption({ label: 'Software Engineer' });
  await page.locator('[name=years]').fill('5');
  await click(page, 'Continue');
  await page.locator('[name=search]').fill('Angular');
  await click(page, 'Angular');
  await click(page, 'Continue');
  await page.locator('[name=targetRole]').selectOption({ label: 'Senior Full Stack .NET Developer' });
  await page.locator('[name=level]').selectOption({ label: 'Senior' });
  await click(page, 'Continue');
  await click(page, 'Save profile');
  await click(page, 'Start initial assessment');
  await click(page, 'Start initial assessment');
  await expect(page.getByText('Question 1 of 10')).toBeVisible();
  const key = page.url().split('/').at(-1);
  const before = await (await page.request.get('/api/session/' + key)).json();
  expect(before.questions).toHaveLength(10);
  expect(before.questions.every((x: any) => x.answer === null && x.explanation === null)).toBeTruthy();
  await page.locator('.option').first().click();
  await click(page, 'Flag for review');
  await expect(page.getByText('Saved', { exact: true })).toBeVisible();
  await page.reload();
  await page.locator('button.number').first().click();
  await expect(page.locator('.option.selected')).toHaveCount(1);
  await expect(button(page, 'Flagged')).toBeVisible();
  for (let n = 0; n < 10; n++) {
    await page.locator('button.number').nth(n).click();
    if (await page.locator('.option').count()) await page.locator('.option').first().click();
    else
      await page
        .locator('textarea')
        .fill('Define the test, compare both outcomes and measure the actual result against the baseline.');
  }
  await submit(page);
  const after = await (await page.request.get('/api/session/' + key)).json();
  expect(after.questions[0].answer).toBeTruthy();
  await page.locator('.review a').last().click();
  await click(page, 'Check understanding');
  await expect(page.getByText('Question 1 of 3')).toBeVisible();
  await page.locator('.option').first().click();
  await submit(page);
  await click(page, 'Practice again');
  await page.locator('input[type=number]').fill('2');
  await click(page, 'Start session');
  await expect(page.getByText('Question 1 of 2')).toBeVisible();
  await page.locator('.option').first().click();
  await submit(page);
  await page.goto('/#/analytics');
  await expect(page.getByText('Skill accuracy', { exact: true })).toBeVisible();
  const downloaded = page.waitForEvent('download');
  await click(page, 'Download PDF');
  const report = await downloaded;
  expect(report.suggestedFilename()).toContain('PraGa Test');
  expect(await report.failure()).toBeNull();
  const state = await (await page.request.get('/api/state')).json();
  expect(state.sessions.length).toEqual(3);
  expect(state.scores.length).toBeGreaterThan(0);
  await page.goto('/#/settings');
  await click(page, 'Delete account');
  await page.locator('dialog input[type=password]').fill(password);
  await page.locator('dialog input:not([type=password])').fill('DELETE');
  await click(page, 'Delete permanently');
  await expect(page).toHaveURL(/home/);
});
test('demo dashboard, responsive layout and daily challenge', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('h1')).toContainText('Alen');
  for (const width of [1366, 1024, 768, 390, 320]) {
    await page.setViewportSize({ width, height: 850 });
    await page.waitForTimeout(300);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
  }
  await click(page, 'Start challenge');
  await expect(page.getByText('Question 1 of 3')).toBeVisible();
  for (let i = 0; i < 3; i++) {
    await page.locator('button.number').nth(i).click();
    if (await page.locator('.option').count()) await page.locator('.option').first().click();
    else
      await page
        .locator('textarea')
        .fill('Check the relevant evidence and compare the results with a documented baseline.');
  }
  await submit(page);
  await page.goto('/#/dashboard');
  await click(page, 'View results');
  await expect(page.getByText('Answer review')).toBeVisible();
  await page.goto('/#/hub');
  await page.getByLabel('Toggle bookmark').first().click();
  await expect(page.locator('.marked').first()).toBeVisible();
  await page.goto('/#/bookmarks');
  await expect(page.locator('article')).toHaveCount(1);
});
test('API authorization, duplicate submissions, weekly structure, profile isolation', async ({
  page,
  browser,
  baseURL,
}) => {
  expect((await page.request.get('/api/state')).status()).toBe(401);
  expect((await page.request.post('/api/auth/demo/1')).status()).toBe(403);
  expect((await api(page, 'auth/demo/1')).ok()).toBeTruthy();
  expect((await page.request.get('/api/admin/')).status()).toBe(403);
  const start = await (await api(page, 'start', { mode: 'Weekly assessment' })).json();
  expect(start.id).toBeTruthy();
  const data = await (await page.request.get('/api/session/' + start.id)).json();
  expect(data.questions.length).toEqual(21);
  expect(data.questions.filter((x: any) => x.format === 'Scenario').length).toEqual(5);
  const other = await browser.newContext({ baseURL });
  expect((await other.request.post('/api/auth/demo/2', { headers: { 'X-Forge': '1' } })).ok()).toBeTruthy();
  expect((await other.request.get('/api/session/' + start.id)).status()).toEqual(400);
  await other.close();
  const a = data.questions[0];
  await api(page, 'answer', { id: a.id, value: a.options[0], flag: false });
  expect((await api(page, 'finish/' + start.id)).ok()).toBeTruthy();
  expect((await api(page, 'finish/' + start.id)).ok()).toBeTruthy();
  expect((await api(page, 'answer', { id: a.id, value: 'different', flag: true })).status()).toBe(400);
  const repeat = await (await api(page, 'start', { mode: 'Weekly assessment' })).json();
  expect(repeat.id).toBe(start.id);
});
test('role changes retain prior results, achievements and one active goal', async ({ page }) => {
  await api(page, 'auth/demo/3');
  const old = await (await page.request.get('/api/state')).json();
  const role = old.cat.find((x: any) => x.kind === 'Role' && x.name === 'Senior Accountant');
  const res = await api(page, 'profile', {
    profile: old.profile,
    goal: { ...old.active, roleId: role.id },
    skills: old.claims,
  });
  expect(res.ok()).toBeTruthy();
  const next = await (await page.request.get('/api/state')).json();
  expect(next.goals.filter((x: any) => x.active)).toHaveLength(1);
  expect(next.active.roleId).toBe(role.id);
  expect(next.sessions.length).toBe(old.sessions.length);
  expect(next.awards.length).toBe(old.awards.length);
  expect(next.plan.length).toBe(120);
  expect(next.skills[0].name).toBe('Reconciliation');
});
test('administrator can review protected modules', async ({ page }) => {
  test.skip(!process.env.Admin__Password, 'Supply bootstrap development credentials.');
  await page.goto('/#/login');
  await page.locator('[name=email]').fill(process.env.Admin__Email!);
  await page.locator('[name=password]').fill(process.env.Admin__Password!);
  await page.locator('form button.primary').click();
  await expect(page.getByText('Service availability')).toBeVisible();
  for (const tab of [
    'Industry',
    'Profession',
    'Role',
    'Mappings',
    'Questions',
    'Assessments',
    'Scoring',
    'AI and sources',
    'Usage',
    'Audit logs',
  ]) {
    await page.locator('.admin nav').getByText(tab, { exact: true }).click();
    await expect(page.locator('main h1').first()).toHaveText(tab);
  }
  await click(page, 'Assessments');
  await click(page, 'Save settings');
  await expect(page.getByText('Changes saved')).toBeVisible();
});
test('every navigation destination renders without exceptions', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  await page.goto('/');
  await expect(page.locator('h1')).toContainText('Alen');
  for (const dest of [
    'roadmap',
    'learn',
    'practice',
    'assessments',
    'tasks',
    'analytics',
    'gaps',
    'leaderboard',
    'achievements',
    'history',
    'hub',
    'bookmarks',
    'settings',
    'profile',
    'market',
    'daily',
    'initial',
    'weekly',
    'notifications',
  ]) {
    await page.goto('/#/' + dest);
    await expect(page.locator('main')).toHaveAttribute('data-route', dest);
    await expect(page.locator('main')).not.toBeEmpty();
  }
  expect(errors).toEqual([]);
});
test('concept lesson, privacy controls, and all practice modes', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('h1')).toContainText('Alen');
  const data = await (await page.request.get('/api/state')).json();
  const skill = data.cat.find((x: any) => x.name === 'Angular');
  await page.goto('/#/lesson/' + skill.id);
  await page
    .getByRole('combobox', { name: 'Concept' })
    .selectOption({ label: '7. Signals' }, { timeout: 5000 });
  await expect(page.getByText(/A signal stores reactive/)).toBeVisible();
  await click(page, 'Check understanding');
  await expect(page.getByText('Question 1 of 3')).toBeVisible();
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
  for (const mode of modes) {
    const res = await api(page, 'start', { mode, count: 10 });
    expect(res.status(), mode).toBe(200);
    const session = await (await page.request.get('/api/session/' + (await res.json()).id)).json();
    if (mode !== 'Previously incorrect') expect(session.questions.length).toBe(10);
    expect(session.questions.every((q: any) => q.answer == null)).toBe(true);
  }
  await page.goto('/#/settings');
  await page.getByLabel('Public display name').fill('Demo learner');
  await click(page, 'Save preferences');
  await expect(page.getByText('Profile saved')).toBeVisible();
});
test('immediate login and reset tokens support sign-in only with the new password', async ({ page }) => {
  const email = 'reset-' + Date.now() + '@example.test';
  const password = 'Example!1New';
  const newPassword = 'Replaced!8New';
  const result = await (
    await api(page, 'auth/register', {
      email,
      password,
      fullName: 'Reset Test',
      confirm: password,
      accept: true,
    })
  ).json();
  const token = (route: string) => new URLSearchParams(route.split('?')[1]).get('token');
  expect(result.approval).toBe('Pending Approval');
  expect(result.route).toBeUndefined();
  expect((await api(page, 'auth/login', { email, password })).status()).toBe(200);
  const reset = await (await api(page, 'auth/forgot', { email })).json();
  expect(
    (await api(page, 'auth/reset', { email, password: newPassword, token: token(reset.route) })).ok(),
  ).toBe(true);
  expect((await api(page, 'auth/login', { email, password })).status()).toBe(400);
  expect((await api(page, 'auth/login', { email, password: newPassword })).ok()).toBe(true);
  expect((await api(page, 'account', { email: 'delete', password: newPassword })).ok()).toBe(true);
});
test('a focused retest improves readiness without deleting other competency scores', async ({ page }) => {
  await api(page, 'auth/demo/0');
  const before = await (await page.request.get('/api/state')).json();
  const angular = before.skills.find((x: any) => x.name === 'Angular');
  async function take(answer: string, topic = 'Signals') {
    const res = await api(page, 'start', {
      mode: 'Topic practice',
      skillId: angular.id,
      count: 1,
      topic,
      format: 'Single choice',
    });
    const start = await res.json();
    const url = '/api/session/' + start.id;
    const session = await (await page.request.get(url)).json();
    const q = session.questions[0];
    expect(q.options).toContain(answer);
    expect((await api(page, 'answer', { id: q.id, value: answer, flag: false })).ok()).toBeTruthy();
    expect((await api(page, 'finish/' + start.id)).ok()).toBeTruthy();
    return (await page.request.get(url)).json();
  }
  const missed = await take('A separate mutable total updated by hand');
  const improved = await take('A computed signal');
  expect(improved.scores[0].score).toBeGreaterThan(missed.scores[0].score);
  // Readiness is rounded and one response may move the underlying average by less than a point.
  await take('A lazy route for reporting', 'Application architecture');
  await take('In an injected order service', 'Services');
  await take('Emit an output event', 'Components');
  const consolidated = await take('Pass a new input reference', 'Change detection');
  expect(consolidated.session.readiness).toBeGreaterThan(missed.session.readiness);
  expect(improved.session.practical).toBe(before.sessions[0].practical);
  expect(improved.session.xp).toBe(0);
});
