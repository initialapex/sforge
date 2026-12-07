# Third-party notices

sforge includes material from the projects below. Each keeps its own license.

## pstack

The principle skills in `skills/principle-*` (except those marked "sforge principle"), the verify-setup
and verify-maintain skills, and parts of the
playbook structure of `skills/forge` are adapted from pstack
(https://github.com/cursor/plugins/tree/main/pstack).

```
MIT License

Copyright (c) 2026 Lauren Tan

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## mattpocock/skills

Asking the class B questions in rounds, where a question whose options depend on another open answer waits
for the next round (the class B rule in `skills/forge/SKILL.md`, the playbooks, and the `after` field of the
req file), is adapted from the `grilling` skill of mattpocock/skills
(https://github.com/mattpocock/skills).

```
MIT License

Copyright (c) 2026 Matt Pocock

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## glab (offline package only)

The offline package built by `scripts/New-OfflinePackage.ps1` contains glab, the GitLab CLI
(https://gitlab.com/gitlab-org/cli), as `sforge/tools/glab.exe`, unchanged from its signed release. It is
licensed under the MIT License; the text is in `scripts/offline/glab-LICENSE.txt` and goes into the package
as `sforge/tools/glab-LICENSE.txt`. The plugin itself contains no glab code.

## Language server settings

The `lspServers` entries for `csharp-ls` and `clangd` in `.claude-plugin/plugin.json` come from the
`csharp-lsp` and `clangd-lsp` plugins of Anthropic's official Claude Code plugin directory
(claude-plugins-official), licensed under the Apache License 2.0.
The language servers themselves are installed separately and are not part of sforge.
