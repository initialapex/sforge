# Decision format: a question the developer answers from its card

sforge-app shows a question as a card, and the developer decides from the card alone, without opening the
conversation. So the question itself carries the reason, the options with their pros and cons, and your
recommendation. sforge-app parses this format: keep the field names, the lead words, and the punctuation exactly.

## What a question holds

Every question with two or more real alternatives has:

- **The cause**: why it has to be decided now. At most 80 characters; the first sentence is understandable on its own.
- **For every option its pros and cons**: at most 2 of each, each at most 30 characters. Take them from the code, the
  request, or a run. Never invent one: an option without a real drawback says `沒有明顯缺點` (`no clear drawback`).
- **Your recommendation with its reason.** Without a basis for one, recommend nothing and say what information
  is missing in the cause itself, not only in `why` or in your message.

English text may be twice as long. Write all of it in the developer's language (`developerLanguage`).

A permission, a failure report, a manual check, a confirmation or a reason you ask for (dispatching, abandoning), and
the PR, MR, and Merge cards are no choice between alternatives: they get a cause, but no pros, cons, or
recommendation.

## Lead words

One option's text is one line: `優點：a；b。缺點：c。`, and for the recommended option of an AskUserQuestion call also
`建議：reason。` after it. `；` separates two items and `。` ends a part, so neither appears inside an item. In every
language other than Traditional Chinese use the English words: `Pros: a; b. Cons: c. Recommended: reason.`, with
neither `;` nor `.` inside an item.

## In Open (the req file)

| Field | Content |
|-------|---------|
| `cause` | The cause, one line |
| `options` | Plain names only, separated by `\|` |
| `tradeoffs` | One line per option, indented by two spaces and numbered in the order of `options` from 1; without `建議：` |
| `recommend` | The number of the recommended option, not its name; leave it out without a recommendation |
| `why` | The reason for the recommendation |
| `if-wrong` | What it costs to change the answer later, one line |

`cause`, `tradeoffs`, and `if-wrong` are optional for a reader: an entry without them, or with an option's name in
`recommend`, is an older one and stays valid. A reader compares `recommend` with the option names first and takes it
as a number only when none is equal.

```markdown zh-TW
### export-format
- question: 庫存清單要匯出成哪一種格式？
- cause: 格式還沒定，這會決定要不要加新套件。不先定，匯出的測試寫不出來。
- options: CSV | Excel
- tradeoffs:
  1. 優點：不用加套件；任何工具都能開。缺點：Excel 直接開可能把料號前面的 0 吃掉。
  2. 優點：欄位型別不會跑掉；可以加篩選。缺點：要加一個 MIT 授權的套件。
- recommend: 1
- why: 倉庫只需要看清單，不需要公式或格式。
- if-wrong: 之後改成 Excel 要重寫匯出，但不影響其他功能。
```

```markdown en
### export-format
- question: Which format is the stock list exported in?
- cause: The format is open, and it decides whether we add a package. The export tests need it first.
- options: CSV | Excel
- tradeoffs:
  1. Pros: no new package; every tool opens it. Cons: Excel may drop leading zeros of part numbers.
  2. Pros: column types are kept; it can have filters. Cons: it needs a package with an MIT license.
- recommend: 1
- why: The warehouse only reads the list and needs no formulas or formatting.
- if-wrong: Changing to Excel later means a new export, but touches nothing else.
```

## In AskUserQuestion

The tool has no fields for this, so the texts carry it:

- `question`: the cause, a line break, and the question alone as the last line. This holds for every call, also one
  without pros and cons; a question of one line means that there is no cause. The link of a PR or MR card stays in that
  last line, and the `header` that a phase prescribes stays as it is: the app finds the card by both.
- `description`: pros, cons, and for the recommended option the reason, all in **one line**. Claude Code's terminal
  shows a line break in a description as a broken character.
- The recommended option comes first and is the only one with `建議：`. No option with `建議：` means no
  recommendation. Add no `(Recommended)` to a label.

```json zh-TW
{
  "questions": [
    {
      "header": "匯出格式",
      "question": "格式還沒定，這會決定要不要加新套件。不先定，匯出的測試寫不出來。\n庫存清單要匯出成哪一種格式？",
      "multiSelect": false,
      "options": [
        { "label": "CSV", "description": "優點：不用加套件；任何工具都能開。缺點：Excel 直接開可能把料號前面的 0 吃掉。建議：倉庫只需要看清單，不需要公式或格式。" },
        { "label": "Excel", "description": "優點：欄位型別不會跑掉；可以加篩選。缺點：要加一個 MIT 授權的套件。" }
      ]
    }
  ]
}
```

```json en
{
  "questions": [
    {
      "header": "Format",
      "question": "The format is open, and it decides whether we add a package. The export tests need it first.\nWhich format is the stock list exported in?",
      "multiSelect": false,
      "options": [
        { "label": "CSV", "description": "Pros: no new package; every tool opens it. Cons: Excel may drop leading zeros of part numbers. Recommended: the warehouse only reads the list." },
        { "label": "Excel", "description": "Pros: column types are kept; it can have filters. Cons: it needs a package with an MIT license." }
      ]
    }
  ]
}
```

The last line of a PR card's question: `PR https://github.com/example/calc/pull/7 合併了嗎？`

## Never end a turn with a question in text

A question that stands only in your reply becomes no card, and the developer who looks at the app does not know that
you wait. When you need an answer, use one of these:

| What you need | How |
|---------------|-----|
| A class B decision of the spec phase | An Open entry, asked in its round |
| The review of a mockup or of the spec | A review stop ([review-stops.md](review-stops.md)); a card only when the host refuses its script |
| Anything else: a confirmation, a manual check, a reason, what to change | One AskUserQuestion call |

A question without fixed answers goes through AskUserQuestion too: offer the likeliest answers as options; the
developer types any other under 其他 (Other). An answer that is no option's label is what they typed: act on it as
their own words, and do not ask again for what it already says.

Only when the session has no AskUserQuestion tool do you ask in your reply, with the same content.
