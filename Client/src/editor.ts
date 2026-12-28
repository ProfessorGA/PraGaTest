import { EditorView, keymap, lineNumbers } from '@codemirror/view';
import { history, defaultKeymap, historyKeymap, indentWithTab } from '@codemirror/commands';
import { defaultHighlightStyle, syntaxHighlighting, StreamLanguage } from '@codemirror/language';
import { php } from '@codemirror/lang-php';
import { go } from '@codemirror/legacy-modes/mode/go';
import { r } from '@codemirror/legacy-modes/mode/r';
import { swift } from '@codemirror/legacy-modes/mode/swift';
import { ruby } from '@codemirror/legacy-modes/mode/ruby';
import { rust } from '@codemirror/legacy-modes/mode/rust';
import { shell } from '@codemirror/legacy-modes/mode/shell';
import { csharp, c, scala, kotlin, dart } from '@codemirror/legacy-modes/mode/clike';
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
  grammar.PHP = php();
  for (const [k, v] of Object.entries({
    C: c,
    Scala: scala,
    Kotlin: kotlin,
    Dart: dart,
    R: r,
    Go: go,
    Swift: swift,
    Ruby: ruby,
    Rust: rust,
    Bash: shell,
  }))
    grammar[k] = StreamLanguage.define(v);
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
