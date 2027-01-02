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

## how

The how skill (`skills/how`) is adapted from poteto/how (https://github.com/poteto/how).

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

## anthropics/skills

The companion plugins `sforge-skill-dev` (skill-creator) and `sforge-web` (frontend-design, webapp-testing)
in `.claude-plugin/marketplace.json` link to skills of anthropics/skills (https://github.com/anthropics/skills)
at commit c82f95bc9d46711013adb11f692bcd915f559ce0. They are not copied into the sforge plugin; the offline
package carries those three skill folders from that commit, unchanged. Each folder holds its own `LICENSE.txt`,
the Apache License 2.0.

## ibelick/skills

The companion plugin `sforge-ui` (extract-taste, baseline-ui, fixing-accessibility) in
`.claude-plugin/marketplace.json` links to skills of ibelick/skills (https://github.com/ibelick/skills) at
commit aa3806d9817883d1c9d7a0a31d14d22d2da06571. They are not copied into the sforge plugin; the offline
package carries those three skill folders from that commit, unchanged, and adds the repository's license below
to each as `LICENSE`, the MIT License.

```
MIT License

Copyright (c) 2026 Julien Thibeaut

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

## Sora

The sforge wordmark and the tagline in `assets/brand/source/` are outlines of the Sora typeface
(https://github.com/sora-xor/sora-font), Copyright 2019 The Sora Project Authors, licensed under the
SIL Open Font License, Version 1.1 (https://openfontlicense.org). The font files themselves are not included.
