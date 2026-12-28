import { compose } from './career';
export async function download(kind: string, value: any) {
  let bytes: any,
    ext = 'pdf';
  if (kind === 'DOCX') {
    const { zipSync, strToU8 } = await import('fflate');
    ext = 'docx';
    const xml = (t: string) =>
      t
        .replace(/[\u0000-\u0008\u000b\u000c\u000e-\u001f]/g, '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;');
    const urls: string[] = [];
    const p = compose(value)
      .trim()
      .split('\n')
      .map((line, i) => {
        const head = !i || /^[A-Z ]{2,25}$/.test(line);
        const runs = line
          .split(/(https?:\/\/[^\s]+)/g)
          .map((t) => {
            const link = /^https?:\/\//.test(t);
            const font = /[\u0d00-\u0d7f]/.test(t)
              ? 'Noto Sans Malayalam'
              : /[\u0b80-\u0bff]/.test(t)
                ? 'Noto Sans Tamil'
                : 'Noto Sans Devanagari';
            const run =
              '<w:r><w:rPr><w:rFonts w:ascii="Calibri" w:cs="' +
              font +
              '"/>' +
              (head ? '<w:b/>' : '') +
              (link ? '<w:u w:val="single"/>' : '') +
              '<w:sz w:val="' +
              (!i ? 36 : head ? 26 : 22) +
              '"/></w:rPr><w:t xml:space="preserve">' +
              xml(t) +
              '</w:t></w:r>';
            return link ? '<w:hyperlink r:id="url' + urls.push(t) + '">' + run + '</w:hyperlink>' : run;
          })
          .join('');
        return (
          '<w:p><w:pPr>' +
          (head ? '<w:keepNext/>' : '') +
          '<w:widowControl/><w:spacing w:after="90"/></w:pPr>' +
          runs +
          '</w:p>'
        );
      })
      .join('');
    bytes = zipSync({
      '[Content_Types].xml': strToU8(
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>',
      ),
      '_rels/.rels': strToU8(
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>',
      ),
      'word/_rels/document.xml.rels': strToU8(
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">' +
          urls
            .map(
              (u, i) =>
                '<Relationship Id="url' +
                (i + 1) +
                '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink" TargetMode="External" Target="' +
                xml(u) +
                '"/>',
            )
            .join('') +
          '</Relationships>',
      ),
      'word/document.xml': strToU8(
        '<w:document xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>' +
          p +
          '<w:sectPr><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:left="1050" w:right="1050" w:top="1050" w:bottom="1050"/></w:sectPr></w:body></w:document>',
      ),
    });
  } else {
    const { PDFDocument, StandardFonts, rgb, PDFString } = await import('pdf-lib');
    const pdf = await PDFDocument.create(),
      accent = rgb(0.34, 0.21, 0.86);
    const font = await pdf.embedFont(StandardFonts.Helvetica);
    let page = pdf.addPage([595, 842]),
      y = 776;
    const fonts: Record<string, typeof font> = { latin: font };
    const split = (text: string) =>
      text.match(
        /[\u0d00-\u0d7f\u200c\u200d]+|[\u0900-\u097f]+|[\u0b80-\u0bff]+|[^\u0d00-\u0d7f\u0900-\u097f\u0b80-\u0bff\u200c\u200d]+/gu,
      ) || [];
    const family = (t: string) =>
      /[\u0d00-\u0d7f\u200c\u200d]/.test(t)
        ? 'malayalam'
        : /[\u0900-\u097f]/.test(t)
          ? 'devanagari'
          : /[\u0b80-\u0bff]/.test(t)
            ? 'tamil'
            : 'latin';
    const body =
      kind === 'Certificate'
        ? JSON.stringify(value)
        : compose(value).trim().replace(/\r/g, '').replace(/\t/g, '  ');
    for (const name of new Set(split(body).map(family))) {
      if (fonts[name]) continue;
      pdf.registerFontkit((await import('@pdf-lib/fontkit')).default);
      const response = await fetch('/fonts/' + name + '.ttf');
      if (!response.ok) throw Error('Unable to load the font. Try DOCX.');
      fonts[name] = await pdf.embedFont(await response.arrayBuffer());
    }
    const width = (t: string, size: number) =>
      split(t).reduce((w, s) => w + fonts[family(s)].widthOfTextAtSize(s, size), 0);
    function space(min: number) {
      if (y < min) {
        page = pdf.addPage([595, 842]);
        y = 776;
      }
    }
    async function line(t: string, size = 12, color = rgb(0.08, 0.11, 0.2), url = '') {
      space(55);
      let x = 52;
      for (const run of split(t)) {
        const f = fonts[family(run)];
        page.drawText(run, { x, y, size, font: f, color });
        x += f.widthOfTextAtSize(run, size);
      }
      if (url)
        page.node.addAnnot(
          pdf.context.register(
            pdf.context.obj({
              Type: 'Annot',
              Subtype: 'Link',
              Rect: [52, y - 3, x, y + size],
              Border: [0, 0, 0],
              A: {
                Type: 'Action',
                S: 'URI',
                URI: PDFString.of(encodeURI(url).replaceAll('(', '%28').replaceAll(')', '%29')),
              },
            }),
          ),
        );
      y -= size + 8;
    }
    if (kind === 'Certificate') {
      const QR = (await import('qrcode')).default;
      const url = location.origin + '/certificate/' + value.code;
      page.drawRectangle({ x: 24, y: 24, width: 547, height: 794, borderColor: accent, borderWidth: 2 });
      await line('PraGa Test', 25, accent);
      y -= 48;
      await line('Certificate of Achievement', 31);
      y -= 42;
      await line('Awarded to');
      await line(value.learner, 24, accent);
      y -= 18;
      await line(value.title, 18);
      await line(value.result);
      await line(new Date(value.created).toLocaleDateString());
      await line('Reference ' + value.code, 10);
      y -= 18;
      await line('A PraGa Test learning achievement only.');
      await line('No accreditation, professional qualification or clinical license is conferred.', 11);
      const image = await pdf.embedPng(await QR.toDataURL(url));
      page.drawImage(image, { x: 46, y: 140, width: 135, height: 135 });
      y = 110;
      await line(url, 9);
      y = 55;
      await line(
        '© ' +
          new Date().getFullYear() +
          ' PraGa Test. All rights reserved. Powered by Alen Mathew Zachariah',
        9,
        accent,
      );
    } else {
      if (!body) throw Error('Add résumé content before exporting.');
      const segmenter = new Intl.Segmenter(undefined, { granularity: 'grapheme' });
      for (const [i, paragraph] of body.split('\n').entries()) {
        if (!paragraph.trim()) {
          y -= 9;
          continue;
        }
        const heading = !i || /^[A-Z ]{2,25}$/.test(paragraph);
        if (heading) space(92);
        const size = !i ? 21 : heading ? 14 : 11;
        let buffer = '',
          url = '';
        const flush = async () => {
          if (buffer.trim()) await line(buffer.trimEnd(), size, heading || url ? accent : undefined, url);
          buffer = '';
          url = '';
        };
        for (const token of paragraph.match(/\S+\s*/g) || []) {
          const link = /^https?:\/\//.test(token) ? token.trim() : '';
          if (link || width(buffer + token, size) > 482) await flush();
          url = link;
          if (width(token, size) > 482) {
            for (const { segment } of segmenter.segment(token)) {
              if (width(buffer + segment, size) > 482) {
                await flush();
                url = link;
              }
              buffer += segment;
            }
          } else buffer += token;
          if (link) await flush();
        }
        await flush();
      }
    }
    bytes = await pdf.save();
  }
  const a = document.createElement('a');
  a.href = URL.createObjectURL(
    new Blob([bytes], {
      type:
        ext === 'pdf'
          ? 'application/pdf'
          : 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    }),
  );
  a.download = (kind === 'Certificate' ? 'PraGa-Achievement' : 'Resume') + '.' + ext;
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 20000);
}
