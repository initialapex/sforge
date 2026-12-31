# Theme values of a mockup

A mockup shows the program's own look, so its `:root` holds the values of the project's theme, read from the
theme files before anything is drawn. A reviewer then judges the screen they will get, and the implementer uses
the same brushes and styles.

## 1. Find the theme

| UI technology | Read |
|---------------|------|
| WPF | `App.xaml` first, then every dictionary it merges (`Themes/*.xaml`, `Palette.xaml`, `Styles.xaml`), the implicit styles in them (`TargetType` without `x:Key`), and one existing window for the font, size, and background it sets |
| Web | The file with the custom properties or the design tokens (`theme.css`, `tailwind.config.*`) |
| Others | The place where the existing screens take their colors and fonts from |

A later dictionary, a style, or a value set on the window wins over an earlier one: take the value that the control
ends up with.

## 2. Fill `:root`

Keep the token names of the template: its control styles use them. Each value is followed by its source:

```css
--accent: #7A3E1D;        /* source: src/Oven/Themes/Palette.xaml Oven.Brush.Primary */
--bg: #F1F1F1;            /* source: src/Oven/App.xaml BaseTheme="Light" */
--font: Bahnschrift;      /* source: src/Oven/Themes/Styles.xaml Oven.Font */
--radius: 4px;            /* source: default - no style sets a corner radius */
--accent: #00695C;        /* source: developer */
```

| Source | When |
|--------|------|
| `<file> <key>` | The theme sets it. The path is relative to the repository (in double quotes when it has spaces); the key is text that stands in that file exactly so, and nothing else: `Oven.Brush.Window`, not `Oven.Brush.Window, set by Oven.Window` |
| `default - <reason>` | You looked and no theme file sets it: use the default of the toolkit or the platform (section 3) |
| `developer` | The developer decided it for a project without a theme (section 4) |

- `source: TEMPLATE` marks the template's own values. None may stay: they belong to no program.
- Never write a file as the source of a value you did not read there.
- WPF writes a color with alpha as `#AARRGGBB`, CSS as `#RRGGBBAA`: move the alpha to the end.
- WPF sizes are effective pixels: `FontSize="15"` is `15px`.
- A color outside `:root` that the screen needs (a status color) becomes one more token with its source.
- `--s1` to `--s4` are the spacing steps of the project's screens and need no source.

## 3. MaterialDesignThemes defaults

When the theme names a color (`PrimaryColor="DeepOrange"`) or leaves a value out, these are the values the program
shows (read from the running toolkit 5.4.0 with `MaterialDesign2.Defaults.xaml`; another version may differ).

| Token | Light | Dark |
|-------|-------|------|
| `--bg` (`Brush.Background`) | `#F1F1F1` | `#323232` |
| `--bg-alt` (`Brush.Card.Background`) | `#FFFFFF` | `#454545` |
| `--fg` (`Brush.Foreground`) | `#000000E5` | `#FFFFFFE5` |
| `--muted` (`Brush.ForegroundLight`) | `#0000007F` | `#FFFFFF7F` |
| `--line` (`Brush.Separator.Background`) | `#D8D8D8` | `#757575` |
| `--error` (`Brush.ValidationError`) | `#B00020` | `#CF6679` |

Buttons are 32 high with radius 2 and font size 14. An outlined text field or combo box is 50 high with radius 4; the
plain ones have only a bottom line. The toolkit's own font, `MaterialDesignFont`, is Roboto; a window that sets no
font shows Segoe UI, size 12.

| `PrimaryColor` | `--accent` | `--on-accent` | `PrimaryColor` | `--accent` | `--on-accent` |
|---|---|---|---|---|---|
| Red | `#F44336` | black | Green | `#4CAF50` | black |
| Pink | `#E91E63` | black | LightGreen | `#8BC34A` | black |
| Purple | `#9C27B0` | white | Lime | `#CDDC39` | black |
| DeepPurple | `#673AB7` | white | Yellow | `#FFEB3B` | black |
| Indigo | `#3F51B5` | white | Amber | `#FFC107` | black |
| Blue | `#2196F3` | black | Orange | `#FF9800` | black |
| LightBlue | `#03A9F4` | black | DeepOrange | `#FF5722` | black |
| Cyan | `#00BCD4` | black | Brown | `#795548` | white |
| Teal | `#009688` | black | Grey | `#9E9E9E` | black |
| | | | BlueGrey | `#607D8B` | black |

## 4. A project without a theme

No theme file and no styled screen to follow:

1. Ask the developer for the primary color before the first mockup: two or three options from the table above that fit
   the program, with your recommendation. In a meeting thread this is a `decision-request` to the lead; do not post a
   mockup in the same turn, because its colors wait for the answer.
2. Take the other values from section 3 (light unless the developer says dark). The primary color has the source
   `developer`, the rest `default - new project, Material light`.
3. The same values go into `App.xaml` when the screen is built (the `wpf-theme` skill), so the first real screen
   looks like the accepted mockup.

## 5. Check it

`scripts/MockupCheck.ps1` in this skill's folder, run inside the project with `check` and then with `render`, in the
form of the shell tool you use:

| Tool | Command |
|------|---------|
| PowerShell | `& "<this skill's folder>\scripts\MockupCheck.ps1" <action> -Ref <file>` |
| Bash | `powershell -NoProfile -ExecutionPolicy Bypass -File "<this skill's folder>/scripts/MockupCheck.ps1" <action> -Ref <file>` |

When the host refuses one form, try the other once, unless the refusal says that the developer declined or that a rule
or a hook forbids it. Refused in both: say in your reply that the mockup is not checked or not rendered, with the exact
refusal text. Never wrap or copy the script, and never give the developer the command to run.

- Run it in the repository, so the sources are found; a mockup outside the repository gets its full path as `-Ref`.
- `check` fails on a missing token, a value without a real source, and a value left over from the template. It does not
  compare the other values with the file: that is yours to get right. In an sforge task the review stop runs it too and refuses the mockup.
- `render` draws every state with headless Edge into `<mockup name>-render/` next to the mockup: one PNG per state, and
  `elements.txt` with the position, size, colors, font, and font size of every visible `data-id`.

Look at every PNG before anyone else sees the mockup: text cut off, controls that overlap or leave the window, a
control that still looks like the browser's, a state that shows the wrong elements. Fix it, render again, and open
the pictures again. Your reply names the states whose picture you opened after the last change, and the ones you did
not open ("looked at normal, running, error; not at empty, loading"): "all" only when you opened each one.

**When you cannot see images** (a model that takes only text), read `elements.txt` instead: every font and font size
is the theme's, primary buttons have `--accent` as background, heights equal `--control-height`, no two elements of a
state overlap, all lie inside the window, and each state lists the elements it should. Then say
"checked by numbers, not by looking" in your reply. **When the script cannot run**, say "not rendered" and why. Never
write that you looked at a picture you did not see.
