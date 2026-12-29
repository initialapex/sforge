---
name: ui-ux
description: 'Design and review desktop UIs and UX - easy to use versus easy to learn, screens, navigation, task flows, empty, loading, and error states, layout, spacing, density, color and contrast, forms, validation messages, tables, confirmations, feedback, UI wording, keyboard and focus, accessibility, DPI scaling, localization, field touch screens, and the operation manual (one English HTML file) - with HTML mockups whose data-id values become WPF AutomationIds, and Mermaid flows. Use this whenever the user designs a screen, window, dialog, wizard, or workflow, asks how a screen should look or behave or whether it is easy to use, wants a UX review or a Nielsen heuristic evaluation of a screen, screenshot, mockup, or XAML, simplifies a cluttered screen, writes UI messages and labels, or adds, changes, or removes a view, control, shortcut, or message of a GUI program (the manual changes too), in any UI technology. Not for XAML styling or themes, not for ViewModel or class design, not for brand or marketing graphics.'
---

# UI and UX design

Design screens around the tasks people do with them, in the direction the program
needs, and review existing screens against the same rules. The principles are
technology-independent; examples are Windows desktop business and tool applications
(WPF), with notes where the web differs.

## Step 1: Settle the direction first

Every trade-off (density, shortcuts, confirmations, guidance) goes one way or the other:

- **Easy to use**: frequent, trained users; the goal is speed and few steps (dense
  screens, shortcuts, few confirmations, batch actions).
- **Easy to learn**: new or occasional users; the goal is success without training
  (clear labels, guidance, one thing at a time, protection against mistakes).

1. Look for a `UI direction:` line in the project's `CLAUDE.md` (or `AGENTS.md` when the
   project keeps its rules there).
2. **No line**: ask the developer, and wait for the answer before any layout. In a
   sforge task this is an Open entry. Give a recommendation only when the request says
   who uses the program and how often; otherwise explain what each direction changes
   and do not recommend. Do not infer the direction from the code or the screen type.
   Once answered, add the line to `CLAUDE.md`, for example
   `UI direction: Easy to use (order clerks enter 200+ orders a day).`
3. **Line found**: follow it without asking again. A screen may be an exception (a
   settings screen used twice a year): decide it from what the request says about the
   screen's users and frequency, and state it; ask only when the request does not say.

How to ask, what each direction changes, and how to record exceptions:
[references/direction.md](references/direction.md).

## Step 2: Understand the context

1. Who uses each screen, for which task, how often, and where (office desk with mouse
   and keyboard, or a field station with a touch screen).
2. Read the existing screens and their conventions (navigation, button order, terms,
   message style, spacing); follow them unless they are the problem.
3. Find the UI technology and its controls, the smallest screen and the display scaling
   to support, and the UI language. UI text defaults to English and may be translated
   later; the design itself is written in the conversation's language.
4. List what is still unclear (rules, edge cases, who may do what) and ask about each;
   do not invent business rules.

## Step 3: Pick the mode

- **Design**: a new screen, dialog, wizard, or flow. Read the project's theme files and
  put their values into the mockup, each with its source
  ([references/theme-values.md](references/theme-values.md)); a project without a theme
  needs the developer's primary color first. Build the HTML mockup from
  [templates/mockup.html](templates/mockup.html), render and check it, and give the rest of the output of
  [references/design-output.md](references/design-output.md) in the reply: direction,
  flow, components and states table, UI text, open points. The mockup is a prototype:
  in a sforge task it goes to `.sforge/scratch/`, otherwise to a scratch folder outside
  the repository; it is never committed. Write no XAML until the developer accepts the
  design.
- **Improve**: an existing screen is cluttered, slow, or confusing. List the problems
  with the checklist ids, then propose the redesign as in Design.
- **Review**: the developer asks whether a screen, screenshot, mockup, or XAML is good.
  Read [references/review-checklist.md](references/review-checklist.md) first and go
  through every item. Report each finding as
  `<location>  [UX-xx] <what is wrong>  ->  <the fix>`, grouped by must fix, should fix,
  and consider; problems outside the request go in a separate "later" list. Change
  nothing unless asked. For XAML, compare its AutomationIds with the ids that the
  acceptance cases name: the task's req file, and the feature map of the project's
  verify skill (`.claude/skills/verify-*/features/`) when it exists (UX-A1). A fix that needs a picture gets a small ASCII sketch in the
  reply. For a heuristic evaluation with Nielsen's 10 heuristics, group the same
  findings by heuristic ([references/sources.md](references/sources.md)) and say which
  heuristics have no finding.
- **Manual**: a change adds, changes, or removes a view, a control, a shortcut, or a
  message. Update the operation manual in the same change; the first such change
  creates it from [templates/operation-manual.html](templates/operation-manual.html) at
  `docs/operation-manual.html`, unless the project's rules name another path. Read
  [references/operation-manual.md](references/operation-manual.md).

## Core rules

1. **The direction decides the trade-offs.** State it at the top of every design and
   review; when two rules conflict, the direction wins. It never overrides
   accessibility (rules 8 and 9, the *must* items of UX-K) or protection against data
   loss and unsafe actions; the direction only changes how they are met.
2. **Design for tasks, not for tables.** Screens follow what users do and in which
   order, not the shape of the database or the class model.
3. **Every screen has all its states.** Empty, loading, normal, partly loaded, error,
   read-only, and no permission are designed, not left to chance.
4. **One primary action per screen or area.** Visual weight follows importance; the
   primary action is easy to find, a destructive one is hard to hit by accident.
5. **Same thing, same name, same place, same spacing.** Follow the platform's
   conventions and the application's own; a term means one thing everywhere, and the
   same kind of element has the same margin and padding on every screen, from one
   spacing scale.
6. **Prevent errors before reporting them.** Constrain input, offer defaults, and make
   messages say what happened and what to do next.
7. **Answer every action.** Visible feedback within 0.1 s, a busy state after 1 s, and
   progress with a way to cancel after about 10 s.
8. **Everything works from the keyboard**, focus order follows reading order, and focus
   is always visible.
9. **Never rely on color alone**, and keep text contrast at 4.5:1 or more.
10. **Text will grow.** Leave room for translation, never build sentences from
    fragments, and never put text in images.
11. **One id per control, from the design on.** Every element a user operates, and every
    status text a test reads, has a `data-id` in the mockup that is exactly its WPF
    `AutomationId`: PascalCase name plus the control kind (`SaveButton`,
    `CustomerNameTextBox`, `StatusText`), unique per window. Acceptance cases name
    controls by that id (`press SaveButton -> StatusText shows "Saved"`), so the design,
    the XAML, the tests, and `sforge ui` all use one name.

## Topic references

| Topic | Reference |
|-------|-----------|
| Easy to use versus easy to learn: asking, consequences per topic, screen exceptions | [references/direction.md](references/direction.md) |
| Information architecture: tasks, screens, navigation, windows and dialogs, flows, states | [references/information-architecture.md](references/information-architecture.md) |
| Layout and visual hierarchy: alignment, spacing, density, typography levels, color, window size | [references/layout.md](references/layout.md) |
| Forms, data tables, feedback, confirmations and undo, UI wording | [references/forms-tables-feedback.md](references/forms-tables-feedback.md) |
| Usability and accessibility: keyboard, focus, contrast, DPI scaling, text length, localization, testing | [references/usability-accessibility.md](references/usability-accessibility.md) |
| Field operation: touch screens, viewing distance, status at a glance, protection against mis-touch, alarms | [references/field-operation.md](references/field-operation.md) |
| Design output: HTML mockup and data-ids, flow, components and states table, UI text, open points, ASCII sketches | [references/design-output.md](references/design-output.md), [templates/mockup.html](templates/mockup.html) |
| Theme values: where a mockup's colors, font, and sizes come from, Material defaults, a project without a theme, checking and rendering | [references/theme-values.md](references/theme-values.md), `scripts/MockupCheck.ps1` |
| Operation manual: one English HTML file with a table row per control, shortcuts, messages; kept true with every change | [references/operation-manual.md](references/operation-manual.md), [templates/operation-manual.html](templates/operation-manual.html) |
| Review checklist | [references/review-checklist.md](references/review-checklist.md) |
| Sources: Nielsen's heuristics, ISO 9241-110, WCAG, Windows guidelines, and the laws behind the rules, mapped to the checklist ids | [references/sources.md](references/sources.md) |

## Boundaries

- This skill produces designs, mockups, review findings, and the operation manual, not
  XAML. In WPF, styles, themes, and controls follow the `wpf-theme` skill, ViewModels,
  commands, bindings, and AutomationIds in XAML follow the `mvvm` skill, and the classes
  behind them follow the `ood` skill, when those skills are installed.
- UI tests that drive the screens by AutomationId belong to the `testing` skill.
- Specs, commit messages, and PR text follow the `writing` skill; UI text and the
  operation manual follow this one.
- The visual design of a web front end follows `sforge-web:frontend-design` when the
  `sforge-web` companion plugin is installed.
- Logo, brand identity, illustration, and marketing graphics are out of scope.
- Safety functions of machines (emergency stop, interlocks) follow the machine's safety
  requirements; a screen never replaces them.
- Comments in any generated code are in English, whatever language the conversation
  uses.
