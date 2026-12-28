import { request } from './request';
export type Sheet = { source: string; text: string; review?: string };
export function monthsWorked(text: string) {
  const ranges: number[][] = [];
  for (const match of text.matchAll(
    /\b(0?[1-9]|1[012])[\/.-](19\d{2}|20\d{2})\s*(?:-|–|—|to)\s*(?:(0?[1-9]|1[012])[\/.-](19\d{2}|20\d{2})|present|current)\b/gi,
  )) {
    const now = new Date(),
      a = Number(match[2]) * 12 + Number(match[1]) - 1,
      b = match[3] ? Number(match[4]) * 12 + Number(match[3]) : now.getFullYear() * 12 + now.getMonth() + 1;
    if (a < b && b <= now.getFullYear() * 12 + now.getMonth() + 1) ranges.push([a, b]);
  }
  let end = 0,
    n = 0;
  for (const [a, b] of ranges.sort((x, y) => x[0] - y[0])) {
    n += Math.max(0, b - Math.max(end, a));
    end = Math.max(end, b);
  }
  return n;
}
const sections: Record<string, string> = {
  profile: 'summary',
  'professional summary': 'summary',
  objective: 'summary',
  'work experience': 'experience',
  'work history': 'experience',
  employment: 'experience',
  'employment history': 'experience',
  'professional experience': 'experience',
  'technical skills': 'skills',
  'technology stack': 'skills',
  technologies: 'skills',
  certificates: 'certifications',
  'professional certifications': 'certifications',
  qualifications: 'education',
  'academic qualifications': 'education',
  achievements: 'achievements',
  portfolio: 'links',
  internships: 'internships',
  responsibilities: 'experience',
};
export function fields(sheets: Sheet[]) {
  const furniture = new Set<string>();
  const boundaries = sheets
    .filter((s) => s.source.startsWith('Page '))
    .map((s) => s.text.split('\n'))
    .filter((a) => a.length > 3)
    .map((a) => [a[0], a.at(-1)]);
  for (const line of boundaries[0] || [])
    if (
      line &&
      boundaries.length > 1 &&
      boundaries.filter((a) => a.includes(line)).length > boundaries.length * 0.6
    )
      furniture.add(line);
  const printed = new Set<string>();
  const groups = new Map<string, { value: string; source: Set<string> }>();
  let field = 'other';
  const add = (key: string, line: string, place: string) => {
    const group = groups.get(key) || { value: '', source: new Set<string>() };
    group.source.add(place);
    group.value += (group.value ? '\n' : '') + line;
    groups.set(key, group);
  };
  const first = sheets[0]?.text.trim().split('\n')[0];
  for (const s of sheets)
    for (let line of s.text.split('\n')) {
      if (furniture.has(line)) {
        if (printed.has(line)) continue;
        printed.add(line);
      }
      line = line.trim();
      if (!line) continue;
      const [label, ...rest] = line.split(':');
      const name = label.toLowerCase().trim();
      const next =
        sections[name] ||
        ([
          'name',
          'summary',
          'location',
          'contact',
          'education',
          'experience',
          'projects',
          'skills',
          'languages',
          'publications',
          'awards',
          'certifications',
          'links',
        ].includes(name)
          ? name
          : '');
      if (next) {
        field = next;
        line = rest.join(':').trim();
        if (!line) continue;
      }
      if (/^[A-Z ]{5,42}$/.test(line) && !next && line !== first) field = 'other';
      const kind = /^https?:\/\//.test(line)
        ? 'links'
        : /[\w.+-]+@[\w.-]+|^\+?\d[\d ()-]{8,}$/.test(line)
          ? 'contact'
          : line === first && field === 'other' && line.length <= 80
            ? 'name'
            : field;
      add(kind, line, s.source);
    }
  const months = monthsWorked(groups.get('experience')?.value || '');
  return {
    months,
    rows: [...groups].map(([key, g]) => ({
      key,
      source: [...g.source].join(', '),
      suggested: g.value,
      original: g.value,
      accept: false,
    })),
  };
}
async function ocr(page: any, signal: AbortSignal) {
  const v = page.getViewport({ scale: Math.min(2, 2400 / Math.max(page.view[2], page.view[3])) });
  const c = document.createElement('canvas');
  c.width = v.width;
  c.height = v.height;
  await page.render({ canvasContext: c.getContext('2d'), viewport: v }).promise;
  const { createWorker } = (await import('tesseract.js')).default;
  const base = location.origin + '/reader/';
  const worker = await createWorker('eng', 1, {
    workerPath: base + 'worker.min.js',
    workerBlobURL: false,
    langPath: base,
    corePath: base + 'tesseract-core-lstm.wasm.js',
    cacheMethod: 'none',
  });
  const stop = () => void worker.terminate();
  signal.addEventListener('abort', stop, { once: true });
  try {
    signal.throwIfAborted();
    const result = await worker.recognize(c);
    return result.data.text;
  } finally {
    signal.removeEventListener('abort', stop);
    stop();
    c.width = c.height = 0;
  }
}
function lines(items: any[], width: number) {
  const words = items
    .filter((x) => x.str?.trim())
    .map((x) => ({ x: x.transform[4], y: x.transform[5], w: x.width, s: x.str.trim() }));
  const divider = [0.36, 0.4, 0.45, 0.5, 0.55, 0.6]
    .map((t) => t * width)
    .find(
      (x) =>
        words.filter((w) => w.x > x).length >= 3 &&
        words.filter((w) => w.x + w.w < x).length >= 3 &&
        words.filter((w) => w.x < x && w.x + w.w > x).length <= 1,
    );
  const column = (x: number) => (divider && x >= divider ? 1 : 0);
  words.sort((a, b) => column(a.x) - column(b.x) || (Math.abs(a.y - b.y) < 2 ? a.x - b.x : b.y - a.y));
  return words
    .map(
      (w, i) =>
        (i && Math.abs(w.y - words[i - 1].y) < 2 && column(w.x) === column(words[i - 1].x) ? ' ' : '\n') +
        w.s,
    )
    .join('')
    .trim();
}
export async function readCV(
  file: File,
  signal: AbortSignal,
  step: (stage: string, a: number, b: number) => void,
) {
  if (file.size > 5000000 || !file.size) throw Error('Use a non-empty PDF or DOCX up to 5 MB.');
  const buf = new Uint8Array(await file.arrayBuffer());
  const head = String.fromCharCode(...buf.slice(0, 5));
  const sheets: Sheet[] = [];
  if (/\.docx$/i.test(file.name) && head.startsWith('PK\u0003\u0004')) {
    const form = new FormData();
    form.append('file', file);
    form.append('document', 'true');
    const data = await request('resume', form);
    sheets.push(...data.sections);
    signal.throwIfAborted();
  } else if (/\.pdf$/i.test(file.name) && head === '%PDF-') {
    const lib = await import('pdfjs-dist');
    lib.GlobalWorkerOptions.workerSrc = '/reader/pdf.worker.min.mjs';
    const job = lib.getDocument({
      data: buf,
      isEvalSupported: false,
      stopAtErrors: true,
      maxImageSize: 12000000,
      useWasm: false,
    } as any);
    const stop = () => void job.destroy();
    signal.addEventListener('abort', stop, { once: true });
    try {
      const pdf = await job.promise;
      if (pdf.numPages > 60) throw Error('This file exceeds 60 pages. Split it into smaller files.');
      for (let n = 1; n <= pdf.numPages; n++) {
        signal.throwIfAborted();
        step('Reading CV · page ' + n + ' of ' + pdf.numPages, n - 1, pdf.numPages);
        const s: Sheet = { source: 'Page ' + n, text: '' };
        sheets.push(s);
        try {
          const page = await pdf.getPage(n);
          s.text = lines((await page.getTextContent()).items, page.view[2]);
          const links = (await page.getAnnotations())
            .map((x: any) => x.url)
            .filter((x: any) => /^https?:/.test(x) && !s.text.includes(x));
          if (s.text.replace(/\s/g, '').length < 18 || s.text.includes('\uFFFD')) {
            s.review = 'Low text coverage. Check this page manually.';
            step('Local English OCR · page ' + n, n - 1, pdf.numPages);
            const scan = await ocr(page, signal);
            if (scan.trim()) {
              s.text += (s.text ? '\n' : '') + scan;
              s.review = 'Local OCR · check spelling and numbers.';
            }
          }
          if (links.length) s.text += '\n' + links.join('\n');
          page.cleanup();
        } catch {
          s.review = 'Partial · reading or OCR failed. Enter missing text or retry.';
        }
      }
    } catch (e: any) {
      throw Error(
        e.name === 'PasswordException'
          ? 'Password protected. Remove protection from an authorized copy first.'
          : e.message || 'Unreadable PDF. Re-export the document.',
      );
    } finally {
      signal.removeEventListener('abort', stop);
      await job.destroy();
    }
  } else throw Error('File contents do not match a supported PDF or DOCX.');
  signal.throwIfAborted();
  if (sheets.map((x) => x.text).join('').length > 50000)
    throw Error('Over 50,000 characters. Split your document. No fields were applied.');
  return sheets;
}
