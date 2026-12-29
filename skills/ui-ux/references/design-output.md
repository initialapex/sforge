# Design output

A UI design proposal has these parts, in this order. Keep it as short as the change
allows: a small dialog may need only the direction, one mockup block, and its UI text.

1. **Direction and users**: the program's direction, this screen's exception if any,
   who uses it, for which task, how often, and where.
2. **Flow** (Mermaid flowchart), when the task crosses screens or branches.
3. **Mockup** (HTML), one file with a block per screen or dialog and a switch for its
   states (in a sforge task one file per screen, its dialogs included: each file is one
   review). Give its path in the reply.
4. **Components and states**: a table of the areas and controls with their `data-id`,
   their behavior, and every screen state.
5. **UI text**: the labels, buttons, and messages, in the UI language.
6. **Decisions and open points**: trade-offs made because of the direction, rejected
   alternatives, and every question still open for the developer.

Parts 1, 2, 4, 5, and 6 go in the reply (in a sforge task: the spec discussion, and the
decisions later in the PR). Nothing of the design is committed; what lasts is the
acceptance cases, the XAML, and the operation manual.

## Languages

- The design (explanations, tables, decisions) is written in the language of the
  conversation.
- UI text (in the mockup and the UI text table) is in the program's UI language:
  English by default, or the language of the project's existing screens. Write it as
  final text, ready for resources, not as placeholders.
- `data-id` values are English identifiers, whatever the UI language.

## Flow

See information-architecture.md for the flowchart conventions. Mark the frequent path
and the number of steps on it.

## Mockup

Read the project's theme files first ([theme-values.md](theme-values.md)), then start from
[../templates/mockup.html](../templates/mockup.html). The file is a
prototype: in a sforge task it goes to `.sforge/scratch/` as `<screen>-v<n>.html` (for example
`.sforge/scratch/orders-v1.html`; `<n>` counts over all screens of the task), otherwise to a scratch folder outside the
repository. It is never committed.

- **One self-contained file**: style and script inline, nothing loaded from the network,
  so it opens from a file on any machine.
- **One block per screen or dialog**, drawn at the smallest supported window size (for
  example 1280 x 720 effective pixels); say in a note what grows when the window grows.
- **States**: the toolbar above the window switches between the states of the
  components and states table (normal, empty, no results, loading, error, read-only).
  An element shown in only some states carries `data-states="empty error"`; the rest
  shows in every state. The toolbar and the notes are marked `data-mockup` and are not
  part of the UI.
- **Looks**: the program's own theme. The colors, font, font size, corner radius, and
  control height in `:root` are the values of the project's theme files, each with a
  comment that names its source; no value of the template stays. The mockup decides
  layout, order, states, text, and which theme color and style each control uses. Only
  small differences in spacing and rendering between HTML and the program are open.
- **Checked before it is shown**: run `check` and `render` of the script and look at
  every state, or read its table when you cannot see images
  ([theme-values.md](theme-values.md), section 5).
- **Realistic sample data** (names, amounts, long and short values), not "Lorem ipsum"
  or "xxx"; it shows whether columns and labels fit.
- **Variants**: when the layout itself is the open question, build two or three
  variants and compare them in the reply (`principle-exhaust-the-design-space`): in a
  sforge task behind a switch in one file, because the developer reviews one file per
  version; otherwise as separate files (`orders-mockup-a.html`, `orders-mockup-b.html`).
- **Notes**: numbered markers `(1)` next to an element, explained in a note list below
  the window, in the conversation's language.

### data-id

Every element a user operates (button, field, list, tab, menu entry, link) and every
text a test reads (a status, a count, a message bar) carries a `data-id`:

- It is exactly the WPF `AutomationId` the control will get: PascalCase name plus the
  control kind. Use the kinds `Button`, `TextBox`, `ComboBox`, `CheckBox`,
  `RadioButton`, `ListBox`, `DataGrid`, `TabItem`, `MenuItem`, `Text` (read-only text),
  and `Bar` (a message bar), for example `NewOrderButton`, `CustomerNameTextBox`,
  `OrdersDataGrid`, `OrderCountText`, `LoadErrorBar`.
- Unique within its window or dialog; the same control on two screens keeps its name.
- Named after what the control is for, not where it is (`SaveButton`, not
  `BottomRightButton`), and stable: renaming it later breaks tests and verify steps.
- Decorative elements and layout containers get none.

The ids then appear in three more places, spelled the same:

| Place | How |
|-------|-----|
| Components and states table | The `data-id` column |
| Acceptance cases | Steps name controls by id: `press SaveButton -> StatusText shows "Saved"` |
| XAML | `AutomationProperties.AutomationId="SaveButton"` (the `mvvm` skill) |

## Components and states

| Area | Element | data-id | Behavior | Keyboard |
|------|---------|---------|----------|----------|
| Toolbar | New order | `NewOrderButton` | Opens order entry for a new order | Ctrl+N |
| Toolbar | Search | `SearchTextBox` | Filters by order number or customer name while typing | Ctrl+F |
| List | Order rows | `OrdersDataGrid` | Double-click or Enter opens the order; multi-select for bulk actions | Arrows, Shift, Ctrl+A |
| List | Status column | | Text plus an icon for "On hold" | |
| Status bar | Order count | `OrderCountText` | "3 orders"; updates after every filter change | |

| State | What the user sees |
|-------|--------------------|
| Empty (no orders today) | "No orders for today." with the New order button highlighted |
| No results | "No orders match "Fab"." with a Clear filters link (`ClearFiltersButton`) |
| Loading | Rows keep their layout; a busy indicator in the list area after 1 s |
| Error (cannot load) | A message bar (`LoadErrorBar`): "Orders could not be loaded. Check the network connection, then press F5." |

## UI text

List every new or changed text so it can go into resources and be reviewed in one
place:

| Key | Text | Where |
|-----|------|-------|
| `Orders.Empty` | No orders for today. | Empty list |
| `Orders.NoResults` | No orders match "{0}". | List after search |
| `Orders.LoadFailed` | Orders could not be loaded. Check the network connection, then press F5. | Message bar |
| `Orders.Count` | {0} orders | Status bar (needs plural forms) |

Follow the wording rules in forms-tables-feedback.md.

## Decisions and open points

```markdown
### Decisions
- Easy to use: the list and the filters share one screen; new orders open with Ctrl+N
  without leaving the list.
- Deleting an order is not on the toolbar: orders are cancelled, not deleted (keeps the
  history), through the order's details.

### Open points
1. May an order on hold still be edited, or only released?
2. Which columns does the team lead need that clerks do not?
```

Do not resolve open points by assumption; ask the developer and update the design when
they answer. In a sforge task the open points are Open entries of the req file.

## ASCII sketches in a reply

A review or improve reply that proposes a small fix may show it as a plain ASCII sketch
instead of a mockup file. Keep it under about 100 characters wide, with English text
inside the box (Chinese, Japanese, and Korean characters are two columns wide and break
the alignment) and notes outside it:

| Element | Notation |
|---------|----------|
| Window or area border | `+----+` and `\|`; a horizontal line `+----+` splits areas |
| Button | `[ Save ]`; the primary action `[*Save*]` when it is not obvious |
| Text field / combo box | `[__________]` / `[Select a carrier_v]` |
| Check box / radio button | `[x] Label` / `(o) Label` |
| Icon | A short word in angle brackets: `<search>`, `<warning>` |

```
+--------------------------------------------------------------+
| Delete order 10482?                                          |
| The order and its 3 lines are removed. This cannot be undone.|
|                                       [ Delete ]  [*Cancel*] |
+--------------------------------------------------------------+
```

## Operation manual

The design is the plan; the operation manual is what a user reads once the screen
exists. A change that adds, changes, or removes a view, a control, a shortcut, or a
message updates the manual in the same change, and the control names, states, and texts
of the manual are the ones of the components and states table and the UI text above.
Format, structure, and the rules for the control table: operation-manual.md.
