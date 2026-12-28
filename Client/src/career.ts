export const rounds = [
  'Initial screening',
  'Technical assessment',
  'Practical assessment',
  'Problem-solving round',
  'Advanced technical round',
  'System design round',
  'Managerial round',
  'HR round',
];
export const communication = [
  [
    'Self-introduction',
    'Introduce yourself to a hiring manager in three sentences.',
    'I work in quality assurance. I focus on accessible services. I enjoy improving how teams test releases.',
  ],
  [
    'Professional email',
    'Request a review by Friday.',
    'Could you review the draft by Friday? I will update it after the review.',
  ],
  [
    'Workplace communication',
    'Explain a delay and agree on a new delivery date.',
    'Testing revealed a problem. I can deliver the revised version on Monday. Does that work for you?',
  ],
  [
    'Behavioral interview',
    'Describe a disagreement using situation, task, action and result.',
    'We had conflicting priorities. I organized a review, and we agreed on a shorter first release.',
  ],
  [
    'Technical explanation',
    'Explain a complex feature without acronyms.',
    'The app keeps a local copy of the guide so it opens even when you lose your connection.',
  ],
  [
    'Grammar and vocabulary',
    'Improve this sentence. “i want to discuss about the change”',
    'I would like to discuss the change.',
  ],
  [
    'Professional writing',
    'Summarize a decision and its owner.',
    'The team agreed to test the new process. The operations lead will review the results next week.',
  ],
];
export function compose(r: any) {
  return Object.entries(r)
    .filter(([k, v]) => k !== 'key' && v)
    .map(([k, v]) => (k === 'name' ? String(v) : k.toUpperCase() + '\n' + v))
    .join('\n\n');
}
export function scoreReply(text: string, topic: string) {
  const evidence = [
    [/\b(i|we|my|our)\b/i, 'Identify your own role.'],
    [/\b(because|since|therefore|so|reason|to avoid)\b/i, 'Explain your reasoning.'],
    [/\d|\b(result|outcome|impact|improved|measured|confirmed)\b/i, 'Include a concrete outcome.'],
    [
      /\b(test|check|example|verified|review|compared|evaluated)\w*/i,
      'Give an example or a way to check it.',
    ],
  ] as const;
  const gaps = evidence.filter(([re]) => !re.test(text)).map((x) => x[1]);
  return {
    score: (4 - gaps.length) * 25,
    why:
      (gaps.join(' ') || 'Your example includes ownership, reasoning, evidence and a result.') +
      (topic ? ' Connect it to ' + topic + '.' : ''),
  };
}
function words(t: string) {
  return t
    .toLowerCase()
    .split(/[^a-z0-9+#.]+/)
    .filter((x) => x.length > 2);
}
export function paths(s: any, interest = '') {
  const entry = (id: number) => s.cat.find((e: any) => e.id === id);
  const roles = s.cat.filter(
    (e: any) =>
      e.kind === 'Role' &&
      e.enabled &&
      e.id !== s.active.roleId &&
      [s.profile.industryId, entry(entry(s.active.roleId)?.parentId)?.parentId].includes(
        entry(e.parentId)?.parentId,
      ),
  );
  const overlap = words(interest || '');
  return roles
    .map((r: any) => {
      const req = s.requirements
        .filter((e: any) => e.roleId === r.id)
        .map((e: any) => entry(e.skillId))
        .filter((e: any) => e?.enabled);
      const assessed = req
        .map((e: any) => s.skills.find((x: any) => x.id === e.id && x.score != null))
        .filter(Boolean);
      const matching = assessed.filter((x: any) => x.score >= s.bands[2]),
        gaps = assessed.filter((x: any) => x.score < s.bands[2]),
        unknown = req.filter((e: any) => !assessed.some((x: any) => x.id === e.id));
      const compatibility = assessed.length ? Math.round((100 * matching.length) / req.length) : null;
      const readiness = assessed.length
        ? Math.round(assessed.reduce((n: number, x: any) => n + x.score, 0) / assessed.length)
        : null;
      const advanced = /Lead|Senior|Manager|Architect|Producer|Specialist|Principal|Director/.test(r.name);
      const interestScore = overlap.filter((x) =>
        (r.name + ' ' + req.map((e: any) => e.name).join(' ')).toLowerCase().includes(x),
      ).length;
      const category =
        compatibility != null && compatibility >= 70 && (!advanced || s.profile.years >= 3)
          ? 0
          : (advanced && s.profile.years < 3) || unknown.length > req.length / 2
            ? 2
            : 1;
      const names = (arr: any[]) => arr.map((x) => x.name).join(', ') || 'None recorded';
      const days = Math.ceil((unknown.length * 30 + gaps.length * 120 + 30) / s.active.minutes);
      return {
        id: r.id,
        role: r.name,
        compatibility,
        readiness,
        category,
        matching: names(matching),
        gaps: names(gaps),
        unknown: names(unknown),
        requirements: req.length,
        assessed: assessed.length,
        days,
        skills: names(req),
        advanced,
        source: r.created,
        order:
          (compatibility || 0) +
          interestScore * 12 +
          (r.parentId === s.profile.professionId ? 10 : 0) +
          assessed.filter((x: any) => x.change > 0).length,
      };
    })
    .filter((x: any) => x.requirements)
    .sort((a: any, b: any) => b.order - a.order)
    .slice(0, 12);
}
export function jobMatch(s: any, text: string) {
  const lines = text.split(/[\n;•]|\. (?=[A-Z])/).filter((x) => x.trim().length > 1);
  const mentions=matchesSkill;
  const skills = s.cat
    .filter((e: any) => e.enabled && e.kind === 'Skill' && mentions(text, e.name))
    .map((e: any) => e.name);
  const preferred = skills.filter((x: string) =>
    lines.some((l) => /preferred|nice to have|bonus|desirable/i.test(l) && mentions(l, x)),
  );
  const required = skills.filter((x: string) => !preferred.includes(x));
  const measured = skills
    .map((name: string) => s.skills.find((e: any) => e.name === name && e.score != null))
    .filter(Boolean);
  const match = measured.filter((x: any) => x.score >= s.bands[2]).map((x: any) => x.name);
  const gaps = measured
    .filter((x: any) => x.score < s.bands[2])
    .sort((a: any, b: any) => a.score - b.score)
    .map((x: any) => x.name);
  const unknown = skills.filter((x: string) => !measured.some((m: any) => m.name === x));
  const extract = (re: RegExp) =>
    lines
      .filter((l) => re.test(l))
      .slice(0, 4)
      .join(' · ') || 'Not stated';
  const experience = extract(/\d+\+?\s*(years?|yrs?)|experience/i);
  return {
    skills,
    preferred,
    required,
    match,
    gaps,
    unknown,
    score: measured.length ? Math.round((100 * match.length) / skills.length) : null,
    priorities: [...gaps, ...unknown],
    days: Math.ceil((120 * gaps.length + 30 * unknown.length + 30) / s.active.minutes),
    experience,
    qualifications: extract(/degree|diploma|qualification|certif|registration|licen[cs]/i),
    duties: extract(/responsib|deliver|manage|lead|design|build|support|maintain|develop/i),
    expectations: extract(/must|proficien|required|skills|expert|technical/i),
  };
}
export function practice(job: any, m: any, s: any) {
  const role = job.role || 'your target role',
    t = m.priorities?.[0] || m.skills?.[0] || s.skills[0]?.name || role,
    c = job.company || 'this organization';
  return [
    'What experience prepares you for ' + role + ' at ' + c + '?',
    'Explain a decision involving ' + t + '. What alternatives did you consider?',
    'Draft a short, fictional work sample using ' +
      t +
      '. State the acceptance criteria and how you would check them.',
    'A deadline changes halfway through the task. What do you protect first and why?',
    'When would your usual approach to ' + t + ' fail? How would you detect the problem?',
    'Design a process or system to deliver consistent quality in ' +
      role +
      '. Explain the handoffs and failure handling.',
    'Describe a disagreement about priorities and the outcome you helped achieve.',
    'What would you ask ' + c + ' about this role and its expectations for the first 90 days?',
  ];
}

export function matchesSkill(text:string,skill:string){
 const aliases:Record<string,string>={'vue.js':'vue(?:\\.js)?','react':'react(?![ -]+native)','react native':'react[ -]+native','frontend developer':'front[ -]?end developer','c#':'c#|c sharp','selenium webdriver':'selenium(?: webdriver)?','rest assured':'rest[ -]?assured'};
 const token=aliases[skill.toLowerCase()]||skill.replace(/[.*+?^$()|[\]\\{}]/g,'\\$&');
 return new RegExp('(^|[^a-z0-9+#])(?:'+token+')(?![a-z0-9+#])','i').test(text);
}
export function suggestions(s:any,claims:any[],current:number,target:number,search:string,focus:string){
 const keys=new Set(claims.map(x=>x.skillId));
 const ids=(role:number)=>new Set(s.requirements.filter((r:any)=>r.roleId===role).map((r:any)=>r.skillId));
 const now=ids(current),goal=ids(target);
 const clean=(x:string)=>x.toLowerCase().replace(/[\s.-]/g,'');
 return s.cat.filter((x:any)=>x.enabled&&x.kind==='Skill'&&!keys.has(x.id)&&(!search||clean(x.name).includes(clean(search))||matchesSkill(search,x.name))).map((x:any)=>{
 const a=goal.has(x.id),b=now.has(x.id),f=focus&&matchesSkill(focus,x.name);
 return {...x,weight:(a?5:0)+(b?2:0)+(f?10:0),why:[a&&'Core for your goal',b&&'Useful in your current role',a&&b&&'Transferable',f&&'Focus',!s.skills.some((v:any)=>v.id===x.id&&v.score!=null)&&'Needs assessment'].filter(Boolean).join(' · ')};
 }).sort((a:any,b:any)=>b.weight-a.weight||a.name.localeCompare(b.name));
}
