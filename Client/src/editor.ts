import { EditorView, keymap, lineNumbers } from '@codemirror/view';
import { history, defaultKeymap, historyKeymap, indentWithTab } from '@codemirror/commands';
import { defaultHighlightStyle, syntaxHighlighting, StreamLanguage } from '@codemirror/language';
import { csharp } from '@codemirror/legacy-modes/mode/clike';
import { javascript } from '@codemirror/lang-javascript';
import { python } from '@codemirror/lang-python';
import { sql } from '@codemirror/lang-sql';
import { cpp } from '@codemirror/lang-cpp';
import { java } from '@codemirror/lang-java';
export function mount(parent: HTMLElement, lang: string, doc: string) {
  const grammar: any = {
    Python: python(),
    JavaScript: javascript(),
    TypeScript: javascript({ typescript: true }),
    SQL: sql(),
    Java: java(),
    'C++': cpp(),
    'C#': StreamLanguage.define(csharp),
  };
  return new EditorView({
    parent,
    doc,
    extensions: [
      lineNumbers(),
      history(),
      keymap.of([...defaultKeymap, ...historyKeymap, indentWithTab]),
      EditorView.lineWrapping,
      syntaxHighlighting(defaultHighlightStyle),
      grammar[lang] || [],
    ],
  });
}
