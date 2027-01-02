# Review stops: when the spec phase waits for the developer

At a review stop the spec phase waits until the developer has looked. The developer answers in sforge-app (the 草圖
and 規格 tabs of the task) or in the conversation; both count the same.

| Stop | When | What the developer reviews |
|------|------|----------------------------|
| `mockup` | Every mockup version of `ui-ux`, one at a time | The mockup: accept it, or send a sketch or words |
| `spec-mid` | A round of questions goes out while a case, decision, or diagram is at `review: needed` | Those items, together with the questions |
| `spec-final` | The spec is complete, in phase `spec-gate` | The whole spec |

Low-confidence items without a question left to ask get no `spec-mid`: `spec-final` covers them. A study has no
stops.

## The script

`scripts/ReviewStop.ps1` in this skill's folder is the only way to write a stop: the app skips an entry with a typo
without a word. Run it inside the worktree, in the form of the shell tool you use:

| Tool | Command |
|------|---------|
| PowerShell | `& "<this skill's folder>\scripts\ReviewStop.ps1" <action>` |
| Bash | `powershell -NoProfile -ExecutionPolicy Bypass -File "<this skill's folder>/scripts/ReviewStop.ps1" <action>` |

When the host refuses it, see [When the host refuses the script](#when-the-host-refuses-the-script).

`mockup` runs the ui-ux skill's theme check first and refuses a mockup whose theme values have no real source, or are
left over from the template. Send its message to `ui-ux` for a new version; do not edit the mockup yourself.

| Action | What it does |
|--------|--------------|
| `mockup -Ref .sforge/scratch/<screen>-v<n>.html -Summary '<key points>'` | Stops for this mockup version. The summary is the proposal's key points: what this version shows and what changed |
| `spec-mid -Summary '<text>'`, `spec-final -Summary '<text>'` | Stops for the spec and prints the diagrams of Design for your message; the script counts the rounds. The summary says, one line each: what the task solves, what changed since the last round (not in the first), and the point you are least sure of |
| `show` | Prints the newest mockup stop and the newest spec stop with their state: `waiting`, or the developer's answer |
| `clear -Kind mockup` or `clear -Kind spec` | Withdraws the waiting stops after an answer in the conversation; a newest stop that the app has answered stays |

Every stop needs its summary, in the developer's language and at most five short lines; the script refuses one
without it or with more. Keep the single quotes, so the shell expands nothing in it; a line break inside them is
fine. Write no apostrophe in it and do not start it with `/` (Git Bash rewrites that as a path).

Never write `.sforge/review-stop.json` by hand, and never write `.sforge/review-stop-answers.json`: that file is the
app's.

## When the host refuses the script

The host can refuse one form and run the other, so try the form of the other tool once. Not when the refusal says that
the developer declined, or that a rule or a hook forbids the script: that is an answer, not a matter of form. A
refused `show` counts for every action; do not try the others.

Refused in both, or forbidden: write no stop, and review in the conversation with one AskUserQuestion card. The
developer may see the card alone, so the card is enough to decide:

- The first line says that the stop could not be written and quotes the refusal.
- Then the key points, one line each. For a spec: the goal, what each diagram of Design shows, and every
  `review: needed` item with its `review-why`. For a mockup: what this version shows and what changed. Then the
  path of the file to read, `.sforge/req.md` or the mockup.
- The last line asks for the review. Option 1 accepts, option 2 wants changes. It is a confirmation: no pros and cons.
- At `spec-mid` the Open questions of the round are further questions of the same call.

The card counts like an answer in the conversation: skip `show` and `clear`. A stop from before the refusal stays in
the app; say so when you know of one. Your message after the answer names the refusal and the tool of each try, so the
developer can find the setting.

Never give the developer the script to run, never make its approval a condition of the review, and never wrap or copy
the script: they only have to answer. For a mockup, run the theme check of the ui-ux skill yourself first, because the
stop did not; when that is refused too, say on the card that the theme values are unchecked.

## Stop and wait

1. Record the progress so far, then write the stop. It is the last command of the turn: the message follows at once.
2. Tell the developer in one message what to review.
   - sforge-app started this session (`mcp__sforge_app__open_task` is among your tools, also as a deferred one): the
     summary of the stop and the tab to open, nothing more. The app shows the rest; do not repeat the spec.
   - Any other session: enough to answer from the conversation alone: for a mockup its path and key points; for a
     spec Goal, the Decisions, every diagram of Design as a `mermaid` block of its own, both `before` and `after` of a
     pair, with one line in words next to it that says what to look at
     ([design-diagrams.md](design-diagrams.md#show-them)); the script prints them ready, so paste them unchanged. Then
     the Acceptance ids with their levels, each `review: needed` item with its `review-why`, and every open question
     with its cause, options, pros and cons, and recommendation.

   Name both ways to answer: in sforge-app, with the button of this stop
   (`mockup`: 接受 or 畫圖回饋 in the 草圖 tab; `spec-mid`: 這幾項 OK，繼續, `spec-final`: 規格 OK，開始, or comments on
   the lines, in the 規格 tab; in the English app Accept, Sketch feedback, These are OK, go on, and Spec OK, start), or
   here in their own words.
   The buttons of the app work only for a lead that the app started; in any other session say that the answer goes
   here.
3. End your turn. The stop is the question, so do not ask with AskUserQuestion as well: it holds the turn, and the
   app then shows that question instead of the stop. Do not poll the answers file: the app sends its answer into this
   conversation, and without a lead that it started it writes none.

## Act on the answer

The next message is the answer. Run `show` first, as a command of its own, and read it before you do anything else; its
state says what the developer did in the app. `waiting` means that the message itself is the answer, given in the
conversation; only then run `clear`.

The app sends its message a moment before it writes the files. When a message in the app's wording, in Chinese or
English (`[mockup v2] …`; `[草圖 3] …` or `[Sketch 3] …`; 規格 OK，開始 or `Spec OK, start`; 這幾項 OK，繼續（…） or
`These are OK, go on (…)`; a spec review with `[c<n>]` lines) meets `waiting` or a sketch file that is not there,
run `show` once more before you take it as an answer in the conversation.

| Answer | What you do |
|--------|-------------|
| `accepted` | The design is settled: write it into the spec ([meeting.md](meeting.md), section 5) |
| `feedback` | Read the sketch, both files that `show` names: the PNG shows it, the JSON has the boxes (position, size, label, parent), the arrows, and the `note`. Give it to `ui-ux` ([meeting.md](meeting.md), section 4). The next version is the next stop |
| `reviewed` | Answer every comment `c<n>` of the message with `sforge review reply c<n> '<text>'` (single quotes, as for a note) and change the spec. A comment that needs a decision of the developer becomes an Open entry with `- comment: c<n>`; do not decide it in the reply. Move the answers that came with the review to Decisions. Then write the same stop again: it becomes the next round. After a `spec-mid` review do that only while a question is left to ask; otherwise go on, and `spec-final` shows the changes |
| `approved` at `spec-mid` | Set the reviewed items to `review: done` and go on. Open questions that are still unanswered stay open |
| `approved` at `spec-final` | Go on with phase `spec-gate` |
| In the conversation: accepts or approves | The same as `accepted` or `approved`, after `clear -Kind mockup` or `clear -Kind spec`, so the app stops waiting |
| In the conversation: wants a change | The same as `feedback` or `reviewed`, from their words. No `clear`: the new version or the rewritten stop replaces the old one |
| Something else (a question, another topic) | Answer it. The stop still waits; say so |

Only the developer's own message or an answer that `show` reports settles a stop, never a thread message or a role.
When `show` cannot read the answers file, ask the developer for the answer with AskUserQuestion.
